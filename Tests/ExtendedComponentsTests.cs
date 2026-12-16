using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Page;
using SDL3;
using SkiaSharp;
using Xunit;

namespace FormigaPresentationView.Tests;

public sealed class ExtendedComponentsTests
{
    [Fact]
    public void ProgressBar_SupportsDeterminateReferenceAndAutomaticModesUpTo100Percent()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("ProgressTest", 640, 360);

        bool manualCompleted = false;
        FormigaProgressBar manual = api.CreateProgressBar(page, new ProgressBarOptions
        {
            Mode = ProgressBarMode.Determinate,
            Min = 0f,
            Max = 200f,
            Value = 50f,
            SmoothTransition = false,
            X = 20,
            Y = 20,
            Width = 300,
            Height = 24,
            OnCompleted = () => manualCompleted = true
        });

        Assert.Equal(25f, manual.Percentage, 1);
        Assert.False(manual.IsCompleted);

        manual.SetPercentage(100f);
        Assert.True(manual.IsCompleted);
        Assert.True(manualCompleted);
        Assert.Equal(200f, manual.Value, 1);

        bool autoCompleted = false;
        FormigaProgressBar auto = api.CreateProgressBar(page, new ProgressBarOptions
        {
            Mode = ProgressBarMode.Automatic,
            AutoDurationSeconds = 1.0f,
            AutoStart = true,
            AutoLoop = false,
            X = 20,
            Y = 70,
            Width = 300,
            Height = 24,
            OnCompleted = () => autoCompleted = true
        });

        // Avança 0.5s em passos de 0.1s -> ~50%
        for (int i = 0; i < 5; i++)
            api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.InRange(auto.Percentage, 45f, 55f);
        Assert.False(autoCompleted);

        // Avança mais 0.6s -> atinge 100% e dispara OnCompleted
        for (int i = 0; i < 6; i++)
            api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.Equal(100f, auto.Percentage, 1);
        Assert.True(auto.IsCompleted);
        Assert.True(autoCompleted);
    }

    [Fact]
    public void SplashScreen_AutoAdvancesProgress_ClosesItself_AndOpensMainPage()
    {
        using var api = new FormigaAPI();
        bool splashFinished = false;
        FormigaPage? createdMain = null;

        FormigaSplashScreen splash = api.ShowSplashScreen(new SplashScreenOptions
        {
            Title = "App Splash",
            Subtitle = "Carregando...",
            DurationSeconds = 0.5f,
            AutoAdvance = true,
            AutoCloseOnComplete = true,
            MainPageFactory = () =>
            {
                createdMain = api.CreatePage("MainAfterSplash", 800, 500);
                return createdMain;
            },
            OnCompleted = () => splashFinished = true
        });

        Assert.True(splash.Page.IsSplashScreen);
        Assert.True(splash.Page.HideStandartMenu);
        Assert.False(splash.IsCompleted);
        Assert.Same(splash, api.Application.ActiveSplashScreen);

        // Avança 0.6s até o SplashScreen completar automaticamente
        for (int i = 0; i < 6; i++)
            api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.True(splash.IsCompleted);
        Assert.True(splash.IsClosed);
        Assert.True(splashFinished);
        Assert.Null(api.Application.ActiveSplashScreen);
        Assert.NotNull(createdMain);
        Assert.Same(createdMain, api.Application.WindowManager.MainPage);
        Assert.False(createdMain!.IsClosed);
    }

    [Fact]
    public void DateTimePicker_OpensPopup_SelectsCalendarDay_AndAdjustsTime()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("DateTimeTest", 640, 480);

        DateTime initial = new(2026, 12, 16, 14, 30, 0);
        DateTime? lastChanged = null;

        FormigaDateTimePicker picker = api.CreateDateTimePicker(page, new DateTimePickerOptions
        {
            Mode = DateTimePickerMode.DateTime,
            Value = initial,
            X = 40,
            Y = 40,
            Width = 220,
            Height = 36,
            OnValueChanged = dt => lastChanged = dt
        });

        Assert.Equal("16/12/2026 14:30", picker.FormattedText);
        Assert.False(picker.IsOpen);

        // Clica no campo para abrir o calendário popup
        api.Application.InputManager.HandlePointerDown(page, picker.Bounds.CenterX, picker.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, picker.Bounds.CenterX, picker.Bounds.CenterY);
        Assert.True(picker.IsOpen);

        // Clica no dia 20 do mês exibido
        var day20 = picker.GetCalendarDayCells().First(c => c.IsCurrentMonth && c.Date.Day == 20);
        api.Application.InputManager.HandlePointerDown(page, day20.Rect.CenterX, day20.Rect.CenterY);
        api.Application.InputManager.HandlePointerUp(page, day20.Rect.CenterX, day20.Rect.CenterY);
        Assert.Equal(20, picker.Value.Day);
        Assert.Equal(20, lastChanged?.Day);

        // Aumenta a hora (+1) e o minuto (+1) pelos botões do popup
        var (_, _, _, hourUp, _, minUp, _, confirmBtn) = picker.GetPopupControlRects();
        api.Application.InputManager.HandlePointerDown(page, hourUp.CenterX, hourUp.CenterY);
        api.Application.InputManager.HandlePointerUp(page, hourUp.CenterX, hourUp.CenterY);
        api.Application.InputManager.HandlePointerDown(page, minUp.CenterX, minUp.CenterY);
        api.Application.InputManager.HandlePointerUp(page, minUp.CenterX, minUp.CenterY);
        Assert.Equal(15, picker.Value.Hour);
        Assert.Equal(31, picker.Value.Minute);

        // Confirma e fecha o popup
        api.Application.InputManager.HandlePointerDown(page, confirmBtn.CenterX, confirmBtn.CenterY);
        api.Application.InputManager.HandlePointerUp(page, confirmBtn.CenterX, confirmBtn.CenterY);
        Assert.False(picker.IsOpen);
    }

    [Fact]
    public void ToastNotification_StaysVisibleForXSeconds_ThenFadesOutInLightOpacity()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("ToastTest", 720, 480);

        bool closedFired = false;
        FormigaToast toast = api.ShowToast(page, new ToastOptions
        {
            Title = "Salvo",
            Message = "Arquivo salvo com sucesso!",
            Type = ToastType.Success,
            DurationSeconds = 2.0f,
            FadeInDurationSeconds = 0.2f,
            FadeOutDurationSeconds = 0.6f,
            OnClosed = () => closedFired = true
        });

        Assert.Single(page.ActiveToasts);

        // Após 0.5s: totalmente visível (opacidade == 1)
        for (int i = 0; i < 5; i++)
            api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.Equal(1f, toast.CurrentOpacity, 2);
        Assert.False(toast.IsFadingOut);
        Assert.False(toast.IsExpired);

        // Após 2.3s (meio do fade-out): em leve opacidade (0 < opacidade < 1)
        for (int i = 0; i < 18; i++)
            api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.True(toast.IsFadingOut);
        Assert.InRange(toast.CurrentOpacity, 0.05f, 0.95f);
        Assert.False(toast.IsExpired);

        // Após mais 0.5s: opacidade chegou a 0 e toast foi removido automaticamente
        for (int i = 0; i < 5; i++)
            api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.True(toast.IsExpired);
        Assert.Equal(0f, toast.CurrentOpacity, 2);
        Assert.True(closedFired);
        Assert.Empty(page.ActiveToasts);
    }

    [Fact]
    public void WebBrowser_RespectsPositionAndSize_ParsesHtml_ClicksLinks_AndTracksHistory()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("WebTest", 900, 600);

        FormigaWebBrowser browser = api.CreateWebBrowser(page, new WebBrowserOptions
        {
            X = 60,
            Y = 50,
            Width = 620,
            Height = 400,
            HtmlContent = """
                <html>
                  <head><title>Página Teste</title></head>
                  <body>
                    <h1>Olá Web</h1>
                    <p>Conteúdo embarcado no FormigaWebBrowser.</p>
                    <a href="about:formiga">Ir para Home</a>
                  </body>
                </html>
                """
        });

        Assert.Equal(new RectF(60, 50, 620, 400), browser.Bounds);
        Assert.Equal("Página Teste", browser.PageTitle);
        Assert.Contains(browser.DocumentBlocks, b => b.Kind == WebBlockKind.Heading1 && b.Text == "Olá Web");
        Assert.Contains(browser.DocumentBlocks, b => b.Kind == WebBlockKind.Link && b.Href == "about:formiga");

        // Renderiza para gerar regiões de clique dos links
        var info = new SKImageInfo(page.Width, page.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        api.Application.Renderer.RenderRootPage(page, new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            DpiScale = 1f,
            LogicalWidth = page.Width,
            LogicalHeight = page.Height
        });

        Assert.NotEmpty(browser.LinkHitRegions);
        WebLinkHitRegion link = browser.LinkHitRegions[0];

        // Clica no link renderizado -> navega para about:formiga e ativa botão Voltar
        api.Application.InputManager.HandlePointerDown(page, link.Bounds.CenterX, link.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, link.Bounds.CenterX, link.Bounds.CenterY);

        Assert.Equal("about:formiga", browser.Url);
        Assert.True(browser.CanGoBack);

        // Redimensionamento dinâmico do WebBrowser
        browser.Layout.X = 100;
        browser.Layout.Width = 500;
        browser.Layout.Height = 320;
        api.Application.WindowManager.RecalculateLayout(page);
        Assert.Equal(new RectF(100, 50, 500, 320), browser.Bounds);
    }

    [Fact]
    public void TreeView_ExpandsAndCollapsesLevelsOnClick_AndKeyboardNavigation()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("TreeTest", 640, 480);

        var root = new TreeNode("Raiz", isExpanded: false);
        var level1 = root.AddChild("Nível 1", isExpanded: false);
        level1.AddChild("Folha A");
        level1.AddChild("Folha B");

        FormigaTreeView tree = api.CreateTreeView(page, new TreeViewOptions
        {
            Title = "Árvore",
            X = 20,
            Y = 20,
            Width = 280,
            Height = 260,
            Nodes = [root]
        });

        // Inicialmente apenas o nó raiz está visível
        Assert.Single(tree.GetVisibleNodes());

        // Clica na linha 0 (Raiz) -> revela Nível 1
        RectF rootRow = tree.GetRowRect(0);
        api.Application.InputManager.HandlePointerDown(page, rootRow.CenterX, rootRow.CenterY);
        api.Application.InputManager.HandlePointerUp(page, rootRow.CenterX, rootRow.CenterY);
        Assert.True(root.IsExpanded);
        Assert.Equal(2, tree.GetVisibleNodes().Count);

        // Clica na linha 1 (Nível 1) -> revela Folha A e Folha B
        RectF level1Row = tree.GetRowRect(1);
        api.Application.InputManager.HandlePointerDown(page, level1Row.CenterX, level1Row.CenterY);
        api.Application.InputManager.HandlePointerUp(page, level1Row.CenterX, level1Row.CenterY);
        Assert.True(level1.IsExpanded);
        Assert.Equal(4, tree.GetVisibleNodes().Count);

        // Clica novamente na linha 0 (Raiz) -> encolhe toda a subárvore
        api.Application.InputManager.HandlePointerDown(page, rootRow.CenterX, rootRow.CenterY);
        api.Application.InputManager.HandlePointerUp(page, rootRow.CenterX, rootRow.CenterY);
        Assert.False(root.IsExpanded);
        Assert.Single(tree.GetVisibleNodes());

        // Seta Direita expande o nó raiz selecionado
        api.Application.InputManager.HandleKeyDown(page, (uint)SDL.Keycode.Right);
        Assert.True(root.IsExpanded);
    }

    [Theory]
    [InlineData(ThemePreset.Light)]
    [InlineData(ThemePreset.Dark)]
    [InlineData(ThemePreset.Glass)]
    public void AdvancedKitPage_RendersAllNewComponentsWithoutErrors(ThemePreset preset)
    {
        using var api = new FormigaAPI();
        api.ThemeApp(preset);

        FormigaPage host = api.CreatePage("Host", 1080, 680);
        FormigaPage kit = AdvancedKitPage.Create(api, host, outside: false);
        api.ShowToast(host, "Toast de teste", ToastType.Info, 3.0f);
        api.Application.AnimationEngine.Update(0.5f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.Contains(kit.EnumerateAllViews(), v => v is FormigaProgressBar);
        Assert.Contains(kit.EnumerateAllViews(), v => v is FormigaDateTimePicker);
        Assert.Contains(kit.EnumerateAllViews(), v => v is FormigaWebBrowser);
        Assert.Contains(kit.EnumerateAllViews(), v => v is FormigaTreeView);

        var info = new SKImageInfo(host.Width, host.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        api.Application.Renderer.RenderRootPage(host, new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            DpiScale = 1f,
            LogicalWidth = host.Width,
            LogicalHeight = host.Height
        });

        using SKPixmap pixmap = surface.PeekPixels();
        Assert.True(pixmap.GetPixelColor(host.Width / 2, host.Height / 2).Alpha > 0);
    }
}
