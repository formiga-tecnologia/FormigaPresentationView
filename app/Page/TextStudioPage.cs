using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Event;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Página interativa de escrita de textos (<c>TextStudioPage</c>) que demonstra e testa
/// todas as novas funcionalidades juntas:
/// <list type="bullet">
///   <item>Opacidade de componentes por configuração (em criação e em tempo real)</item>
///   <item>Sistema de animação "from → to" (disparada por evento e contínua em loop)</item>
///   <item>Drag and Drop alimentando lista ("arrastar cards" entre listas e reordenação)</item>
///   <item>Drag and Drop de arquivos do computador para o programa</item>
///   <item>Componente de abrir arquivo pelo navegador de arquivos do sistema (<see cref="FormigaFilePicker"/>)</item>
///   <item>Exportar e salvar o texto escrito em arquivo <c>.txt</c> escolhendo o local no navegador do sistema</item>
/// </list>
/// </summary>
public static class TextStudioPage
{
    public static (FormigaPage Page, TextStudioEvents Events) CreateWithEvents(
        FormigaAPI api,
        FormigaPage? parentPage = null,
        bool outside = false)
    {
        var events = new TextStudioEvents(api);

        FormigaPage page = api.CreatePage(new PageOptions
        {
            Title = "Formiga Text Studio — Escrita, Animações, Cards e Arquivos",
            Width = outside ? 1000 : 920,
            Height = outside ? 660 : 580,
            DisplayMode = WindowDisplayMode.Normal,
            Outside = outside,
            Resize = true,
            Parent = parentPage
        });
        events.Page = page;

        // 1. Barra de Menu Superior
        api.CreateMenuBar(page, new MenuBarOptions
        {
            Y = 0f,
            Height = 30f,
            Items =
            [
                new MenuBarItem
                {
                    Text = "Arquivo",
                    Options =
                    [
                        new MenuOption { Text = "Novo Texto", Icon = "new", OnClick = events.ClearEditor },
                        new MenuOption { Text = "Abrir arquivo...", Icon = "open", OnClick = events.OpenTextFileViaDialog },
                        new MenuOption { Text = "Salvar como .txt...", Icon = "save", OnClick = () => events.ExportEditorTextToTxt() },
                        MenuOption.Separator(),
                        new MenuOption { Text = "Fechar Studio", Icon = "trash", Shortcut = "Esc", OnClick = () => api.DeletePage(page) }
                    ]
                },
                new MenuBarItem
                {
                    Text = "Animações",
                    Options =
                    [
                        new MenuOption { Text = "Animar Editor (From → To)", Icon = "refresh", OnClick = events.TriggerHighlightAnimation },
                        new MenuOption { Text = "Pausar / Retomar Pulso Contínuo", Icon = "controls", OnClick = events.ToggleContinuousPulse }
                    ]
                },
                new MenuBarItem
                {
                    Text = "Tema",
                    Options =
                    [
                        new MenuOption { Text = "macOS Mojave Light", Icon = "theme", OnClick = () => events.ApplyTheme(ThemePreset.MacOsMojaveLight) },
                        new MenuOption { Text = "Windows Vista Aero", Icon = "theme", OnClick = () => events.ApplyTheme(ThemePreset.WindowsVistaAero) },
                        new MenuOption { Text = "macOS Mojave Dark", Icon = "theme", OnClick = () => events.ApplyTheme(ThemePreset.MacOsMojaveDark) }
                    ]
                }
            ]
        });

        // 2. Barra de Ferramentas
        api.CreateToolBar(page, new ToolBarOptions
        {
            Y = 30f,
            Height = 40f,
            Items =
            [
                new ToolBarItem { Id = "open", Icon = "open", Text = "Abrir", ShowLabel = true, Tooltip = "Abrir arquivo do PC", OnClick = events.OpenTextFileViaDialog },
                new ToolBarItem { Id = "save", Icon = "save", Text = "Salvar .txt", ShowLabel = true, Tooltip = "Exportar texto como arquivo .txt", OnClick = () => events.ExportEditorTextToTxt() },
                ToolBarItem.Separator(),
                new ToolBarItem { Id = "toCard", Icon = "new", Text = "+ Card", ShowLabel = true, Tooltip = "Criar card arrastável a partir do texto", OnClick = events.CreateCardFromEditorText },
                new ToolBarItem { Id = "anim", Icon = "refresh", Text = "Animar", ShowLabel = true, Tooltip = "Executar animação From → To no editor", OnClick = events.TriggerHighlightAnimation },
                ToolBarItem.Separator(),
                new ToolBarItem { Id = "clear", Icon = "trash", Tooltip = "Limpar texto", OnClick = events.ClearEditor }
            ]
        });

        // 3. Barra de Status no rodapé
        FormigaPanel statusBar = api.CreatePanel(page, new PanelOptions
        {
            Height = 30f,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Bottom,
            CornerRadius = 0f,
            Padding = new Thickness(12f, 4f)
        });

        events.StatusText = new FormigaText(new TextOptions
        {
            Text = "Escreva seu texto, arraste cards entre as listas, solte arquivos do PC ou salve em .txt!",
            Width = 860f,
            Height = 22f,
            FontSize = 12f,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center
        });
        api.AddToPanel(statusBar, events.StatusText);

        // 4. Área principal com scroll
        FormigaPanel workspace = api.CreatePanel(page, new PanelOptions
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0f, 70f, 0f, 30f),
            Padding = new Thickness(14f),
            CornerRadius = 0f,
            OverflowX = OverflowMode.Auto,
            OverflowY = OverflowMode.Auto,
            BackgroundColor = FormigaColor.Transparent,
            BorderColor = FormigaColor.Transparent
        });

        // ============================================================
        // COLUNA ESQUERDA: Escrita de Textos + Opacidade + Animação + Abrir/Salvar
        // ============================================================
        events.EditorCard = api.CreatePanel(page, new PanelOptions
        {
            X = 0f,
            Y = 0f,
            Width = 460f,
            Height = 446f,
            Padding = new Thickness(14f),
            CornerRadius = 10f,
            Opacity = 0.98f
        }, workspace);
        events.EditorCard.Name = "TextStudioEditorCard";

        var heading = new FormigaText(new TextOptions
        {
            Text = "Editor de Textos (.txt)",
            X = 0f,
            Y = 0f,
            Width = 230f,
            Height = 24f,
            FontSize = 15f,
            Bold = true
        });
        api.AddToPanel(events.EditorCard, heading);

        // Badge com animação contínua "from → to" (opacidade 0.35 <-> 1.0)
        events.PulseBadge = api.CreatePanel(page, new PanelOptions
        {
            X = 250f,
            Y = -2f,
            Width = 182f,
            Height = 26f,
            CornerRadius = 13f,
            Padding = new Thickness(6f, 2f),
            BackgroundColor = FormigaColor.FromHex("#0A84FF"),
            BorderColor = FormigaColor.FromHex("#0A84FF"),
            Opacity = 0.85f
        }, events.EditorCard);
        events.PulseBadge.Name = "ContinuousPulseBadge";

        events.PulseBadgeText = new FormigaText(new TextOptions
        {
            Text = "● ANIMAÇÃO CONTÍNUA",
            Width = 170f,
            Height = 22f,
            FontSize = 11f,
            Bold = true,
            FontColor = FormigaColor.White,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        api.AddToPanel(events.PulseBadge, events.PulseBadgeText);

        events.ContinuousPulseAnimation = api.Animate(events.PulseBadge, new FromToAnimationOptions
        {
            Property = AnimationProperty.Opacity,
            From = 0.35f,
            To = 1.0f,
            DurationSeconds = 1.1f,
            Easing = AnimationEasing.EaseInOutSine,
            Continuous = true,
            AutoReverse = true
        });

        api.OnEvent(events.PulseBadge, ViewEventType.OnClick, _ => events.ToggleContinuousPulse());

        // Componente de receber arquivos (Navegador de arquivos + Drag and Drop do PC)
        events.FilePicker = api.CreateFilePicker(page, new FilePickerOptions
        {
            Title = "Abrir ou arrastar arquivo do PC",
            Placeholder = "Solte um .txt aqui ou clique em Abrir arquivo",
            ButtonText = "Abrir arquivo",
            X = 0f,
            Y = 30f,
            Width = 432f,
            Height = 76f,
            AcceptFileDrop = true,
            Filters =
            [
                new FileDialogFilter("Arquivos de Texto (*.txt)", "txt;md;log;csv"),
                new FileDialogFilter("Todos os arquivos", "*")
            ],
            OnFileSelected = file => events.HandleFileReceived(file, events.FilePicker?.LastSource ?? "Arquivo")
        }, events.EditorCard);
        events.FilePicker.Name = "TextStudioFilePicker";

        // Nome do arquivo para exportação .txt
        events.FileNameInput = api.CreateTextBox(page, new InputOptions
        {
            X = 0f,
            Y = 114f,
            Width = 284f,
            Height = 32f,
            Placeholder = "Nome do arquivo (ex.: notas.txt)",
            Value = "meu_texto.txt"
        }, events.EditorCard);
        events.FileNameInput.Name = "FileNameInput";

        FormigaButton saveBtn = new(new ButtonOptions
        {
            Text = "Salvar .txt",
            X = 294f,
            Y = 114f,
            Width = 138f,
            Height = 32f,
            FontSize = 12.5f,
            BackgroundColor = FormigaColor.FromHex("#10B981"),
            FontColor = FormigaColor.White
        });
        api.AddToPanel(events.EditorCard, saveBtn);
        api.OnEvent(saveBtn, ViewEventType.OnClick, _ => events.ExportEditorTextToTxt());

        // Animação "from → to" por evento OnHover / OnHoverExit no botão Salvar
        api.AnimateOnEvent(saveBtn, ViewEventType.OnHover, new FromToAnimationOptions
        {
            Property = AnimationProperty.Scale,
            From = 1.0f,
            To = 1.05f,
            DurationSeconds = 0.16f,
            Easing = AnimationEasing.EaseOutQuad
        });
        api.AnimateOnEvent(saveBtn, ViewEventType.OnHoverExit, new FromToAnimationOptions
        {
            Property = AnimationProperty.Scale,
            From = 1.05f,
            To = 1.0f,
            DurationSeconds = 0.16f,
            Easing = AnimationEasing.EaseOutQuad
        });

        // Campo principal de escrever textos multilinha
        events.EditorRichBox = api.CreateRichBox(page, new RichBoxOptions
        {
            X = 0f,
            Y = 154f,
            Width = 432f,
            Height = 160f,
            Placeholder = "Digite seu texto aqui...",
            Text = "Bem-vindo ao Formiga Text Studio!\nEscreva seu texto aqui, arraste cards para compor o roteiro ou exporte como .txt.",
            OnTextChanged = _ => events.UpdateTextMetrics()
        }, events.EditorCard);
        events.EditorRichBox.Name = "MainTextEditor";

        // Permite também arrastar um arquivo .txt diretamente sobre o editor de texto
        api.OnFileDrop(events.EditorRichBox, args =>
        {
            if (args.DroppedFiles.Count > 0)
            {
                events.HandleFileReceived(args.DroppedFiles[0], "Drag & Drop no Editor");
                args.Handled = true;
            }
        });

        events.MetricsText = new FormigaText(new TextOptions
        {
            X = 0f,
            Y = 318f,
            Width = 432f,
            Height = 18f,
            FontSize = 11.5f,
            FontColor = api.Application.ThemeManager.CurrentTheme.MutedTextColor
        });
        api.AddToPanel(events.EditorCard, events.MetricsText);
        events.UpdateTextMetrics();

        // Slider de Opacidade (20% a 100%)
        events.OpacitySlider = api.CreateSlider(page, new SliderOptions
        {
            Label = "Opacidade do Editor (%)",
            Min = 20f,
            Max = 100f,
            Step = 10f,
            Value = 100f,
            ShowTicks = true,
            ShowValue = true,
            ShowStepButtons = true,
            X = 0f,
            Y = 340f,
            Width = 284f,
            Height = 46f,
            OnValueChanged = events.ApplyEditorOpacity
        }, events.EditorCard);

        FormigaButton animBtn = new(new ButtonOptions
        {
            Text = "Animar (From→To)",
            X = 294f,
            Y = 352f,
            Width = 138f,
            Height = 32f,
            FontSize = 12f,
            BackgroundColor = FormigaColor.FromHex("#6366F1"),
            FontColor = FormigaColor.White
        });
        api.AddToPanel(events.EditorCard, animBtn);
        api.OnEvent(animBtn, ViewEventType.OnClick, _ => events.TriggerHighlightAnimation());

        FormigaButton sendCardBtn = new(new ButtonOptions
        {
            Text = "+ Criar Card do Texto",
            X = 0f,
            Y = 392f,
            Width = 208f,
            Height = 30f,
            FontSize = 12f
        });
        api.AddToPanel(events.EditorCard, sendCardBtn);
        api.OnEvent(sendCardBtn, ViewEventType.OnClick, _ => events.CreateCardFromEditorText());

        FormigaButton applyCardsBtn = new(new ButtonOptions
        {
            Text = "Montar Texto dos Cards",
            X = 220f,
            Y = 392f,
            Width = 212f,
            Height = 30f,
            FontSize = 12f
        });
        api.AddToPanel(events.EditorCard, applyCardsBtn);
        api.OnEvent(applyCardsBtn, ViewEventType.OnClick, _ => events.ApplyScriptCardsToEditor());

        // ============================================================
        // COLUNA DIREITA: Drag and Drop alimentando lista ("Arrastar Cards")
        // ============================================================
        events.IdeasList = api.CreateCardList(page, new CardListOptions
        {
            Title = "Ideias (Arraste os cards)",
            EmptyText = "Sem ideias pendentes",
            X = 476f,
            Y = 0f,
            Width = 408f,
            Height = 216f,
            CardHeight = 52f,
            CardSpacing = 7f,
            Cards =
            [
                new CardItem("1. Introdução", "Apresentação inicial do projeto Formiga.", "Início", FormigaColor.FromHex("#0A84FF"),
                    "Introdução: O FormigaPresentationView permite criar apps desktop multiplataforma com rapidez."),
                new CardItem("2. Recursos", "Opacidade, animações e arquivos nativos.", "Core", FormigaColor.FromHex("#6366F1"),
                    "Recursos: Suporte a opacidade, animações from-to, drag-and-drop de cards e arquivos .txt."),
                new CardItem("3. Conclusão", "Resumo final pronto para exportar .txt.", "Fim", FormigaColor.FromHex("#F59E0B"),
                    "Conclusão: Tudo integrado com testes automatizados e renderização SkiaSharp.")
            ],
            OnCardReordered = args => events.SetStatus($"Card \"{args.Card.Title}\" reordenado em Ideias.")
        }, workspace);
        events.IdeasList.Name = "IdeasCardList";

        events.ScriptList = api.CreateCardList(page, new CardListOptions
        {
            Title = "Roteiro do Texto (Solte cards aqui)",
            EmptyText = "Arraste cards da lista acima para alimentar o texto",
            X = 476f,
            Y = 230f,
            Width = 408f,
            Height = 216f,
            CardHeight = 52f,
            CardSpacing = 7f,
            AccentColor = FormigaColor.FromHex("#10B981"),
            OnCardDropped = events.HandleCardDroppedIntoScript
        }, workspace);
        events.ScriptList.Name = "ScriptCardList";

        // Handler de nível de página para arquivos arrastados em qualquer ponto da janela
        api.OnFileDrop(page, args =>
        {
            if (args.Files.Count > 0)
            {
                events.HandleFileReceived(args.Files[0], "Drag & Drop na Janela");
                args.Handled = true;
            }
        });

        api.Application.WindowManager.RecalculateLayout(page);
        return (page, events);
    }

    public static FormigaPage Create(FormigaAPI api, FormigaPage? parentPage = null, bool outside = false) =>
        CreateWithEvents(api, parentPage, outside).Page;
}
