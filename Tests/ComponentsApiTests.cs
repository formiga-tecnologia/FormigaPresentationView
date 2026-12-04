using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Event;
using FormigaPresentationView.app.Page;
using SDL3;
using SkiaSharp;
using Xunit;

namespace FormigaPresentationView.Tests;

public sealed class ComponentsApiTests
{
    [Fact]
    public void MenuBar_ExpandsDropdown_AndClickingOptionOpensControlPage()
    {
        using var api = new FormigaAPI();
        var events = new GreetingEvents(api);
        FormigaPage mainPage = MainPage.Create(api, events);

        FormigaMenuBar? menuBar = mainPage.Views.OfType<FormigaMenuBar>().FirstOrDefault();
        Assert.NotNull(menuBar);
        Assert.True(menuBar!.Items.Count >= 2);

        // Clica no item de topo "Controles" (índice 1)
        RectF controlesTopRect = menuBar.GetTopItemRect(1);
        api.Application.InputManager.HandlePointerDown(mainPage, controlesTopRect.CenterX, controlesTopRect.CenterY);
        api.Application.InputManager.HandlePointerUp(mainPage, controlesTopRect.CenterX, controlesTopRect.CenterY);

        Assert.True(menuBar.IsExpanded);
        Assert.Equal(1, menuBar.OpenMenuIndex);

        // Clica na primeira opção do menu suspenso ("Abrir ControlPage")
        RectF container = mainPage.GetClientRect(api.Application.ThemeManager.CurrentTheme.TitleBarHeight);
        RectF optionRect = menuBar.GetDropdownOptionRect(1, 0, container);
        api.Application.InputManager.HandlePointerDown(mainPage, optionRect.CenterX, optionRect.CenterY);
        api.Application.InputManager.HandlePointerUp(mainPage, optionRect.CenterX, optionRect.CenterY);

        Assert.False(menuBar.IsExpanded);
        Assert.Contains(mainPage.ChildPages, p => p.Title.Contains("ControlPage") && !p.IsClosed);
    }

    [Fact]
    public void ToolBar_ClickingIconExecutesAction()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("ToolBarTest", 640, 400);

        int actionCount = 0;
        FormigaToolBar tb = api.CreateToolBar(page, new ToolBarOptions
        {
            Y = 0,
            Items =
            [
                new ToolBarItem { Id = "save", Icon = "save", Tooltip = "Salvar", OnClick = () => actionCount++ },
                ToolBarItem.Separator(),
                new ToolBarItem { Id = "info", Icon = "info", Tooltip = "Info", OnClick = () => actionCount += 10 }
            ]
        });

        RectF saveRect = tb.GetItemRect(0);
        api.Application.InputManager.HandlePointerDown(page, saveRect.CenterX, saveRect.CenterY);
        api.Application.InputManager.HandlePointerUp(page, saveRect.CenterX, saveRect.CenterY);
        Assert.Equal(1, actionCount);

        RectF infoRect = tb.GetItemRect(2);
        api.Application.InputManager.HandlePointerDown(page, infoRect.CenterX, infoRect.CenterY);
        api.Application.InputManager.HandlePointerUp(page, infoRect.CenterX, infoRect.CenterY);
        Assert.Equal(11, actionCount);
    }

    [Fact]
    public void RadioButton_CheckBox_ComboBox_And_Slider_WorkInteractively()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("FormControls", 800, 600);

        // RadioButtons (grupo único)
        FormigaRadioButton r1 = api.CreateRadioButton(page, new RadioButtonOptions { Text = "A", GroupName = "g1", IsChecked = true, X = 20, Y = 20 });
        FormigaRadioButton r2 = api.CreateRadioButton(page, new RadioButtonOptions { Text = "B", GroupName = "g1", X = 20, Y = 55 });
        FormigaRadioButton rOther = api.CreateRadioButton(page, new RadioButtonOptions { Text = "Outro", GroupName = "g2", IsChecked = true, X = 220, Y = 20 });

        api.Application.InputManager.HandlePointerDown(page, r2.Bounds.CenterX, r2.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, r2.Bounds.CenterX, r2.Bounds.CenterY);
        Assert.False(r1.IsChecked);
        Assert.True(r2.IsChecked);
        Assert.True(rOther.IsChecked); // grupo diferente permanece inalterado

        // CheckBox
        bool? lastCheck = null;
        FormigaCheckBox cb = api.CreateCheckBox(page, new CheckBoxOptions { Text = "Aceitar", X = 20, Y = 100, OnChanged = v => lastCheck = v });
        api.Application.InputManager.HandlePointerDown(page, cb.Bounds.CenterX, cb.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, cb.Bounds.CenterX, cb.Bounds.CenterY);
        Assert.True(cb.IsChecked);
        Assert.True(lastCheck);

        // ComboBox
        string? selectedText = null;
        FormigaComboBox combo = api.CreateComboBox(page, new ComboBoxOptions
        {
            X = 20,
            Y = 150,
            Width = 220,
            Items = ["Item 1", "Item 2", "Item 3"],
            OnSelectionChanged = (_, txt) => selectedText = txt
        });

        api.Application.InputManager.HandlePointerDown(page, combo.Bounds.CenterX, combo.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, combo.Bounds.CenterX, combo.Bounds.CenterY);
        Assert.True(combo.IsOpen);

        RectF item2Rect = combo.GetDropdownItemScreenRect(1);
        api.Application.InputManager.HandlePointerDown(page, item2Rect.CenterX, item2Rect.CenterY);
        api.Application.InputManager.HandlePointerUp(page, item2Rect.CenterX, item2Rect.CenterY);
        Assert.False(combo.IsOpen);
        Assert.Equal(1, combo.SelectedIndex);
        Assert.Equal("Item 2", selectedText);

        // Slider (Controlador 1 a 10)
        float? sliderChanged = null;
        FormigaSlider slider = api.CreateSlider(page, new SliderOptions
        {
            X = 20,
            Y = 240,
            Width = 260,
            Min = 1,
            Max = 10,
            Step = 1,
            Value = 5,
            OnValueChanged = v => sliderChanged = v
        });

        RectF incRect = slider.GetIncrementButtonRect();
        api.Application.InputManager.HandlePointerDown(page, incRect.CenterX, incRect.CenterY);
        api.Application.InputManager.HandlePointerUp(page, incRect.CenterX, incRect.CenterY);
        Assert.Equal(6, slider.IntValue);
        Assert.Equal(6f, sliderChanged);

        // Arrasta até o extremo direito -> valor 10
        RectF track = slider.GetTrackRect();
        api.Application.InputManager.HandlePointerDown(page, track.X + 4f, track.CenterY);
        api.Application.InputManager.HandlePointerMove(page, track.Right + 20f, track.CenterY);
        api.Application.InputManager.HandlePointerUp(page, track.Right + 20f, track.CenterY);
        Assert.Equal(10, slider.IntValue);
    }

    [Fact]
    public void Inputs_And_RichBox_SupportAllModesAndEditing()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("InputsTest", 800, 600);

        FormigaTextBox textBox = api.CreateTextBox(page, new InputOptions { X = 20, Y = 20 });
        FormigaInput numInput = api.CreateInput(page, new InputOptions { InputType = InputType.Numeric, X = 20, Y = 70, MinValue = 0, MaxValue = 100 });
        FormigaInput dateInput = api.CreateInput(page, new InputOptions { InputType = InputType.Date, X = 20, Y = 120 });
        FormigaInput passInput = api.CreateInput(page, new InputOptions { InputType = InputType.Password, X = 20, Y = 170 });
        FormigaRichBox richBox = api.CreateRichBox(page, new RichBoxOptions { X = 20, Y = 220, Width = 320, Height = 100 });

        // Foca TextBox e digita
        api.Application.InputManager.HandlePointerDown(page, textBox.Bounds.CenterX, textBox.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, textBox.Bounds.CenterX, textBox.Bounds.CenterY);
        api.Application.InputManager.HandleTextInput(page, "Olá Mundo");
        Assert.Equal("Olá Mundo", textBox.Value);

        // Input Numérico filtra letras e aceita incremento
        api.Application.InputManager.HandlePointerDown(page, numInput.Bounds.CenterX, numInput.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, numInput.Bounds.CenterX, numInput.Bounds.CenterY);
        api.Application.InputManager.HandleTextInput(page, "abc15xyz");
        Assert.Equal("15", numInput.Value);
        Assert.True(numInput.TryGetNumericValue(out double numVal) && numVal == 15d);
        numInput.IncrementNumeric();
        Assert.Equal("16", numInput.Value);

        // Input Data formata automaticamente DD/MM/AAAA
        api.Application.InputManager.HandlePointerDown(page, dateInput.Bounds.CenterX, dateInput.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, dateInput.Bounds.CenterX, dateInput.Bounds.CenterY);
        api.Application.InputManager.HandleTextInput(page, "04122026");
        Assert.Equal("04/12/2026", dateInput.Value);
        Assert.True(dateInput.TryGetDateValue(out DateTime parsedDate));
        Assert.Equal(new DateTime(2026, 12, 4), parsedDate);

        // Input Senha mascara por padrão e revela ao clicar no ícone do olho
        api.Application.InputManager.HandlePointerDown(page, passInput.Bounds.X + 10f, passInput.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, passInput.Bounds.X + 10f, passInput.Bounds.CenterY);
        api.Application.InputManager.HandleTextInput(page, "segredo");
        Assert.Equal("segredo", passInput.Value);
        Assert.Equal("•••••••", passInput.GetDisplayText());

        RectF eyeRect = passInput.GetPasswordToggleRect();
        api.Application.InputManager.HandlePointerDown(page, eyeRect.CenterX, eyeRect.CenterY);
        api.Application.InputManager.HandlePointerUp(page, eyeRect.CenterX, eyeRect.CenterY);
        Assert.True(passInput.IsPasswordVisible);
        Assert.Equal("segredo", passInput.GetDisplayText());

        // RichBox multilinha com Enter e Backspace
        api.Application.InputManager.HandlePointerDown(page, richBox.Bounds.CenterX, richBox.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, richBox.Bounds.CenterX, richBox.Bounds.CenterY);
        api.Application.InputManager.HandleTextInput(page, "Linha 1");
        api.Application.InputManager.HandleKeyDown(page, (uint)SDL.Keycode.Return);
        api.Application.InputManager.HandleTextInput(page, "Linha 2x");
        api.Application.InputManager.HandleKeyDown(page, (uint)SDL.Keycode.Backspace);
        Assert.Equal("Linha 1\nLinha 2", richBox.Text);
    }

    [Fact]
    public void Panel_OverflowXY_ShowsScrollbars_ScrollsWithWheelAndThumbDrag_AndHitsScrolledChild()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("OverflowTest", 600, 450);

        FormigaPanel panel = api.CreatePanel(page, new PanelOptions
        {
            X = 20,
            Y = 20,
            Width = 260,
            Height = 180,
            OverflowX = OverflowMode.Auto,
            OverflowY = OverflowMode.Auto
        });

        int clickedFarButton = 0;
        var farBtn = new FormigaButton(new ButtonOptions
        {
            Text = "Distante",
            X = 360,
            Y = 280,
            Width = 120,
            Height = 40
        });
        api.AddToPanel(panel, farBtn);
        api.OnEvent(farBtn, APIFormiga.Events.ViewEventType.OnClick, _ => clickedFarButton++);

        Assert.True(panel.HasHorizontalScrollbar);
        Assert.True(panel.HasVerticalScrollbar);
        Assert.True(panel.MaxScrollX > 0f);
        Assert.True(panel.MaxScrollY > 0f);

        // Roda do mouse rola verticalmente
        api.Application.InputManager.HandlePointerMove(page, panel.Bounds.CenterX, panel.Bounds.CenterY);
        api.Application.InputManager.HandleMouseWheel(page, 0f, -2f);
        Assert.True(panel.ScrollY > 0f);

        // Arrasta barra horizontal até o fim e barra vertical até o fim
        RectF hThumb = panel.GetHorizontalScrollbarThumbRect();
        api.Application.InputManager.HandlePointerDown(page, hThumb.CenterX, hThumb.CenterY);
        api.Application.InputManager.HandlePointerMove(page, panel.Bounds.Right, hThumb.CenterY);
        api.Application.InputManager.HandlePointerUp(page, panel.Bounds.Right, hThumb.CenterY);
        Assert.Equal(panel.MaxScrollX, panel.ScrollX, 1);

        panel.ScrollY = panel.MaxScrollY;

        // Agora o botão distante está visível na viewport: clicar nele em coordenadas de tela deve disparar OnClick
        float screenX = farBtn.Bounds.CenterX - panel.ScrollX;
        float screenY = farBtn.Bounds.CenterY - panel.ScrollY;
        Assert.True(panel.GetViewportRect().Contains(screenX, screenY));

        api.Application.InputManager.HandlePointerDown(page, screenX, screenY);
        api.Application.InputManager.HandlePointerUp(page, screenX, screenY);
        Assert.Equal(1, clickedFarButton);
    }

    [Fact]
    public void Image_LoadsPngAndJpeg_AndControlsWidthHeightAndScaleMode()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("ImagesTest", 700, 450);

        FormigaImage pngImg = api.CreateImage(page, new ImageOptions
        {
            SourcePath = Path.Combine("app", "Assets", "formiga_badge.png"),
            X = 20,
            Y = 20,
            Width = 140,
            Height = 140,
            ScaleMode = ImageScaleMode.Contain
        });

        FormigaImage jpegImg = api.CreateImage(page, new ImageOptions
        {
            SourcePath = Path.Combine("app", "Assets", "formiga_landscape.jpeg"),
            X = 180,
            Y = 20,
            Width = 240,
            Height = 140,
            ScaleMode = ImageScaleMode.Cover
        });

        Assert.True(pngImg.IsLoaded, pngImg.LoadError);
        Assert.True(jpegImg.IsLoaded, jpegImg.LoadError);
        Assert.True(pngImg.NaturalWidth > 0 && pngImg.NaturalHeight > 0);
        Assert.True(jpegImg.NaturalWidth > 0 && jpegImg.NaturalHeight > 0);

        pngImg.SetSize(200, 180);
        api.Application.WindowManager.RecalculateLayout(page);
        Assert.Equal(200f, pngImg.Bounds.Width);
        Assert.Equal(180f, pngImg.Bounds.Height);
    }

    [Fact]
    public void ContextMenu_OpensOnRightClick_ClampsInsideWindow_AndExecutesOption()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("ContextMenuTest", 500, 350);

        int pageAction = 0;
        int viewAction = 0;

        api.CreateContextMenu(page, new ContextMenuOptions
        {
            Items =
            [
                new MenuOption { Text = "Ação da Página", OnClick = () => pageAction++ }
            ]
        });

        FormigaButton btn = api.CreateButton(page, "Alvo", x: 40, y: 40, width: 120, height: 36);
        api.CreateContextMenu(btn, new ContextMenuOptions
        {
            Items =
            [
                new MenuOption { Text = "Ação do Botão", OnClick = () => viewAction++ }
            ]
        });

        // Clique direito próximo à borda inferior direita: deve abrir contido na janela
        api.Application.InputManager.HandleRightClick(page, 490f, 340f);
        Assert.NotNull(page.ActiveContextMenu);
        Assert.True(page.ActiveContextMenu!.IsOpen);
        Assert.True(page.ActiveContextMenu.Bounds.Right <= page.Width);
        Assert.True(page.ActiveContextMenu.Bounds.Bottom <= page.Height);

        RectF firstOpt = page.ActiveContextMenu.GetItemRect(0);
        api.Application.InputManager.HandlePointerDown(page, firstOpt.CenterX, firstOpt.CenterY);
        api.Application.InputManager.HandlePointerUp(page, firstOpt.CenterX, firstOpt.CenterY);
        Assert.Equal(1, pageAction);
        Assert.Null(page.ActiveContextMenu);

        // Clique direito sobre o botão específico deve abrir o menu de contexto do botão
        api.Application.InputManager.HandleRightClick(page, btn.Bounds.CenterX, btn.Bounds.CenterY);
        Assert.NotNull(page.ActiveContextMenu);
        RectF btnOpt = page.ActiveContextMenu!.GetItemRect(0);
        api.Application.InputManager.HandlePointerDown(page, btnOpt.CenterX, btnOpt.CenterY);
        api.Application.InputManager.HandlePointerUp(page, btnOpt.CenterX, btnOpt.CenterY);
        Assert.Equal(1, viewAction);
    }

    [Theory]
    [InlineData(ThemePreset.MacOsMojaveLight)]
    [InlineData(ThemePreset.MacOsMojaveDark)]
    [InlineData(ThemePreset.WindowsVistaAero)]
    public void ControlPage_RendersAllComponentsAndOverlaysAcrossAllThemes(ThemePreset preset)
    {
        using var api = new FormigaAPI();
        api.ThemeApp(preset);

        FormigaPage controlPage = ControlPage.Create(api, parentPage: null, outside: false);

        // Confirma presença de todos os tipos solicitados na ControlPage
        List<FormigaView> allViews = controlPage.EnumerateAllViews().ToList();
        Assert.Contains(allViews, v => v is FormigaMenuBar);
        Assert.Contains(allViews, v => v is FormigaToolBar);
        Assert.Contains(allViews, v => v is FormigaRadioButton);
        Assert.Contains(allViews, v => v is FormigaCheckBox);
        Assert.Contains(allViews, v => v is FormigaComboBox);
        Assert.Contains(allViews, v => v is FormigaTextBox);
        Assert.Contains(allViews, v => v is FormigaInput { InputType: InputType.Text });
        Assert.Contains(allViews, v => v is FormigaInput { InputType: InputType.Numeric });
        Assert.Contains(allViews, v => v is FormigaInput { InputType: InputType.Date });
        Assert.Contains(allViews, v => v is FormigaInput { InputType: InputType.Password });
        Assert.Contains(allViews, v => v is FormigaSlider);
        Assert.Contains(allViews, v => v is FormigaRichBox);
        Assert.Contains(allViews, v => v is FormigaPanel { HasHorizontalScrollbar: true, HasVerticalScrollbar: true });
        Assert.True(allViews.OfType<FormigaImage>().Count(i => i.IsLoaded) >= 2);
        Assert.NotNull(controlPage.ContextMenu);

        // Abre menu superior, ComboBox e menu de contexto para exercitar também o render de overlays
        FormigaMenuBar mb = allViews.OfType<FormigaMenuBar>().First();
        mb.OpenMenu(0);
        controlPage.ContextMenu!.Show(controlPage, 200f, 180f);

        var info = new SKImageInfo(controlPage.Width, controlPage.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        api.Application.Renderer.RenderRootPage(controlPage, new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            DpiScale = 1f,
            LogicalWidth = controlPage.Width,
            LogicalHeight = controlPage.Height
        });

        using SKPixmap pixmap = surface.PeekPixels();
        SKColor samplePixel = pixmap.GetPixelColor(controlPage.Width / 2, controlPage.Height / 2);
        Assert.True(samplePixel.Alpha > 0);
    }

    [Fact]
    public void EmbeddedWindow_ResizesByDraggingBorderAndCorner_OnlyWhenResizeIsTrue()
    {
        using var api = new FormigaAPI();
        FormigaPage main = api.CreatePage("Main", 900, 640);
        FormigaPage resizableChild = api.CreatePage(new PageOptions
        {
            Title = "Redimensionável",
            X = 60,
            Y = 60,
            Width = 360,
            Height = 240,
            Outside = false,
            Resize = true,
            Parent = main
        });

        FormigaPage fixedChild = api.CreatePage(new PageOptions
        {
            Title = "Fixo",
            X = 480,
            Y = 60,
            Width = 300,
            Height = 200,
            Outside = false,
            Resize = false,
            Parent = main
        });

        Assert.True(resizableChild.Resize);
        Assert.False(fixedChild.Resize);

        // Arrasta o canto inferior direito da janela redimensionável (+120x, +80y)
        float cornerX = resizableChild.X + resizableChild.Width - 3f;
        float cornerY = resizableChild.Y + resizableChild.Height - 3f;
        api.Application.InputManager.HandlePointerDown(main, cornerX, cornerY);
        api.Application.InputManager.HandlePointerMove(main, cornerX + 120f, cornerY + 80f);
        api.Application.InputManager.HandlePointerUp(main, cornerX + 120f, cornerY + 80f);

        Assert.Equal(480, resizableChild.Width);
        Assert.Equal(320, resizableChild.Height);

        // Tenta arrastar a borda da janela com Resize = false -> não deve redimensionar
        float fixedCornerX = fixedChild.X + fixedChild.Width - 2f;
        float fixedCornerY = fixedChild.Y + fixedChild.Height - 2f;
        api.Application.InputManager.HandlePointerDown(main, fixedCornerX, fixedCornerY);
        api.Application.InputManager.HandlePointerMove(main, fixedCornerX + 100f, fixedCornerY + 90f);
        api.Application.InputManager.HandlePointerUp(main, fixedCornerX + 100f, fixedCornerY + 90f);

        Assert.Equal(300, fixedChild.Width);
        Assert.Equal(200, fixedChild.Height);
    }

    [Fact]
    public void InputAndRichBox_SupportMouseClickDragSelection_DoubleClickSelectAll_AndReplacement()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("TextSelectionTest", 700, 500);

        FormigaInput input = api.CreateInput(page, new InputOptions
        {
            InputType = InputType.Text,
            Value = "Formiga UI",
            X = 30,
            Y = 30,
            Width = 260,
            Height = 34
        });

        FormigaRichBox richBox = api.CreateRichBox(page, new RichBoxOptions
        {
            Text = "Primeira linha\nSegunda linha",
            X = 30,
            Y = 90,
            Width = 300,
            Height = 120
        });

        // 1. Arrasta da direita até a esquerda dentro do input para selecionar todo o texto com o mouse
        api.Application.InputManager.HandlePointerDown(page, input.Bounds.Right - 4f, input.Bounds.CenterY);
        api.Application.InputManager.HandlePointerMove(page, input.Bounds.X + 2f, input.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, input.Bounds.X + 2f, input.Bounds.CenterY);

        Assert.True(input.HasSelection);
        Assert.Equal("Formiga UI", input.SelectedText);

        // Digitar substitui todo o texto selecionado
        api.Application.InputManager.HandleTextInput(page, "Novo Valor");
        Assert.Equal("Novo Valor", input.Value);
        Assert.False(input.HasSelection);

        // 2. Duplo clique seleciona todo o texto do campo imediatamente
        api.Application.InputManager.HandlePointerDown(page, input.Bounds.CenterX, input.Bounds.CenterY, clickCount: 2);
        api.Application.InputManager.HandlePointerUp(page, input.Bounds.CenterX, input.Bounds.CenterY);
        Assert.Equal("Novo Valor", input.SelectedText);

        // Backspace apaga toda a seleção
        api.Application.InputManager.HandleKeyDown(page, (uint)SDL.Keycode.Backspace);
        Assert.Equal(string.Empty, input.Value);

        // 3. Seleção por arraste e Ctrl+A no RichBox
        api.Application.InputManager.HandlePointerDown(page, richBox.Bounds.X + 12f, richBox.Bounds.Y + 12f);
        api.Application.InputManager.HandlePointerMove(page, richBox.Bounds.Right - 16f, richBox.Bounds.Y + 50f);
        api.Application.InputManager.HandlePointerUp(page, richBox.Bounds.Right - 16f, richBox.Bounds.Y + 50f);
        Assert.True(richBox.HasSelection);

        api.Application.InputManager.HandleKeyDown(page, (uint)SDL.Keycode.A, ctrlHeld: true);
        Assert.Equal("Primeira linha\nSegunda linha", richBox.SelectedText);
    }

    [Fact]
    public void Scrollbar_ClickAndHoldOnTrackOrThumb_DragsSmoothlyIncludingNestedScrolledPanels()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("NestedScrollTest", 700, 500);

        FormigaPanel outerPanel = api.CreatePanel(page, new PanelOptions
        {
            X = 10,
            Y = 10,
            Width = 420,
            Height = 260,
            OverflowX = OverflowMode.Auto,
            OverflowY = OverflowMode.Auto
        });

        // Painel interno posicionado abaixo para obrigar rolagem do painel externo primeiro
        FormigaPanel innerPanel = api.CreatePanel(page, new PanelOptions
        {
            X = 10,
            Y = 180,
            Width = 340,
            Height = 180,
            OverflowX = OverflowMode.Auto,
            OverflowY = OverflowMode.Auto
        }, outerPanel);

        api.AddToPanel(innerPanel, new FormigaButton(new ButtonOptions
        {
            Text = "Interno Distante",
            X = 480,
            Y = 360,
            Width = 120,
            Height = 40
        }));

        // 1. Clica e segura diretamente na trilha (fora do thumb) do painel externo e arrasta para baixo
        RectF outerTrack = outerPanel.GetVerticalScrollbarTrackRect();
        api.Application.InputManager.HandlePointerDown(page, outerTrack.CenterX, outerTrack.Bottom - 20f);
        Assert.True(outerPanel.ScrollY > 0f);
        Assert.Same(outerPanel, api.Application.InputManager.State.DraggingScrollbarPanel);

        api.Application.InputManager.HandlePointerMove(page, outerTrack.CenterX, outerTrack.Bottom);
        api.Application.InputManager.HandlePointerUp(page, outerTrack.CenterX, outerTrack.Bottom);
        Assert.Equal(outerPanel.MaxScrollY, outerPanel.ScrollY, 1);

        // 2. Com o painel externo já rolado, clica e segura na barra horizontal do painel interno e arrasta sem salto
        RectF innerHTrack = innerPanel.GetHorizontalScrollbarTrackRect();
        float innerHTrackScreenX = innerHTrack.X + 10f - outerPanel.ScrollX;
        float innerHTrackScreenY = innerHTrack.CenterY - outerPanel.ScrollY;

        api.Application.InputManager.HandlePointerDown(page, innerHTrackScreenX, innerHTrackScreenY);
        Assert.Same(innerPanel, api.Application.InputManager.State.DraggingScrollbarPanel);

        api.Application.InputManager.HandlePointerMove(page, innerHTrackScreenX + 120f, innerHTrackScreenY);
        api.Application.InputManager.HandlePointerUp(page, innerHTrackScreenX + 120f, innerHTrackScreenY);
        Assert.True(innerPanel.ScrollX > 50f);
    }

    [Fact]
    public void RightClick_OnComponentWithOnRightClickEvent_ShowsPersonalizedComponentMenuExclusively()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("RightClickEventMenu", 600, 400);

        int pageMenuClicks = 0;
        int componentMenuClicks = 0;

        // Menu padrão da página
        api.CreateContextMenu(page, new ContextMenuOptions
        {
            Items =
            [
                new MenuOption { Text = "Menu da Página", OnClick = () => pageMenuClicks++ }
            ]
        });

        // Componente com evento OnRightClick personalizado
        FormigaTextBox textBox = api.CreateTextBox(page, new InputOptions
        {
            X = 40,
            Y = 40,
            Width = 220,
            Height = 34,
            Value = "Teste"
        });

        api.OnRightClick(textBox, args =>
        {
            args.ShowContextMenu(
            [
                new MenuOption { Text = "Menu Exclusivo do Campo", OnClick = () => componentMenuClicks++ }
            ]);
        });

        // Clique direito DENTRO do componente -> abre SOMENTE o menu personalizado do componente
        api.Application.InputManager.HandleRightClick(page, textBox.Bounds.CenterX, textBox.Bounds.CenterY);
        Assert.NotNull(page.ActiveContextMenu);
        Assert.Single(page.ActiveContextMenu!.Items);
        Assert.Equal("Menu Exclusivo do Campo", page.ActiveContextMenu.Items[0].Text);

        RectF compOpt = page.ActiveContextMenu.GetItemRect(0);
        api.Application.InputManager.HandlePointerDown(page, compOpt.CenterX, compOpt.CenterY);
        api.Application.InputManager.HandlePointerUp(page, compOpt.CenterX, compOpt.CenterY);
        Assert.Equal(1, componentMenuClicks);
        Assert.Equal(0, pageMenuClicks);

        // Clique direito FORA do componente -> abre o menu padrão da página
        api.Application.InputManager.HandleRightClick(page, 400f, 300f);
        Assert.NotNull(page.ActiveContextMenu);
        Assert.Equal("Menu da Página", page.ActiveContextMenu!.Items[0].Text);
    }

    [Fact]
    public void ControlPage_SpreadsLayoutProportionallyAcrossSmallAndLargeWindowSizes()
    {
        using var api = new FormigaAPI();
        FormigaPage controlPage = ControlPage.Create(api, parentPage: null, outside: true);

        FormigaPanel selectionCard = controlPage.EnumerateAllViews().OfType<FormigaPanel>().First(p => p.Name == "SelectionCard");
        FormigaPanel inputsCard = controlPage.EnumerateAllViews().OfType<FormigaPanel>().First(p => p.Name == "InputsCard");
        FormigaPanel overflowCard = controlPage.EnumerateAllViews().OfType<FormigaPanel>().First(p => p.Name == "OverflowCard");
        FormigaPanel imagesCard = controlPage.EnumerateAllViews().OfType<FormigaPanel>().First(p => p.Name == "ImagesCard");
        FormigaPanel workspace = controlPage.EnumerateAllViews().OfType<FormigaPanel>().First(p => p.Name == "ControlWorkspaceScrollPanel");

        float initialSelectionW = selectionCard.Bounds.Width;
        float initialInputsX = inputsCard.Bounds.X;

        // 1. Aumenta a janela para tamanho grande (ex.: maximizada 1600x920)
        controlPage.Width = 1600;
        controlPage.Height = 920;
        api.Application.WindowManager.RecalculateLayout(controlPage);

        // Todos os 4 cards devem expandir e espalhar por toda a largura/altura da janela sem sobreposição
        Assert.True(selectionCard.Bounds.Width > initialSelectionW + 250f);
        Assert.True(inputsCard.Bounds.X > initialInputsX + 250f);
        Assert.True(inputsCard.Bounds.X > selectionCard.Bounds.Right);
        Assert.True(overflowCard.Bounds.Y > selectionCard.Bounds.Bottom);
        Assert.True(imagesCard.Bounds.Right > 1540f);
        Assert.True(imagesCard.Bounds.Bottom > 840f);
        Assert.False(workspace.HasHorizontalScrollbar);
        Assert.False(workspace.HasVerticalScrollbar);

        // 2. Reduz a janela para tamanho pequeno (520x380): mantém estrutura intacta sem sobrepor cards e ativa scrollbars
        controlPage.Width = 520;
        controlPage.Height = 380;
        api.Application.WindowManager.RecalculateLayout(controlPage);

        Assert.True(inputsCard.Bounds.X > selectionCard.Bounds.Right);
        Assert.True(overflowCard.Bounds.Y > selectionCard.Bounds.Bottom);
        Assert.True(workspace.HasHorizontalScrollbar);
        Assert.True(workspace.HasVerticalScrollbar);
    }

    [Fact]
    public void TextPages_MainPageAndHelloUserPage_SpreadProportionallyWhenResized()
    {
        using var api = new FormigaAPI();
        var events = new GreetingEvents(api);
        FormigaPage mainPage = MainPage.Create(api, events);

        FormigaPanel mainCard = mainPage.Views.OfType<FormigaPanel>().First();
        FormigaText helloWorld = mainPage.Views.OfType<FormigaText>().First(t => t.Text == "Hello World");
        FormigaButton sayHi = mainPage.Views.OfType<FormigaButton>().First(b => b.Text == "Say HI");

        float smallW = mainCard.Bounds.Width;
        float smallFont = helloWorld.FontSize ?? 0f;

        // Expande MainPage para 1600x900
        mainPage.Width = 1600;
        mainPage.Height = 900;
        api.Application.WindowManager.RecalculateLayout(mainPage);

        Assert.True(mainCard.Bounds.Width > smallW + 400f);
        Assert.True(helloWorld.Bounds.Width > 1000f);
        Assert.True((helloWorld.FontSize ?? 0f) > smallFont);
        Assert.True(sayHi.Bounds.Y > helloWorld.Bounds.Bottom);

        // Abre HelloUserPage e redimensiona para maior
        events.HandleSayHiClick(mainPage);
        FormigaPage helloPage = mainPage.ChildPages[0];
        FormigaText helloUser = helloPage.Views.OfType<FormigaText>().First(t => t.Text == "Hello User");
        FormigaButton okBtn = helloPage.Views.OfType<FormigaButton>().First(b => b.Text == "OK");

        float initialOkW = okBtn.Bounds.Width;
        float initialHelloFont = helloUser.FontSize ?? 0f;

        api.Application.WindowManager.ResizeEmbeddedPage(helloPage, 60f, 60f, 700f, 420f);
        Assert.True(okBtn.Bounds.Width > initialOkW + 60f);
        Assert.True((helloUser.FontSize ?? 0f) > initialHelloFont);
        Assert.True(okBtn.Bounds.Y > helloUser.Bounds.Bottom);
    }
}
