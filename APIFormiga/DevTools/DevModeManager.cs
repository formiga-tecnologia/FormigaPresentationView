using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.DevTools;

/// <summary>
/// Gerenciador do Modo Desenvolvimento (DevMode).
/// Quando habilitado (<c>DevMode = true</c>):
/// - Destaca componentes em azul ao passar o mouse;
/// - Permite clicar e arrastar componentes para redefinir sua posição;
/// - Abre automaticamente a janela externa "DevMode" exibindo todas as posições em tempo real,
///   com botões para copiar, colar posições e ocultar/mostrar componentes.
/// </summary>
public sealed partial class DevModeManager
{
    private readonly WindowManager.WindowManager _windowManager;
    private readonly EventManager _eventManager;
    private readonly IClipboardService _clipboard;

    private bool _isEnabled;
    private FormigaPage? _inspectorPage;
    private FormigaView? _activeDragView;
    private FormigaView? _selectedView;
    private string _statusMessage = "Arraste qualquer componente na tela ou use Copiar / Colar / Ocultar.";
    private float _scrollOffset;
    private bool _isRebuilding;

    /// <summary>Controla se o Modo Desenvolvimento está ativo.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value)
                return;

            _isEnabled = value;
            if (!_isEnabled)
            {
                _activeDragView = null;
                _selectedView = null;
                CloseInspector();
            }

            _windowManager.InvalidateAllPages();
        }
    }

    /// <summary>Componente atualmente sendo arrastado no DevMode.</summary>
    public FormigaView? ActiveDragView
    {
        get => _activeDragView;
        internal set
        {
            _activeDragView = value;
            if (value is not null)
                _selectedView = value;
        }
    }

    /// <summary>Último componente selecionado/manipulado no DevMode.</summary>
    public FormigaView? SelectedView
    {
        get => _selectedView;
        internal set => _selectedView = value;
    }

    /// <summary>Janela externa "DevMode" atualmente aberta (se existir).</summary>
    public FormigaPage? InspectorPage => _inspectorPage is { IsClosed: false } ? _inspectorPage : null;

    /// <summary>Última mensagem de feedback exibida na barra de status do DevMode.</summary>
    public string StatusMessage => _statusMessage;

    /// <summary>Posição sugerida para abrir a janela externa ao lado da janela principal.</summary>
    internal Func<(int X, int Y)?>? ResolveSuggestedWindowPosition { get; set; }

    public DevModeManager(
        WindowManager.WindowManager windowManager,
        EventManager eventManager,
        IClipboardService? clipboard = null)
    {
        _windowManager = windowManager;
        _eventManager = eventManager;
        _clipboard = clipboard ?? new SdlClipboardService();
    }

    /// <summary>
    /// Garante que a janela externa "DevMode" esteja aberta quando o DevMode estiver habilitado.
    /// </summary>
    public FormigaPage? EnsureInspectorOpen()
    {
        if (!_isEnabled)
            return null;

        if (_inspectorPage is not null && !_inspectorPage.IsClosed)
            return _inspectorPage;

        (int X, int Y)? suggestedPos = ResolveSuggestedWindowPosition?.Invoke();

        _inspectorPage = _windowManager.CreatePage(new PageOptions
        {
            Title = "DevMode",
            Width = 540,
            Height = 560,
            X = suggestedPos?.X,
            Y = suggestedPos?.Y,
            Outside = true,
            Resizable = true,
            HideStandartMenu = false,
            IsDevToolWindow = true,
            Parent = _windowManager.MainPage,
            BackgroundColor = FormigaColor.FromHex("#181C24")
        });

        _inspectorPage.Closed += OnInspectorClosed;
        RebuildInspectorViews();
        return _inspectorPage;
    }

    /// <summary>Fecha a janela externa "DevMode" se estiver aberta.</summary>
    public void CloseInspector()
    {
        if (_inspectorPage is not null && !_inspectorPage.IsClosed)
        {
            FormigaPage page = _inspectorPage;
            _inspectorPage = null;
            _windowManager.DeletePage(page);
        }
    }

    /// <summary>Notifica o inspetor que algum componente foi movido ou alterado em tempo de execução.</summary>
    public void NotifyLayoutChanged(FormigaView? changedView = null)
    {
        if (!_isEnabled)
            return;

        if (changedView is not null && !changedView.IsDisposed)
            _selectedView = changedView;

        if (InspectorPage is not null)
            RebuildInspectorViews();
    }

    /// <summary>Notifica o inspetor quando páginas ou componentes são criados ou removidos.</summary>
    public void NotifySceneStructureChanged()
    {
        if (!_isEnabled || _isRebuilding)
            return;

        if (_selectedView is not null && _selectedView.IsDisposed)
            _selectedView = null;

        if (_activeDragView is not null && _activeDragView.IsDisposed)
            _activeDragView = null;

        if (InspectorPage is not null)
            RebuildInspectorViews();
    }

    /// <summary>Rola a lista de elementos dentro da janela DevMode.</summary>
    public void HandleInspectorScroll(float deltaY)
    {
        if (!_isEnabled || InspectorPage is null)
            return;

        _scrollOffset = Math.Max(0f, _scrollOffset - (deltaY * 34f));
        RebuildInspectorViews();
    }

    /// <summary>Copia a posição formatada de um componente específico para a área de transferência.</summary>
    public string CopyViewPosition(FormigaView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        string snippet = FormatViewPosition(view);
        _clipboard.SetText(snippet);
        _selectedView = view;
        _statusMessage = $"Posição copiada: {GetViewDisplayLabel(view)} (X={Fmt(view.Layout.X)}, Y={Fmt(view.Layout.Y)})";
        RefreshIfOpen();
        return snippet;
    }

    /// <summary>Copia as posições de todos os componentes de todas as janelas da aplicação.</summary>
    public string CopyAllPositions()
    {
        var sb = new StringBuilder();
        sb.AppendLine("// Formiga DevMode — Posições dos Componentes");

        foreach (FormigaPage page in GetTrackedAppPages())
        {
            sb.AppendLine($"// === Página: {page.Title} ({page.Width}x{page.Height}) ===");
            foreach (FormigaView view in page.Views)
            {
                if (view.IsDisposed) continue;
                sb.AppendLine(FormatViewPosition(view));
            }
        }

        string text = sb.ToString().TrimEnd();
        _clipboard.SetText(text);
        _statusMessage = "Todas as posições foram copiadas para a área de transferência!";
        RefreshIfOpen();
        return text;
    }

    /// <summary>
    /// Lê coordenadas (X, Y) da área de transferência e aplica diretamente ao componente selecionado.
    /// Aceita formatos como "X = 120, Y = 45", "X: 120f, Y: 45f" ou "120, 45".
    /// </summary>
    public bool PastePositionToView(FormigaView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.IsDisposed || view.OwnerPage is null)
            return false;

        string clip = _clipboard.GetText();
        if (!TryParsePosition(clip, out float x, out float y))
        {
            _statusMessage = "Área de transferência sem coordenadas válidas (ex.: X = 120, Y = 45).";
            RefreshIfOpen();
            return false;
        }

        ApplyDraggedLayoutPosition(view, x, y);
        _selectedView = view;
        _statusMessage = $"Posição colada em {GetViewDisplayLabel(view)}: X={Fmt(x)}, Y={Fmt(y)}";
        RefreshIfOpen();
        return true;
    }

    /// <summary>Alterna a visibilidade (Ocultar/Mostrar) de um componente em tempo de execução.</summary>
    public void ToggleViewVisibility(FormigaView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.IsDisposed)
            return;

        view.IsVisible = !view.IsVisible;
        _selectedView = view;
        _statusMessage = view.IsVisible
            ? $"Componente exibido: {GetViewDisplayLabel(view)}"
            : $"Componente ocultado: {GetViewDisplayLabel(view)}";
        RefreshIfOpen();
    }

    /// <summary>Torna novamente visíveis todos os componentes ocultados em todas as janelas.</summary>
    public void ShowAllViews()
    {
        int restored = 0;
        foreach (FormigaPage page in GetTrackedAppPages())
        {
            foreach (FormigaView view in page.Views)
            {
                if (!view.IsDisposed && !view.IsVisible)
                {
                    view.IsVisible = true;
                    restored++;
                }
            }
        }

        _statusMessage = restored > 0
            ? $"{restored} componente(s) restaurado(s) para visível."
            : "Todos os componentes já estão visíveis.";
        RefreshIfOpen();
    }

    /// <summary>Aplica nova coordenada X/Y no layout do componente e recalcula imediatamente.</summary>
    public void ApplyDraggedLayoutPosition(FormigaView view, float newLayoutX, float newLayoutY)
    {
        if (view.IsDisposed || view.OwnerPage is null)
            return;

        if (view.Layout.HorizontalAlignment == HorizontalAlignment.Stretch)
        {
            view.Layout.HorizontalAlignment = HorizontalAlignment.Left;
            view.Layout.Width = view.Bounds.Width;
        }

        if (view.Layout.VerticalAlignment == VerticalAlignment.Stretch)
        {
            view.Layout.VerticalAlignment = VerticalAlignment.Top;
            view.Layout.Height = view.Bounds.Height;
        }

        view.Layout.X = MathF.Round(newLayoutX);
        view.Layout.Y = MathF.Round(newLayoutY);
        view.OwnerPage.NeedsLayout = true;
        _windowManager.RecalculateLayout(view.OwnerPage);
        view.OwnerPage.MarkDirty();
    }

    /// <summary>Formata um trecho pronto para copiar e colar em código C#.</summary>
    public static string FormatViewPosition(FormigaView view)
    {
        string label = GetViewDisplayLabel(view);
        string hiddenTag = view.IsVisible ? string.Empty : " [OCULTO]";
        return $"// {label}{hiddenTag} | Tela: ({Fmt(view.Bounds.X)}, {Fmt(view.Bounds.Y)})\n" +
               $"X = {Fmt(view.Layout.X)}f, Y = {Fmt(view.Layout.Y)}f, Width = {Fmt(view.Bounds.Width)}f, Height = {Fmt(view.Bounds.Height)}f, " +
               $"HorizontalAlignment = HorizontalAlignment.{view.Layout.HorizontalAlignment}, VerticalAlignment = VerticalAlignment.{view.Layout.VerticalAlignment}";
    }

    /// <summary>Extrai coordenadas (X, Y) de um texto copiado (código C# ou par numérico).</summary>
    public static bool TryParsePosition(string? text, out float x, out float y)
    {
        x = 0;
        y = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        Match namedMatch = NamedCoordsRegex().Match(text);
        if (namedMatch.Success &&
            TryParseFloat(namedMatch.Groups["x"].Value, out x) &&
            TryParseFloat(namedMatch.Groups["y"].Value, out y))
        {
            return true;
        }

        Match pairMatch = SimplePairRegex().Match(text.Trim());
        if (pairMatch.Success &&
            TryParseFloat(pairMatch.Groups["x"].Value, out x) &&
            TryParseFloat(pairMatch.Groups["y"].Value, out y))
        {
            return true;
        }

        return false;
    }

    public static string GetViewDisplayLabel(FormigaView view)
    {
        string customName = string.IsNullOrWhiteSpace(view.Name) ? string.Empty : $" ({view.Name})";
        return view switch
        {
            FormigaButton b => $"Button \"{Truncate(b.Text, 24)}\"{customName}",
            FormigaText t => $"Text \"{Truncate(t.Text, 24)}\"{customName}",
            FormigaMenuBar => $"MenuBar{customName}",
            FormigaToolBar => $"ToolBar{customName}",
            FormigaCheckBox cb => $"CheckBox \"{Truncate(cb.Text, 22)}\"{customName}",
            FormigaRadioButton rb => $"RadioButton \"{Truncate(rb.Text, 22)}\"{customName}",
            FormigaComboBox c => $"ComboBox ({c.Items.Count} itens){customName}",
            FormigaTextBox tb => $"TextBox \"{Truncate(tb.Value, 20)}\"{customName}",
            FormigaInput inp => $"Input[{inp.InputType}]{customName}",
            FormigaSlider sl => $"Slider ({sl.Min:0}..{sl.Max:0}){customName}",
            FormigaRichBox => $"RichBox{customName}",
            FormigaImage img => $"Image ({img.NaturalWidth}×{img.NaturalHeight}){customName}",
            FormigaPanel => $"Panel{customName}",
            _ => $"{view.GetType().Name}{customName}"
        };
    }

    /// <summary>Reconstrói os controles ao vivo dentro da janela externa "DevMode".</summary>
    public void RebuildInspectorViews()
    {
        FormigaPage? inspector = InspectorPage;
        if (inspector is null || _isRebuilding)
            return;

        _isRebuilding = true;
        try
        {
            // Limpa views antigas da janela do inspetor e seus eventos
            foreach (FormigaView oldView in inspector.Views.ToArray())
            {
                _eventManager.UnsubscribeAllForView(oldView.Id);
                inspector.RemoveView(oldView);
                oldView.Dispose();
            }

            float width = Math.Max(460f, inspector.Width);
            float contentWidth = width - 28f;

            // Área rolável dos elementos (adicionada primeiro para deslizar sob o cabeçalho fixo)
            float cursorY = 108f - _scrollOffset;
            float totalContentHeight = 0f;
            float visibleTop = 96f;
            float visibleBottom = inspector.Height - 10f;

            List<FormigaPage> appPages = GetTrackedAppPages();
            foreach (FormigaPage page in appPages)
            {
                // Cabeçalho de cada janela da aplicação
                float pageHeaderH = 26f;
                if (cursorY + pageHeaderH >= visibleTop && cursorY <= visibleBottom)
                {
                    string pageKind = page.IsMainWindow ? "Principal" : (page.Outside ? "Externa" : "Interna");
                    AddInspectorText(inspector,
                        $"▸ {page.Title}  [{pageKind} • {page.Width}×{page.Height}]",
                        14f, cursorY, contentWidth, pageHeaderH,
                        fontSize: 13f, bold: true, color: FormigaColor.FromHex("#E2E8F0"));
                }

                cursorY += pageHeaderH + 4f;
                totalContentHeight += pageHeaderH + 4f;

                foreach (FormigaView view in page.Views)
                {
                    if (view.IsDisposed) continue;

                    const float cardHeight = 72f;
                    const float cardGap = 8f;

                    if (cursorY + cardHeight >= visibleTop && cursorY <= visibleBottom)
                    {
                        bool isSelected = ReferenceEquals(view, _selectedView);
                        FormigaColor cardBg = isSelected
                            ? FormigaColor.FromHex("#1E2D45")
                            : (view.IsVisible ? FormigaColor.FromHex("#202632") : FormigaColor.FromHex("#1A1D24"));
                        FormigaColor cardBorder = isSelected
                            ? FormigaColor.FromHex("#38BDF8")
                            : FormigaColor.FromHex("#2F384A");

                        AddInspectorPanel(inspector, 14f, cursorY, contentWidth, cardHeight, cardBg, cardBorder, 8f);

                        string titleLabel = GetViewDisplayLabel(view);
                        if (!view.IsVisible)
                            titleLabel += "  [OCULTO]";

                        AddInspectorText(inspector, titleLabel, 24f, cursorY + 8f, contentWidth - 220f, 22f,
                            fontSize: 13f, bold: true,
                            color: view.IsVisible ? FormigaColor.FromHex("#F1F5F9") : FormigaColor.FromHex("#64748B"));

                        string coordsLine =
                            $"Layout X: {Fmt(view.Layout.X)}   Y: {Fmt(view.Layout.Y)}   |   Tela: ({Fmt(view.Bounds.X)}, {Fmt(view.Bounds.Y)})   {Fmt(view.Bounds.Width)}×{Fmt(view.Bounds.Height)}";
                        AddInspectorText(inspector, coordsLine, 24f, cursorY + 32f, contentWidth - 20f, 18f,
                            fontSize: 11.5f, bold: false, color: FormigaColor.FromHex("#93C5FD"));

                        string alignLine =
                            $"Alinhamento: H={view.Layout.HorizontalAlignment}  V={view.Layout.VerticalAlignment}";
                        AddInspectorText(inspector, alignLine, 24f, cursorY + 50f, contentWidth - 20f, 16f,
                            fontSize: 10.5f, bold: false, color: FormigaColor.FromHex("#94A3B8"));

                        // Botões de ação por componente: Copiar, Colar e Ocultar/Mostrar
                        FormigaView capturedView = view;
                        float btnY = cursorY + 7f;
                        float rightEdge = 14f + contentWidth - 8f;

                        FormigaColor visBg = view.IsVisible
                            ? FormigaColor.FromHex("#475569")
                            : FormigaColor.FromHex("#16A34A");
                        string visLabel = view.IsVisible ? "Ocultar" : "Mostrar";

                        AddInspectorButton(inspector, visLabel, rightEdge - 66f, btnY, 66f, 24f,
                            visBg, FormigaColor.White, () => ToggleViewVisibility(capturedView));

                        AddInspectorButton(inspector, "Colar", rightEdge - 126f, btnY, 54f, 24f,
                            FormigaColor.FromHex("#0284C7"), FormigaColor.White, () => PastePositionToView(capturedView));

                        AddInspectorButton(inspector, "Copiar", rightEdge - 190f, btnY, 58f, 24f,
                            FormigaColor.FromHex("#2563EB"), FormigaColor.White, () => CopyViewPosition(capturedView));
                    }

                    cursorY += cardHeight + cardGap;
                    totalContentHeight += cardHeight + cardGap;
                }

                cursorY += 8f;
                totalContentHeight += 8f;
            }

            // Cabeçalho fixo do DevMode (renderizado por último para ficar sempre acima da lista rolável)
            AddInspectorPanel(inspector, 0f, 0f, width, 96f,
                FormigaColor.FromHex("#11151C"), FormigaColor.FromHex("#2A3242"), 0f);

            AddInspectorText(inspector, "DevMode — Inspetor de Layout", 16f, 12f, contentWidth - 230f, 26f,
                fontSize: 17f, bold: true, color: FormigaColor.FromHex("#60A5FA"));

            AddInspectorText(inspector, _statusMessage, 16f, 40f, contentWidth, 20f,
                fontSize: 11.5f, bold: false, color: FormigaColor.FromHex("#94A3B8"));

            AddInspectorButton(inspector, "Copiar Tudo", width - 236f, 12f, 108f, 26f,
                FormigaColor.FromHex("#0A84FF"), FormigaColor.White, () => CopyAllPositions());

            AddInspectorButton(inspector, "Mostrar Todos", width - 122f, 12f, 108f, 26f,
                FormigaColor.FromHex("#334155"), FormigaColor.White, () => ShowAllViews());

            AddInspectorText(inspector, "Dica: Passe o mouse (azul) e arraste componentes na janela principal.",
                16f, 66f, contentWidth, 18f, fontSize: 11f, bold: false, color: FormigaColor.FromHex("#64748B"));

            float maxScroll = Math.Max(0f, totalContentHeight - Math.Max(100f, inspector.Height - 120f));
            if (_scrollOffset > maxScroll)
                _scrollOffset = maxScroll;

            _windowManager.RecalculateLayout(inspector);
            inspector.MarkDirty();
        }
        finally
        {
            _isRebuilding = false;
        }
    }

    private List<FormigaPage> GetTrackedAppPages() =>
        _windowManager.OpenPages.Where(p => !p.IsClosed && !p.IsDevToolWindow).ToList();

    private void RefreshIfOpen()
    {
        if (InspectorPage is not null)
            RebuildInspectorViews();
    }

    private void OnInspectorClosed(FormigaPage page)
    {
        if (ReferenceEquals(_inspectorPage, page))
            _inspectorPage = null;
    }

    private static void AddInspectorPanel(
        FormigaPage page,
        float x,
        float y,
        float w,
        float h,
        FormigaColor bg,
        FormigaColor border,
        float radius)
    {
        var panel = new FormigaPanel(x, y, w, h)
        {
            BackgroundColor = bg,
            BorderColor = border,
            CornerRadius = radius
        };
        page.AddView(panel);
    }

    private static void AddInspectorText(
        FormigaPage page,
        string text,
        float x,
        float y,
        float w,
        float h,
        float fontSize,
        bool bold,
        FormigaColor color)
    {
        var label = new FormigaText(new TextOptions
        {
            Text = text,
            X = x,
            Y = y,
            Width = w,
            Height = h,
            FontSize = fontSize,
            Bold = bold,
            FontColor = color,
            TextAlignment = TextAlignment.Left
        });
        page.AddView(label);
    }

    private void AddInspectorButton(
        FormigaPage page,
        string text,
        float x,
        float y,
        float w,
        float h,
        FormigaColor bg,
        FormigaColor fg,
        Action onClick)
    {
        var btn = new FormigaButton(new ButtonOptions
        {
            Text = text,
            X = x,
            Y = y,
            Width = w,
            Height = h,
            FontSize = 11.5f,
            BackgroundColor = bg,
            FontColor = fg,
            CornerRadius = 6f
        });
        page.AddView(btn);
        _eventManager.Subscribe(btn, ViewEventType.OnClick, _ => onClick());
    }

    private static bool TryParseFloat(string raw, out float value) =>
        float.TryParse(raw.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    private static string Fmt(float v) =>
        MathF.Round(v).ToString("0", CultureInfo.InvariantCulture);

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..(max - 1)] + "…";

    [GeneratedRegex(@"X\s*[:=]\s*(?<x>-?\d+(?:[.,]\d+)?)f?.*?Y\s*[:=]\s*(?<y>-?\d+(?:[.,]\d+)?)f?", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex NamedCoordsRegex();

    [GeneratedRegex(@"^(?<x>-?\d+(?:[.,]\d+)?)\s*[,;\s]\s*(?<y>-?\d+(?:[.,]\d+)?)$")]
    private static partial Regex SimplePairRegex();
}
