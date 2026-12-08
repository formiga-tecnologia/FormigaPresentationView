using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Event;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Página completa de demonstração (<c>ControlPage</c>) exibindo um exemplo interativo
/// de cada componente da API Formiga com layout totalmente proporcional/responsivo:
/// ao aumentar ou reduzir a janela, todo o conteúdo se redistribui mantendo a mesma organização.
/// </summary>
public static class ControlPage
{
    public static FormigaPage Create(FormigaAPI api, FormigaPage? parentPage = null, bool outside = false)
    {
        var events = new ControlEvents(api);

        FormigaPage page = api.CreatePage(new PageOptions
        {
            Title = "ControlPage — Galeria de Componentes Formiga",
            Width = outside ? 960 : 880,
            Height = outside ? 660 : 560,
            DisplayMode = WindowDisplayMode.Normal,
            Outside = outside,
            Resize = true,
            Parent = parentPage
        });

        // 1. Barra de Menu Superior (sempre 100% da largura da janela)
        FormigaMenuBar menuBar = api.CreateMenuBar(page, new MenuBarOptions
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
                        new MenuOption { Text = "Preencher Exemplo", Icon = "check", Shortcut = "Ex.", OnClick = events.FillSampleValues },
                        new MenuOption { Text = "Resetar Campos", Icon = "reset", OnClick = events.ResetAllFields },
                        MenuOption.Separator(),
                        new MenuOption { Text = "Fechar ControlPage", Icon = "trash", Shortcut = "Esc", OnClick = () => events.ClosePage(page) }
                    ]
                },
                new MenuBarItem
                {
                    Text = "Controles",
                    Options =
                    [
                        new MenuOption { Text = "Controlador no Máximo (10)", Icon = "controls", OnClick = () => { if (events.Slider is not null) events.Slider.Value = 10f; events.SetStatus("Controlador definido para 10."); } },
                        new MenuOption { Text = "Controlador no Mínimo (1)", Icon = "controls", OnClick = () => { if (events.Slider is not null) events.Slider.Value = 1f; events.SetStatus("Controlador definido para 1."); } },
                        MenuOption.Separator(),
                        new MenuOption { Text = "Aumentar Imagens (+20px)", Icon = "zoom-in", OnClick = () => events.ResizeImages(20f, 14f) },
                        new MenuOption { Text = "Reduzir Imagens (-20px)", Icon = "zoom-out", OnClick = () => events.ResizeImages(-20f, -14f) }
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
                },
                new MenuBarItem
                {
                    Text = "Ajuda",
                    Options =
                    [
                        new MenuOption { Text = "Mostrar Resumo dos Valores", Icon = "info", OnClick = events.ShowSummary }
                    ]
                }
            ]
        });
        menuBar.Name = "ControlMenuBar";

        // 2. Barra de Ferramentas de Ícones (sempre 100% da largura)
        FormigaToolBar toolBar = api.CreateToolBar(page, new ToolBarOptions
        {
            Y = 30f,
            Height = 40f,
            Items =
            [
                new ToolBarItem { Id = "fill", Icon = "check", Text = "Exemplo", ShowLabel = true, Tooltip = "Preencher todos os controles com exemplo", OnClick = events.FillSampleValues },
                new ToolBarItem { Id = "reset", Icon = "reset", Tooltip = "Resetar todos os campos", OnClick = events.ResetAllFields },
                ToolBarItem.Separator(),
                new ToolBarItem { Id = "zoomIn", Icon = "zoom-in", Tooltip = "Aumentar largura e altura das imagens", OnClick = () => events.ResizeImages(20f, 14f) },
                new ToolBarItem { Id = "zoomOut", Icon = "zoom-out", Tooltip = "Reduzir largura e altura das imagens", OnClick = () => events.ResizeImages(-20f, -14f) },
                new ToolBarItem { Id = "scale", Icon = "image", Tooltip = "Alternar ScaleMode das imagens (.png e .jpeg)", OnClick = events.CycleImageScaleMode },
                ToolBarItem.Separator(),
                new ToolBarItem { Id = "theme", Icon = "theme", Tooltip = "Alternar tema da aplicação", OnClick = events.CycleTheme },
                new ToolBarItem { Id = "info", Icon = "info", Tooltip = "Exibir resumo dos valores atuais", OnClick = events.ShowSummary }
            ]
        });
        toolBar.Name = "ControlToolBar";

        // 3. Barra de Status no rodapé (sempre 100% da largura)
        FormigaPanel statusPanel = api.CreatePanel(page, new PanelOptions
        {
            Height = 30f,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Bottom,
            CornerRadius = 0f,
            Padding = new Thickness(12f, 4f)
        });
        statusPanel.Name = "ControlStatusPanel";

        events.StatusText = new FormigaText(new TextOptions
        {
            Text = "Pronto! Interaja com os controles ou clique com o botão direito para abrir o Menu de Contexto.",
            Height = 22f,
            FontSize = 12f,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center
        });
        api.AddToPanel(statusPanel, events.StatusText);

        // 4. Painel principal responsivo (espalha o grid 2x2 em toda a janela e ativa scrollbars quando muito pequena)
        FormigaPanel workspace = api.CreatePanel(page, new PanelOptions
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0f, 70f, 0f, 30f),
            Padding = new Thickness(14f),
            CornerRadius = 0f,
            OverflowX = OverflowMode.Auto,
            OverflowY = OverflowMode.Auto,
            MinContentWidth = 840f,
            MinContentHeight = 540f,
            BackgroundColor = FormigaColor.Transparent,
            BorderColor = FormigaColor.Transparent
        });
        workspace.Name = "ControlWorkspaceScrollPanel";

        // ============================================================
        // SEÇÃO A (Superior Esquerdo): RadioButton, CheckBox, ComboBox & Slider
        // ============================================================
        FormigaPanel selectionCard = api.CreatePanel(page, new PanelOptions
        {
            Padding = new Thickness(14f),
            CornerRadius = 10f
        }, workspace);
        selectionCard.Name = "SelectionCard";
        SetResponsiveBox(selectionCard, xPct: 0f, yPct: 0f, wPct: 0.49f, hPct: 0.52f);

        AddSectionHeading(api, selectionCard, "Seleção e Controlador (1 a 10)", 0f, 0f, 1f);

        AddFieldLabel(api, selectionCard, "Radio Buttons (Grupo único):", 0f, 0.11f, 1f);
        events.RadioSmall = api.CreateRadioButton(page, new RadioButtonOptions
        {
            Text = "Pequeno",
            GroupName = "tamanho",
            Height = 28f,
            OnChanged = isChecked => { if (isChecked) events.SetStatus("Radio selecionado: Pequeno"); }
        }, selectionCard);
        SetResponsiveBox(events.RadioSmall, xPct: 0f, yPct: 0.19f, wPct: 0.32f, hPct: null);

        events.RadioMedium = api.CreateRadioButton(page, new RadioButtonOptions
        {
            Text = "Médio",
            GroupName = "tamanho",
            IsChecked = true,
            Height = 28f,
            OnChanged = isChecked => { if (isChecked) events.SetStatus("Radio selecionado: Médio"); }
        }, selectionCard);
        SetResponsiveBox(events.RadioMedium, xPct: 0.34f, yPct: 0.19f, wPct: 0.32f, hPct: null);

        events.RadioLarge = api.CreateRadioButton(page, new RadioButtonOptions
        {
            Text = "Grande",
            GroupName = "tamanho",
            Height = 28f,
            OnChanged = isChecked => { if (isChecked) events.SetStatus("Radio selecionado: Grande"); }
        }, selectionCard);
        SetResponsiveBox(events.RadioLarge, xPct: 0.68f, yPct: 0.19f, wPct: 0.32f, hPct: null);

        AddFieldLabel(api, selectionCard, "Check Boxes:", 0f, 0.33f, 1f);
        events.NotifyCheckBox = api.CreateCheckBox(page, new CheckBoxOptions
        {
            Text = "Ativar notificações",
            IsChecked = true,
            Height = 28f,
            OnChanged = v => events.SetStatus($"CheckBox Notificações: {(v ? "Marcado" : "Desmarcado")}")
        }, selectionCard);
        SetResponsiveBox(events.NotifyCheckBox, xPct: 0f, yPct: 0.41f, wPct: 0.50f, hPct: null);

        events.AutoThemeCheckBox = api.CreateCheckBox(page, new CheckBoxOptions
        {
            Text = "Modo compacto",
            IsChecked = false,
            Height = 28f,
            OnChanged = v => events.SetStatus($"CheckBox Modo compacto: {(v ? "Marcado" : "Desmarcado")}")
        }, selectionCard);
        SetResponsiveBox(events.AutoThemeCheckBox, xPct: 0.52f, yPct: 0.41f, wPct: 0.48f, hPct: null);

        AddFieldLabel(api, selectionCard, "Combo Box (Lista suspensa):", 0f, 0.55f, 1f);
        events.ComboBox = api.CreateComboBox(page, new ComboBoxOptions
        {
            Height = 34f,
            Placeholder = "Escolha um estilo...",
            Items = ["macOS Mojave Light", "Windows Vista Aero", "macOS Mojave Dark", "Personalizado"],
            SelectedIndex = 0,
            OnSelectionChanged = (idx, item) => events.SetStatus($"ComboBox selecionado [{idx}]: {item}")
        }, selectionCard);
        SetResponsiveBox(events.ComboBox, xPct: 0f, yPct: 0.63f, wPct: 1f, hPct: null);

        events.Slider = api.CreateSlider(page, new SliderOptions
        {
            Label = "Controlador (1 a 10)",
            Min = 1f,
            Max = 10f,
            Step = 1f,
            Value = 6f,
            ShowTicks = true,
            ShowValue = true,
            ShowStepButtons = true,
            Height = 52f,
            OnValueChanged = val => events.SetStatus($"Controlador alterado para: {val:0} / 10")
        }, selectionCard);
        SetResponsiveBox(events.Slider, xPct: 0f, yPct: 0.80f, wPct: 1f, hPct: null);

        // ============================================================
        // SEÇÃO B (Superior Direito): Caixa de Texto, Inputs & RichBox
        // ============================================================
        FormigaPanel inputsCard = api.CreatePanel(page, new PanelOptions
        {
            Padding = new Thickness(14f),
            CornerRadius = 10f
        }, workspace);
        inputsCard.Name = "InputsCard";
        SetResponsiveBox(inputsCard, xPct: 0.51f, yPct: 0f, wPct: 0.49f, hPct: 0.52f);

        AddSectionHeading(api, inputsCard, "Caixa de Texto, Inputs e RichBox", 0f, 0f, 1f);

        AddFieldLabel(api, inputsCard, "Caixa de Texto:", 0f, 0.10f, 0.48f);
        events.NameTextBox = api.CreateTextBox(page, new InputOptions
        {
            Height = 32f,
            Placeholder = "Seu nome...",
            Value = "Usuário Formiga",
            OnValueChanged = v => events.SetStatus($"Caixa de Texto: \"{v}\"")
        }, inputsCard);
        SetResponsiveBox(events.NameTextBox, xPct: 0f, yPct: 0.17f, wPct: 0.48f, hPct: null);

        AddFieldLabel(api, inputsCard, "Input (Texto):", 0.52f, 0.10f, 0.48f);
        events.FreeTextInput = api.CreateInput(page, new InputOptions
        {
            InputType = InputType.Text,
            Height = 32f,
            Placeholder = "Texto livre...",
            Value = "Formiga UI",
            OnValueChanged = v => events.SetStatus($"Input Texto: \"{v}\"")
        }, inputsCard);
        SetResponsiveBox(events.FreeTextInput, xPct: 0.52f, yPct: 0.17f, wPct: 0.48f, hPct: null);

        AddFieldLabel(api, inputsCard, "Input (Numérico):", 0f, 0.32f, 0.31f);
        events.NumericInput = api.CreateInput(page, new InputOptions
        {
            InputType = InputType.Numeric,
            Height = 32f,
            Value = "42",
            MinValue = 0,
            MaxValue = 9999,
            Step = 1,
            OnValueChanged = v => events.SetStatus($"Input Numérico: {v}")
        }, inputsCard);
        SetResponsiveBox(events.NumericInput, xPct: 0f, yPct: 0.39f, wPct: 0.31f, hPct: null);

        AddFieldLabel(api, inputsCard, "Input (Data):", 0.345f, 0.32f, 0.31f);
        events.DateInput = api.CreateInput(page, new InputOptions
        {
            InputType = InputType.Date,
            Height = 32f,
            Value = "04/12/2026",
            OnValueChanged = v => events.SetStatus($"Input Data: {v}")
        }, inputsCard);
        SetResponsiveBox(events.DateInput, xPct: 0.345f, yPct: 0.39f, wPct: 0.31f, hPct: null);

        AddFieldLabel(api, inputsCard, "Input (Senha):", 0.69f, 0.32f, 0.31f);
        events.PasswordInput = api.CreateInput(page, new InputOptions
        {
            InputType = InputType.Password,
            Height = 32f,
            Value = "senha123",
            ShowPasswordToggle = true,
            OnValueChanged = v => events.SetStatus($"Input Senha atualizado ({v.Length} caracteres)")
        }, inputsCard);
        SetResponsiveBox(events.PasswordInput, xPct: 0.69f, yPct: 0.39f, wPct: 0.31f, hPct: null);

        AddFieldLabel(api, inputsCard, "RichBox (Campo prolongado multilinha):", 0f, 0.54f, 1f);
        events.RichBox = api.CreateRichBox(page, new RichBoxOptions
        {
            Text = "Este é um RichBox (campo prolongado).\nClique aqui para digitar várias linhas, usar Enter, Backspace, selecionar com o mouse ou rolar o texto.",
            OnTextChanged = v => events.SetStatus($"RichBox atualizado ({v.Length} caracteres)")
        }, inputsCard);
        SetResponsiveBox(events.RichBox, xPct: 0f, yPct: 0.62f, wPct: 1f, hPct: 0.38f, minH: 84f);

        // ============================================================
        // SEÇÃO C (Inferior Esquerdo): Painel com Overflow X e Y
        // ============================================================
        FormigaPanel overflowCard = api.CreatePanel(page, new PanelOptions
        {
            Padding = new Thickness(14f),
            CornerRadius = 10f
        }, workspace);
        overflowCard.Name = "OverflowCard";
        SetResponsiveBox(overflowCard, xPct: 0f, yPct: 0.55f, wPct: 0.49f, hPct: 0.45f);

        AddSectionHeading(api, overflowCard, "Painel com Overflow X e Y (Scrollbars)", 0f, 0f, 1f);
        AddFieldLabel(api, overflowCard, "Clique e segure nas barras X/Y ou use a roda do mouse:", 0f, 0.11f, 1f);

        FormigaPanel scrollDemoPanel = api.CreatePanel(page, new PanelOptions
        {
            CornerRadius = 8f,
            Padding = new Thickness(12f),
            OverflowX = OverflowMode.Auto,
            OverflowY = OverflowMode.Auto,
            BackgroundColor = new FormigaColor(10, 132, 255, 18)
        }, overflowCard);
        scrollDemoPanel.Name = "OverflowDemoPanel";
        SetResponsiveBox(scrollDemoPanel, xPct: 0f, yPct: 0.22f, wPct: 1f, hPct: 0.78f, minH: 132f);

        // Grade 7x5 maior que a viewport (inclusive em janelas grandes/maximizadas) para demonstrar Overflow X e Y
        string[] badgeColors = ["#0A84FF", "#6366F1", "#10B981", "#F59E0B"];
        for (int row = 0; row < 5; row++)
        {
            for (int col = 0; col < 7; col++)
            {
                int r = row + 1;
                int c = col + 1;
                var cellBtn = new FormigaButton(new ButtonOptions
                {
                    Text = $"Item L{r}·C{c}",
                    X = col * 155f,
                    Y = row * 72f,
                    Width = 140f,
                    Height = 56f,
                    FontSize = 13f,
                    CornerRadius = 8f,
                    BackgroundColor = FormigaColor.FromHex(badgeColors[(row + col) % badgeColors.Length]),
                    FontColor = FormigaColor.White
                });
                api.AddToPanel(scrollDemoPanel, cellBtn);
                api.OnEvent(cellBtn, APIFormiga.Events.ViewEventType.OnClick, _ =>
                    events.SetStatus($"Botão clicado dentro do painel Overflow X/Y: L{r}·C{c}"));
            }
        }

        // ============================================================
        // SEÇÃO D (Inferior Direito): Imagens .PNG e .JPEG Responsivas
        // ============================================================
        FormigaPanel imagesCard = api.CreatePanel(page, new PanelOptions
        {
            Padding = new Thickness(14f),
            CornerRadius = 10f
        }, workspace);
        imagesCard.Name = "ImagesCard";
        SetResponsiveBox(imagesCard, xPct: 0.51f, yPct: 0.55f, wPct: 0.49f, hPct: 0.45f);

        AddSectionHeading(api, imagesCard, "Imagens (.PNG e .JPEG) — Largura, Altura e Escala", 0f, 0f, 1f);

        FormigaPanel imagesViewport = api.CreatePanel(page, new PanelOptions
        {
            Padding = new Thickness(2f),
            CornerRadius = 6f,
            OverflowX = OverflowMode.Auto,
            OverflowY = OverflowMode.Auto,
            BackgroundColor = FormigaColor.Transparent,
            BorderColor = FormigaColor.Transparent
        }, imagesCard);
        imagesViewport.Name = "ImagesViewportPanel";
        SetResponsiveBox(imagesViewport, xPct: 0f, yPct: 0.13f, wPct: 1f, hPct: 0.56f, minH: 96f);

        events.PngImage = api.CreateImage(page, new ImageOptions
        {
            SourcePath = Path.Combine("app", "Assets", "formiga_badge.png"),
            ScaleMode = ImageScaleMode.Contain,
            CornerRadius = 10f,
            BorderWidth = 1.2f
        }, imagesViewport);
        events.PngImage.Name = "SamplePngImage";
        SetResponsiveBox(events.PngImage, xPct: 0f, yPct: 0f, wPct: 0.35f, hPct: 1f, minW: 84f, minH: 84f);

        events.JpegImage = api.CreateImage(page, new ImageOptions
        {
            SourcePath = Path.Combine("app", "Assets", "formiga_landscape.jpeg"),
            ScaleMode = ImageScaleMode.Cover,
            CornerRadius = 10f,
            BorderWidth = 1.2f
        }, imagesViewport);
        events.JpegImage.Name = "SampleJpegImage";
        SetResponsiveBox(events.JpegImage, xPct: 0.38f, yPct: 0f, wPct: 0.62f, hPct: 1f, minW: 110f, minH: 84f);

        events.ImageSizeLabel = new FormigaText(new TextOptions
        {
            Height = 20f,
            FontSize = 11.5f,
            FontColor = api.Application.ThemeManager.CurrentTheme.MutedTextColor
        });
        api.AddToPanel(imagesCard, events.ImageSizeLabel);
        SetResponsiveBox(events.ImageSizeLabel, xPct: 0f, yPct: 0.72f, wPct: 1f, hPct: null);

        var growBtn = new FormigaButton(new ButtonOptions { Text = "+ Tamanho", Height = 30f, FontSize = 12f });
        api.AddToPanel(imagesCard, growBtn);
        SetResponsiveBox(growBtn, xPct: 0f, yPct: 0.84f, wPct: 0.31f, hPct: null);
        api.OnEvent(growBtn, APIFormiga.Events.ViewEventType.OnClick, _ => events.ResizeImages(20f, 14f));

        var shrinkBtn = new FormigaButton(new ButtonOptions { Text = "− Tamanho", Height = 30f, FontSize = 12f });
        api.AddToPanel(imagesCard, shrinkBtn);
        SetResponsiveBox(shrinkBtn, xPct: 0.33f, yPct: 0.84f, wPct: 0.31f, hPct: null);
        api.OnEvent(shrinkBtn, APIFormiga.Events.ViewEventType.OnClick, _ => events.ResizeImages(-20f, -14f));

        var scaleBtn = new FormigaButton(new ButtonOptions { Text = "Alternar Escala", Height = 30f, FontSize = 12f });
        api.AddToPanel(imagesCard, scaleBtn);
        SetResponsiveBox(scaleBtn, xPct: 0.66f, yPct: 0.84f, wPct: 0.34f, hPct: null);
        api.OnEvent(scaleBtn, APIFormiga.Events.ViewEventType.OnClick, _ => events.CycleImageScaleMode());

        // ============================================================
        // SEÇÃO E: Menus de Contexto (Página + Personalizados por Componente)
        // ============================================================
        api.CreateContextMenu(page, new ContextMenuOptions
        {
            Items =
            [
                new MenuOption { Text = "Preencher Exemplo", Icon = "check", OnClick = events.FillSampleValues },
                new MenuOption { Text = "Resetar Todos os Campos", Icon = "reset", OnClick = events.ResetAllFields },
                MenuOption.Separator(),
                new MenuOption { Text = "Aumentar Imagens", Icon = "zoom-in", OnClick = () => events.ResizeImages(20f, 14f) },
                new MenuOption { Text = "Alternar Tema", Icon = "theme", OnClick = events.CycleTheme },
                MenuOption.Separator(),
                new MenuOption { Text = "Mostrar Resumo", Icon = "info", OnClick = events.ShowSummary },
                new MenuOption { Text = "Fechar ControlPage", Icon = "trash", Shortcut = "Esc", OnClick = () => events.ClosePage(page) }
            ]
        });

        api.CreateContextMenu(events.JpegImage, new ContextMenuOptions
        {
            Items =
            [
                new MenuOption { Text = "Escala: Contain", Icon = "image", OnClick = () => events.SetImageScaleMode(ImageScaleMode.Contain) },
                new MenuOption { Text = "Escala: Cover", Icon = "image", OnClick = () => events.SetImageScaleMode(ImageScaleMode.Cover) },
                new MenuOption { Text = "Escala: Stretch", Icon = "image", OnClick = () => events.SetImageScaleMode(ImageScaleMode.Stretch) },
                MenuOption.Separator(),
                new MenuOption { Text = "Rotacionar +15°", Icon = "refresh", OnClick = () => events.RotateJpeg(15f) },
                new MenuOption { Text = "Resetar Rotação (0°)", Icon = "reset", OnClick = () => { events.JpegImage.RotationDegrees = 0f; events.SetStatus("Rotação redefinida para 0°."); } }
            ]
        });

        api.OnRightClick(events.NameTextBox, args =>
        {
            args.ShowContextMenu(
            [
                new MenuOption { Text = "Selecionar Tudo", Icon = "check", Shortcut = "Ctrl+A", OnClick = () => { events.NameTextBox.SelectAll(); events.SetStatus("Todo o texto da Caixa de Texto foi selecionado."); } },
                new MenuOption { Text = "Preencher Nome Padrão", Icon = "new", OnClick = () => { events.NameTextBox.Value = "Usuário Formiga"; events.SetStatus("Nome restaurado via menu do componente."); } },
                MenuOption.Separator(),
                new MenuOption { Text = "Limpar Campo", Icon = "trash", OnClick = () => { events.NameTextBox.Value = string.Empty; events.SetStatus("Caixa de Texto limpa via menu exclusivo."); } }
            ]);
        });

        api.OnRightClick(events.Slider, args =>
        {
            args.ShowContextMenu(
            [
                new MenuOption { Text = "Definir Mínimo (1)", Icon = "controls", OnClick = () => { events.Slider.Value = 1f; events.SetStatus("Controlador definido para 1 via menu do componente."); } },
                new MenuOption { Text = "Definir Centro (5)", Icon = "controls", OnClick = () => { events.Slider.Value = 5f; events.SetStatus("Controlador definido para 5 via menu do componente."); } },
                new MenuOption { Text = "Definir Máximo (10)", Icon = "controls", OnClick = () => { events.Slider.Value = 10f; events.SetStatus("Controlador definido para 10 via menu do componente."); } }
            ]);
        });

        // Atualiza automaticamente o rótulo de dimensões das imagens sempre que a janela redimensionar
        page.LayoutRecalculated += _ => events.UpdateImageSizeLabel();

        api.Application.WindowManager.RecalculateLayout(page);
        events.UpdateImageSizeLabel();
        return page;
    }

    private static void SetResponsiveBox(
        FormigaView view,
        float xPct,
        float yPct,
        float? wPct,
        float? hPct,
        float minW = 0f,
        float minH = 0f)
    {
        view.Layout.X = 0f;
        view.Layout.Y = 0f;
        view.Layout.XPercent = xPct;
        view.Layout.YPercent = yPct;
        view.Layout.WidthPercent = wPct;
        view.Layout.HeightPercent = hPct;
        if (minW > 0f) view.Layout.MinWidth = minW;
        if (minH > 0f) view.Layout.MinHeight = minH;
    }

    private static void AddSectionHeading(FormigaAPI api, FormigaPanel parent, string title, float xPct, float yPct, float wPct)
    {
        var heading = new FormigaText(new TextOptions
        {
            Text = title,
            Height = 22f,
            FontSize = 14f,
            Bold = true
        });
        api.AddToPanel(parent, heading);
        SetResponsiveBox(heading, xPct, yPct, wPct, null);
    }

    private static void AddFieldLabel(FormigaAPI api, FormigaPanel parent, string text, float xPct, float yPct, float wPct)
    {
        var label = new FormigaText(new TextOptions
        {
            Text = text,
            Height = 18f,
            FontSize = 12f,
            FontColor = api.Application.ThemeManager.CurrentTheme.MutedTextColor
        });
        api.AddToPanel(parent, label);
        SetResponsiveBox(label, xPct, yPct, wPct, null);
    }
}
