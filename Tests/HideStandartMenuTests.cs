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

public sealed class HideStandartMenuTests
{
    [Fact]
    public void HideStandartMenu_DefaultsToFalse_AndAppliesViaConfigAndRuntimeToggle()
    {
        using var defaultApi = new FormigaAPI();
        Assert.False(defaultApi.HideStandartMenu);

        FormigaPage defaultPage = MainPage.Create(defaultApi, new GreetingEvents(defaultApi));
        FormigaMenuBar defaultMenu = defaultPage.Views.OfType<FormigaMenuBar>().Single();
        Assert.False(defaultPage.HideStandartMenu);
        Assert.False(defaultMenu.HasWindowControls);

        // Ativação em tempo de execução reflete imediatamente na janela nativa e no MenuBar
        defaultApi.HideStandartMenu = true;
        Assert.True(defaultPage.HideStandartMenu);
        Assert.True(defaultMenu.HasWindowControls);

        // Desativação em tempo de execução restaura o modo padrão
        defaultApi.HideStandartMenu = false;
        Assert.False(defaultPage.HideStandartMenu);
        Assert.False(defaultMenu.HasWindowControls);
    }

    [Fact]
    public void HideStandartMenu_ConfiguredOnApp_AppliesToNativePages_NotEmbeddedOrDevMode()
    {
        using var api = new FormigaAPI(new FormigaAppConfig
        {
            HideStandartMenu = true,
            DevMode = true
        });
        Assert.True(api.HideStandartMenu);

        var events = new GreetingEvents(api);
        FormigaPage mainPage = MainPage.Create(api, events);
        FormigaMenuBar mainMenu = mainPage.Views.OfType<FormigaMenuBar>().Single();
        Assert.True(mainPage.HideStandartMenu);
        Assert.True(mainMenu.HasWindowControls);

        // Janela interna (Outside = false) já tem sua barra MDI própria -> não duplica botões no MenuBar
        FormigaPage embeddedControl = ControlPage.Create(api, mainPage, outside: false);
        FormigaMenuBar embeddedMenu = embeddedControl.Views.OfType<FormigaMenuBar>().Single();
        Assert.True(embeddedControl.IsEmbeddedChild);
        Assert.False(embeddedMenu.HasWindowControls);

        // Janela externa independente (Outside = true) herda HideStandartMenu = true
        FormigaPage externalControl = ControlPage.Create(api, mainPage, outside: true);
        FormigaMenuBar externalMenu = externalControl.Views.OfType<FormigaMenuBar>().Single();
        Assert.True(externalControl.IsNativeWindow);
        Assert.True(externalControl.HideStandartMenu);
        Assert.True(externalMenu.HasWindowControls);

        // Janela auxiliar DevMode mantém barra padrão do SO
        FormigaPage? devInspector = api.Application.DevModeManager.EnsureInspectorOpen();
        Assert.NotNull(devInspector);
        Assert.False(devInspector!.HideStandartMenu);

        // Override explícito por página via PageOptions.HideStandartMenu
        FormigaPage overridePage = api.CreatePage(new PageOptions
        {
            Title = "Com Barra Padrão",
            Outside = true,
            Parent = mainPage,
            HideStandartMenu = false
        });
        Assert.False(overridePage.HideStandartMenu);
    }

    [Fact]
    public void MenuBarWindowButtons_PositionedAtEnd_AndExecuteMinimizeMaximizeClose()
    {
        using var api = new FormigaAPI(new FormigaAppConfig { HideStandartMenu = true });
        FormigaPage mainPage = MainPage.Create(api, new GreetingEvents(api));
        FormigaMenuBar menuBar = mainPage.Views.OfType<FormigaMenuBar>().Single();

        var (minRect, maxRect, closeRect) = menuBar.GetWindowButtonRects();
        RectF lastMenuRect = menuBar.GetTopItemRect(menuBar.Items.Count - 1);

        // Botões ficam no final (canto direito) da barra de menu, após Arquivo, Controles e Tema
        Assert.True(minRect.X > lastMenuRect.Right);
        Assert.True(minRect.Right <= maxRect.X + 0.01f);
        Assert.True(maxRect.Right <= closeRect.X + 0.01f);
        Assert.Equal(menuBar.Bounds.Right, closeRect.Right, 1);

        // 1. Clique em Minimizar
        api.Application.InputManager.HandlePointerMove(mainPage, minRect.CenterX, minRect.CenterY);
        Assert.Equal(MenuBarWindowButton.Minimize, menuBar.HoveredWindowButton);
        api.Application.InputManager.HandlePointerDown(mainPage, minRect.CenterX, minRect.CenterY);
        Assert.Equal(MenuBarWindowButton.Minimize, menuBar.PressedWindowButton);
        api.Application.InputManager.HandlePointerUp(mainPage, minRect.CenterX, minRect.CenterY);
        Assert.Equal(WindowDisplayMode.Minimized, mainPage.DisplayMode);
        Assert.Equal(MenuBarWindowButton.None, menuBar.PressedWindowButton);

        // Simula restauração vinda do SO
        mainPage.SyncNativeDisplayMode(WindowDisplayMode.Normal);
        Assert.Equal(WindowDisplayMode.Normal, mainPage.DisplayMode);

        // 2. Clique em Maximizar e depois Restaurar
        api.Application.InputManager.HandlePointerDown(mainPage, maxRect.CenterX, maxRect.CenterY);
        api.Application.InputManager.HandlePointerUp(mainPage, maxRect.CenterX, maxRect.CenterY);
        Assert.Equal(WindowDisplayMode.Maximized, mainPage.DisplayMode);

        api.Application.InputManager.HandlePointerDown(mainPage, maxRect.CenterX, maxRect.CenterY);
        api.Application.InputManager.HandlePointerUp(mainPage, maxRect.CenterX, maxRect.CenterY);
        Assert.Equal(WindowDisplayMode.Normal, mainPage.DisplayMode);

        // Duplo clique na área arrastável do MenuBar também alterna maximizar/restaurar
        float dragX = (lastMenuRect.Right + minRect.X) * 0.5f;
        float dragY = menuBar.Bounds.CenterY;
        Assert.True(menuBar.IsDragRegion(dragX, dragY));
        api.Application.InputManager.HandlePointerDown(mainPage, dragX, dragY, clickCount: 2);
        api.Application.InputManager.HandlePointerUp(mainPage, dragX, dragY);
        Assert.Equal(WindowDisplayMode.Maximized, mainPage.DisplayMode);

        // 3. Pressionar Fechar e soltar fora cancela o fechamento
        api.Application.InputManager.HandlePointerDown(mainPage, closeRect.CenterX, closeRect.CenterY);
        api.Application.InputManager.HandlePointerUp(mainPage, dragX, dragY);
        Assert.False(mainPage.IsClosed);

        // 4. Clique completo em Fechar encerra a janela
        api.Application.InputManager.HandlePointerDown(mainPage, closeRect.CenterX, closeRect.CenterY);
        api.Application.InputManager.HandlePointerUp(mainPage, closeRect.CenterX, closeRect.CenterY);
        Assert.True(mainPage.IsClosed);
    }

    [Fact]
    public void EvaluateWindowHitTest_DistinguishesDragRegion_MenuItems_WindowButtons_AndResizeBorders()
    {
        using var api = new FormigaAPI(new FormigaAppConfig { HideStandartMenu = true });
        var events = new GreetingEvents(api);
        FormigaPage mainPage = MainPage.Create(api, events);
        FormigaMenuBar menuBar = mainPage.Views.OfType<FormigaMenuBar>().Single();

        RectF arquivoRect = menuBar.GetTopItemRect(0);
        RectF temaRect = menuBar.GetTopItemRect(2);
        var (minRect, maxRect, closeRect) = menuBar.GetWindowButtonRects();
        int dragX = (int)((temaRect.Right + minRect.X) * 0.5f);
        int dragY = (int)menuBar.Bounds.CenterY;

        // Itens de menu recebem clique normal (não arrastam)
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, (int)arquivoRect.CenterX, (int)arquivoRect.CenterY, isMaximized: false));
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, (int)temaRect.CenterX, (int)temaRect.CenterY, isMaximized: false));

        // Botões Minimizar, Maximizar e Fechar (inclusive extremo superior direito) recebem clique normal
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, (int)minRect.CenterX, (int)minRect.CenterY, isMaximized: false));
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, (int)maxRect.CenterX, (int)maxRect.CenterY, isMaximized: false));
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, (int)closeRect.CenterX, (int)closeRect.CenterY, isMaximized: false));
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, mainPage.Width - 1, 0, isMaximized: false));

        // Área livre do MenuBar é arrastável (Draggable)
        Assert.Equal(SDL.HitTestResult.Draggable,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, dragX, dragY, isMaximized: false));

        // Área do conteúdo abaixo do MenuBar é Normal
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, mainPage.Width / 2, mainPage.Height / 2, isMaximized: false));

        // Bordas e cantos quando Resizable && !isMaximized permitem redimensionar
        Assert.Equal(SDL.HitTestResult.ResizeTop,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, dragX, 1, isMaximized: false));
        Assert.Equal(SDL.HitTestResult.ResizeBottom,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, mainPage.Width / 2, mainPage.Height - 2, isMaximized: false));
        Assert.Equal(SDL.HitTestResult.ResizeLeft,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, 2, mainPage.Height / 2, isMaximized: false));
        Assert.Equal(SDL.HitTestResult.ResizeRight,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, mainPage.Width - 2, mainPage.Height / 2, isMaximized: false));
        Assert.Equal(SDL.HitTestResult.ResizeBottomRight,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, mainPage.Width - 2, mainPage.Height - 2, isMaximized: false));
        Assert.Equal(SDL.HitTestResult.ResizeBottomLeft,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, 2, mainPage.Height - 2, isMaximized: false));

        // Quando maximizada, bordas não retornam Resize e topo da barra vira Draggable
        Assert.Equal(SDL.HitTestResult.Draggable,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, dragX, 0, isMaximized: true));
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, mainPage.Width - 2, mainPage.Height - 2, isMaximized: true));

        // Quando um submenu está expandido, clicar na barra retorna Normal para fechar o submenu
        menuBar.OpenMenu(0);
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, dragX, dragY, isMaximized: false));
        menuBar.CloseMenu();

        // Quando HideStandartMenu = false, tudo retorna Normal
        mainPage.HideStandartMenu = false;
        Assert.Equal(SDL.HitTestResult.Normal,
            NativeWindowHost.EvaluateWindowHitTest(mainPage, dragX, dragY, isMaximized: false));
    }

    [Theory]
    [InlineData(ThemePreset.MacOsMojaveLight)]
    [InlineData(ThemePreset.MacOsMojaveDark)]
    [InlineData(ThemePreset.WindowsVistaAero)]
    public void SkiaRenderer_RendersMenuBarWindowControlsAndRedCloseHover_ForAllThemes(ThemePreset preset)
    {
        using var api = new FormigaAPI(new FormigaAppConfig
        {
            HideStandartMenu = true,
            InitialTheme = preset
        });

        FormigaPage mainPage = MainPage.Create(api, new GreetingEvents(api));
        FormigaMenuBar menuBar = mainPage.Views.OfType<FormigaMenuBar>().Single();
        var (_, _, closeRect) = menuBar.GetWindowButtonRects();

        // Passa o mouse sobre o botão Fechar -> deve destacar em vermelho
        api.Application.InputManager.HandlePointerMove(mainPage, closeRect.CenterX, closeRect.CenterY);
        Assert.Equal(MenuBarWindowButton.Close, menuBar.HoveredWindowButton);

        var info = new SKImageInfo(mainPage.Width, mainPage.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        api.Application.Renderer.RenderRootPage(mainPage, new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            DpiScale = 1f,
            LogicalWidth = mainPage.Width,
            LogicalHeight = mainPage.Height
        });

        using SKPixmap pixmap = surface.PeekPixels();
        // Verifica um pixel dentro do botão Fechar (afastado do traço branco do X) -> fundo vermelho (#E81123)
        SKColor bgPixel = pixmap.GetPixelColor((int)(closeRect.X + 4f), (int)(closeRect.Y + 4f));
        Assert.True(bgPixel.Red > 200 && bgPixel.Green < 50 && bgPixel.Blue < 60,
            $"Esperado vermelho no hover do botão Fechar para tema {preset}, obtido R={bgPixel.Red}, G={bgPixel.Green}, B={bgPixel.Blue}");

        // Também valida renderização no estado maximizado (ícone de restaurar com dois quadrados)
        mainPage.SyncNativeDisplayMode(WindowDisplayMode.Maximized);
        api.Application.InputManager.HandleWindowMouseLeave();
        Assert.Equal(MenuBarWindowButton.None, menuBar.HoveredWindowButton);

        api.Application.Renderer.RenderRootPage(mainPage, new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            DpiScale = 1f,
            LogicalWidth = mainPage.Width,
            LogicalHeight = mainPage.Height
        });
    }
}
