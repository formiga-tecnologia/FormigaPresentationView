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
}
