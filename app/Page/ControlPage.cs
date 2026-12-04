using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Event;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Página completa de demonstração (<c>ControlPage</c>) exibindo um exemplo interativo
/// de cada componente da API Formiga:
/// Menu superior, Barra de ferramentas, RadioButton, CheckBox, ComboBox, Caixa de Texto,
/// Inputs (Texto, Numérico, Data, Senha), Controlador (1 a 10), RichBox,
/// Painel com Overflow X/Y e barras de rolagem, Imagens (.png e .jpeg) e Menu de Contexto.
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

        // 1. Barra de Menu Superior (com opções suspensas clicáveis)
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

        // 2. Barra de Ferramentas de Ícones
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

        // 3. Barra de Status no rodapé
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
            X = 0f,
            Y = 0f,
            Width = 840f,
            Height = 22f,
            FontSize = 12f,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center
        });
        api.AddToPanel(statusPanel, events.StatusText);

        // 4. Painel principal rolável (Overflow X e Y) que organiza toda a galeria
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
        workspace.Name = "ControlWorkspaceScrollPanel";

        // ============================================================
        // SEÇÃO A: Radio Button, Check Box, Combo Box e Controlador 1..10
        // ============================================================
        FormigaPanel selectionCard = api.CreatePanel(page, new PanelOptions
        {
            X = 0f,
            Y = 0f,
            Width = 420f,
            Height = 300f,
            Padding = new Thickness(14f),
            CornerRadius = 10f
        }, workspace);
        selectionCard.Name = "SelectionCard";

        AddSectionHeading(api, selectionCard, "Seleção e Controlador (1 a 10)", 0f, 0f, 390f);

        AddFieldLabel(api, selectionCard, "Radio Buttons (Grupo único):", 0f, 28f, 200f);
        events.RadioSmall = api.CreateRadioButton(page, new RadioButtonOptions
        {
            Text = "Pequeno",
            GroupName = "tamanho",
            X = 0f,
            Y = 50f,
            Width = 120f,
            OnChanged = isChecked => { if (isChecked) events.SetStatus("Radio selecionado: Pequeno"); }
        }, selectionCard);

        events.RadioMedium = api.CreateRadioButton(page, new RadioButtonOptions
        {
            Text = "Médio",
            GroupName = "tamanho",
            IsChecked = true,
            X = 125f,
            Y = 50f,
            Width = 115f,
            OnChanged = isChecked => { if (isChecked) events.SetStatus("Radio selecionado: Médio"); }
        }, selectionCard);

        events.RadioLarge = api.CreateRadioButton(page, new RadioButtonOptions
        {
            Text = "Grande",
            GroupName = "tamanho",
            X = 245f,
            Y = 50f,
            Width = 120f,
            OnChanged = isChecked => { if (isChecked) events.SetStatus("Radio selecionado: Grande"); }
        }, selectionCard);

        AddFieldLabel(api, selectionCard, "Check Boxes:", 0f, 86f, 180f);
        events.NotifyCheckBox = api.CreateCheckBox(page, new CheckBoxOptions
        {
            Text = "Ativar notificações",
            IsChecked = true,
            X = 0f,
            Y = 108f,
            Width = 190f,
            OnChanged = v => events.SetStatus($"CheckBox Notificações: {(v ? "Marcado" : "Desmarcado")}")
        }, selectionCard);

        events.AutoThemeCheckBox = api.CreateCheckBox(page, new CheckBoxOptions
        {
            Text = "Modo compacto",
            IsChecked = false,
            X = 198f,
            Y = 108f,
            Width = 180f,
            OnChanged = v => events.SetStatus($"CheckBox Modo compacto: {(v ? "Marcado" : "Desmarcado")}")
        }, selectionCard);

        AddFieldLabel(api, selectionCard, "Combo Box (Lista suspensa):", 0f, 146f, 240f);
        events.ComboBox = api.CreateComboBox(page, new ComboBoxOptions
        {
            X = 0f,
            Y = 168f,
            Width = 380f,
            Height = 34f,
            Placeholder = "Escolha um estilo...",
            Items = ["macOS Mojave Light", "Windows Vista Aero", "macOS Mojave Dark", "Personalizado"],
            SelectedIndex = 0,
            OnSelectionChanged = (idx, item) => events.SetStatus($"ComboBox selecionado [{idx}]: {item}")
        }, selectionCard);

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
            X = 0f,
            Y = 216f,
            Width = 380f,
            Height = 52f,
            OnValueChanged = val => events.SetStatus($"Controlador alterado para: {val:0} / 10")
        }, selectionCard);

        // ============================================================
        // SEÇÃO B: Caixa de Texto, Inputs (Texto, Numérico, Data, Senha) & RichBox
        // ============================================================
        FormigaPanel inputsCard = api.CreatePanel(page, new PanelOptions
        {
            X = 436f,
            Y = 0f,
            Width = 440f,
            Height = 300f,
            Padding = new Thickness(14f),
            CornerRadius = 10f
        }, workspace);
        inputsCard.Name = "InputsCard";

        AddSectionHeading(api, inputsCard, "Caixa de Texto, Inputs e RichBox", 0f, 0f, 410f);

        AddFieldLabel(api, inputsCard, "Caixa de Texto:", 0f, 26f, 195f);
        events.NameTextBox = api.CreateTextBox(page, new InputOptions
        {
            X = 0f,
            Y = 44f,
            Width = 198f,
            Height = 32f,
            Placeholder = "Seu nome...",
            Value = "Usuário Formiga",
            OnValueChanged = v => events.SetStatus($"Caixa de Texto: \"{v}\"")
        }, inputsCard);

        AddFieldLabel(api, inputsCard, "Input (Texto):", 210f, 26f, 195f);
        events.FreeTextInput = api.CreateInput(page, new InputOptions
        {
            InputType = InputType.Text,
            X = 210f,
            Y = 44f,
            Width = 198f,
            Height = 32f,
            Placeholder = "Texto livre...",
            Value = "Formiga UI",
            OnValueChanged = v => events.SetStatus($"Input Texto: \"{v}\"")
        }, inputsCard);

        AddFieldLabel(api, inputsCard, "Input (Numérico):", 0f, 84f, 125f);
        events.NumericInput = api.CreateInput(page, new InputOptions
        {
            InputType = InputType.Numeric,
            X = 0f,
            Y = 102f,
            Width = 126f,
            Height = 32f,
            Value = "42",
            MinValue = 0,
            MaxValue = 9999,
            Step = 1,
            OnValueChanged = v => events.SetStatus($"Input Numérico: {v}")
        }, inputsCard);

        AddFieldLabel(api, inputsCard, "Input (Data):", 138f, 84f, 125f);
        events.DateInput = api.CreateInput(page, new InputOptions
        {
            InputType = InputType.Date,
            X = 138f,
            Y = 102f,
            Width = 130f,
            Height = 32f,
            Value = "04/12/2026",
            OnValueChanged = v => events.SetStatus($"Input Data: {v}")
        }, inputsCard);

        AddFieldLabel(api, inputsCard, "Input (Senha):", 280f, 84f, 128f);
        events.PasswordInput = api.CreateInput(page, new InputOptions
        {
            InputType = InputType.Password,
            X = 280f,
            Y = 102f,
            Width = 128f,
            Height = 32f,
            Value = "senha123",
            ShowPasswordToggle = true,
            OnValueChanged = v => events.SetStatus($"Input Senha atualizado ({v.Length} caracteres)")
        }, inputsCard);

        AddFieldLabel(api, inputsCard, "RichBox (Campo prolongado multilinha):", 0f, 144f, 360f);
        events.RichBox = api.CreateRichBox(page, new RichBoxOptions
        {
            X = 0f,
            Y = 164f,
            Width = 408f,
            Height = 106f,
            Text = "Este é um RichBox (campo prolongado).\nClique aqui para digitar várias linhas, usar Enter, Backspace ou rolar o texto com o mouse.",
            OnTextChanged = v => events.SetStatus($"RichBox atualizado ({v.Length} caracteres)")
        }, inputsCard);

        // ============================================================
        // SEÇÃO C: Painel com Overflow X e Y (Barras de Rolagem)
        // ============================================================
        FormigaPanel overflowCard = api.CreatePanel(page, new PanelOptions
        {
            X = 0f,
            Y = 316f,
            Width = 420f,
            Height = 250f,
            Padding = new Thickness(14f),
            CornerRadius = 10f
        }, workspace);
        overflowCard.Name = "OverflowCard";

        AddSectionHeading(api, overflowCard, "Painel com Overflow X e Y (Scrollbars)", 0f, 0f, 390f);
        AddFieldLabel(api, overflowCard, "Arraste as barras X/Y ou use a roda do mouse (Shift = horizontal):", 0f, 24f, 390f);

        FormigaPanel scrollDemoPanel = api.CreatePanel(page, new PanelOptions
        {
            X = 0f,
            Y = 48f,
            Width = 390f,
            Height = 172f,
            CornerRadius = 8f,
            Padding = new Thickness(12f),
            OverflowX = OverflowMode.Auto,
            OverflowY = OverflowMode.Auto,
            BackgroundColor = new FormigaColor(10, 132, 255, 18)
        }, overflowCard);
        scrollDemoPanel.Name = "OverflowDemoPanel";

        // Adiciona uma grade 4x4 maior que a viewport (640 x 300) para ativar Overflow X e Y
        string[] badgeColors = ["#0A84FF", "#6366F1", "#10B981", "#F59E0B"];
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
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
        // SEÇÃO D: Imagens .PNG e .JPEG com controle de Largura, Altura e Escala
        // ============================================================
        FormigaPanel imagesCard = api.CreatePanel(page, new PanelOptions
        {
            X = 436f,
            Y = 316f,
            Width = 440f,
            Height = 250f,
            Padding = new Thickness(14f),
            CornerRadius = 10f,
            OverflowX = OverflowMode.Auto
        }, workspace);
        imagesCard.Name = "ImagesCard";

        AddSectionHeading(api, imagesCard, "Imagens (.PNG e .JPEG) — Largura, Altura e Escala", 0f, 0f, 412f);

        events.PngImage = api.CreateImage(page, new ImageOptions
        {
            SourcePath = Path.Combine("app", "Assets", "formiga_badge.png"),
            X = 0f,
            Y = 30f,
            Width = 130f,
            Height = 130f,
            ScaleMode = ImageScaleMode.Contain,
            CornerRadius = 10f,
            BorderWidth = 1.2f
        }, imagesCard);
        events.PngImage.Name = "SamplePngImage";

        events.JpegImage = api.CreateImage(page, new ImageOptions
        {
            SourcePath = Path.Combine("app", "Assets", "formiga_landscape.jpeg"),
            X = 146f,
            Y = 30f,
            Width = 250f,
            Height = 130f,
            ScaleMode = ImageScaleMode.Cover,
            CornerRadius = 10f,
            BorderWidth = 1.2f
        }, imagesCard);
        events.JpegImage.Name = "SampleJpegImage";

        events.ImageSizeLabel = new FormigaText(new TextOptions
        {
            X = 0f,
            Y = 166f,
            Width = 410f,
            Height = 20f,
            FontSize = 11.5f,
            FontColor = api.Application.ThemeManager.CurrentTheme.MutedTextColor
        });
        api.AddToPanel(imagesCard, events.ImageSizeLabel);
        events.UpdateImageSizeLabel();

        var growBtn = new FormigaButton(new ButtonOptions
        {
            Text = "+ Tamanho",
            X = 0f,
            Y = 190f,
            Width = 110f,
            Height = 30f,
            FontSize = 12f
        });
        api.AddToPanel(imagesCard, growBtn);
        api.OnEvent(growBtn, APIFormiga.Events.ViewEventType.OnClick, _ => events.ResizeImages(20f, 14f));

        var shrinkBtn = new FormigaButton(new ButtonOptions
        {
            Text = "− Tamanho",
            X = 118f,
            Y = 190f,
            Width = 110f,
            Height = 30f,
            FontSize = 12f
        });
        api.AddToPanel(imagesCard, shrinkBtn);
        api.OnEvent(shrinkBtn, APIFormiga.Events.ViewEventType.OnClick, _ => events.ResizeImages(-20f, -14f));

        var scaleBtn = new FormigaButton(new ButtonOptions
        {
            Text = "Alternar Escala",
            X = 236f,
            Y = 190f,
            Width = 140f,
            Height = 30f,
            FontSize = 12f
        });
        api.AddToPanel(imagesCard, scaleBtn);
        api.OnEvent(scaleBtn, APIFormiga.Events.ViewEventType.OnClick, _ => events.CycleImageScaleMode());

        // ============================================================
        // SEÇÃO E: Menu de Contexto (Botão Direito do Mouse)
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

        // Menu de contexto específico ao clicar com o botão direito sobre a imagem JPEG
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

        // Menu de contexto personalizado via evento OnRightClick exclusivo para a Caixa de Texto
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

        // Menu de contexto personalizado via evento OnRightClick exclusivo para o Controlador (1 a 10)
        api.OnRightClick(events.Slider, args =>
        {
            args.ShowContextMenu(
            [
                new MenuOption { Text = "Definir Mínimo (1)", Icon = "controls", OnClick = () => { events.Slider.Value = 1f; events.SetStatus("Controlador definido para 1 via menu do componente."); } },
                new MenuOption { Text = "Definir Centro (5)", Icon = "controls", OnClick = () => { events.Slider.Value = 5f; events.SetStatus("Controlador definido para 5 via menu do componente."); } },
                new MenuOption { Text = "Definir Máximo (10)", Icon = "controls", OnClick = () => { events.Slider.Value = 10f; events.SetStatus("Controlador definido para 10 via menu do componente."); } }
            ]);
        });

        api.Application.WindowManager.RecalculateLayout(page);
        return page;
    }

    private static void AddSectionHeading(FormigaAPI api, FormigaPanel parent, string title, float x, float y, float width)
    {
        var heading = new FormigaText(new TextOptions
        {
            Text = title,
            X = x,
            Y = y,
            Width = width,
            Height = 22f,
            FontSize = 14f,
            Bold = true
        });
        api.AddToPanel(parent, heading);
    }

    private static void AddFieldLabel(FormigaAPI api, FormigaPanel parent, string text, float x, float y, float width)
    {
        var label = new FormigaText(new TextOptions
        {
            Text = text,
            X = x,
            Y = y,
            Width = width,
            Height = 18f,
            FontSize = 12f,
            FontColor = api.Application.ThemeManager.CurrentTheme.MutedTextColor
        });
        api.AddToPanel(parent, label);
    }
}
