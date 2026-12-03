using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.DevTools;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Event;
using FormigaPresentationView.app.Page;
using SkiaSharp;
using Xunit;

namespace FormigaPresentationView.Tests;

public sealed class FrameworkCoreTests
{
    [Fact]
    public void LayoutEngine_CalculatesCartesianCenterAndResponsiveBounds()
    {
        var engine = new LayoutEngine();
        var container = new RectF(0, 0, 800, 600);

        var absolute = engine.CalculateBounds(container, new LayoutConfig
        {
            X = 25,
            Y = 40,
            Width = 150,
            Height = 50
        });
        Assert.Equal(new RectF(25, 40, 150, 50), absolute);

        var centered = engine.CalculateBounds(container, new LayoutConfig
        {
            Width = 200,
            Height = 100,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        Assert.Equal(new RectF(300, 250, 200, 100), centered);

        var responsive = engine.CalculateBounds(container, new LayoutConfig
        {
            WidthPercent = 0.5f,
            HeightPercent = 0.25f,
            Margin = new Thickness(20)
        });
        Assert.Equal(380f, responsive.Width, 2);
        Assert.Equal(140f, responsive.Height, 2);
    }

    [Fact]
    public void WindowManager_EmbeddedChildClampedInsideParent_AndCascadeDeletes()
    {
        using var api = new FormigaAPI();
        FormigaPage main = api.CreatePage("Main", 800, 600);
        FormigaPage childInside = api.CreatePage("Inside", 300, 200, outside: false, parent: main);
        FormigaPage grandChild = api.CreatePage("GrandChild", 180, 120, outside: false, parent: childInside);
        FormigaPage childOutside = api.CreatePage("Outside", 300, 200, outside: true, parent: main);

        Assert.True(main.IsMainWindow);
        Assert.True(childInside.IsEmbeddedChild);
        Assert.False(childOutside.IsEmbeddedChild);
        Assert.True(childOutside.IsNativeWindow);

        // Tenta arrastar janela interna para fora dos limites da janela principal
        api.Application.WindowManager.MoveEmbeddedPage(childInside, 2000f, 2000f);
        Assert.True(childInside.X <= main.Width - childInside.Width);
        Assert.True(childInside.Y <= main.Height - childInside.Height);

        api.Application.WindowManager.MoveEmbeddedPage(childInside, -500f, -500f);
        Assert.True(childInside.X >= 0f);
        Assert.True(childInside.Y >= 0f);

        // Fechar childInside fecha também grandChild em cascata
        api.DeletePage(childInside);
        Assert.True(childInside.IsClosed);
        Assert.True(grandChild.IsClosed);
        Assert.False(main.IsClosed);
        Assert.False(childOutside.IsClosed);

        // Fechar janela principal fecha todas as secundárias (inclusive Outside = true)
        bool mainClosedTriggered = false;
        api.Application.WindowManager.MainPageClosed += () => mainClosedTriggered = true;
        api.DeletePage(main);

        Assert.True(main.IsClosed);
        Assert.True(childOutside.IsClosed);
        Assert.True(mainClosedTriggered);
        Assert.Empty(api.Application.WindowManager.OpenPages);
    }

    [Fact]
    public void EventsAndLifecycleCleanup_RevokesEventsWhenViewDeleted()
    {
        using var api = new FormigaAPI();
        FormigaPage main = api.CreatePage("EventsTest", 640, 480);
        int clickCount = 0;

        FormigaButton btn = api.CreateButton(main, new ButtonOptions
        {
            Text = "Test",
            X = 50,
            Y = 50,
            Width = 140,
            Height = 40,
            OnClick = () => clickCount++
        });

        // Simula clique real via InputManager
        api.Application.InputManager.HandlePointerMove(main, btn.Bounds.CenterX, btn.Bounds.CenterY);
        Assert.True(btn.IsHovered);

        api.Application.InputManager.HandlePointerDown(main, btn.Bounds.CenterX, btn.Bounds.CenterY);
        Assert.True(btn.IsFocused);

        api.Application.InputManager.HandlePointerUp(main, btn.Bounds.CenterX, btn.Bounds.CenterY);
        Assert.Equal(1, clickCount);

        // Remove componente e garante limpeza de eventos
        Assert.True(api.DeleteView(btn));
        Assert.True(btn.IsDisposed);

        CleanupReport report = api.Application.CleanupService.Sweep();
        Assert.True(report.PurgedEventSubscriptions >= 1);
        Assert.Equal(0, api.Application.EventManager.ActiveSubscriptionCount);
    }

    [Fact]
    public void SampleAppFlow_SayHiOpensHelloUser_AndOkClosesDialog()
    {
        using var api = new FormigaAPI();
        var events = new GreetingEvents(api);
        FormigaPage mainPage = MainPage.Create(api, events);

        // Verifica que "Hello World" e "Say HI" foram criados na janela principal
        FormigaText? helloWorldText = mainPage.Views.OfType<FormigaText>().FirstOrDefault(t => t.Text == "Hello World");
        FormigaButton? sayHiButton = mainPage.Views.OfType<FormigaButton>().FirstOrDefault(b => b.Text == "Say HI");
        Assert.NotNull(helloWorldText);
        Assert.NotNull(sayHiButton);

        // Simula clique no botão "Say HI"
        api.Application.InputManager.HandlePointerDown(mainPage, sayHiButton!.Bounds.CenterX, sayHiButton.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(mainPage, sayHiButton.Bounds.CenterX, sayHiButton.Bounds.CenterY);

        // Deve abrir a tela secundária com "Hello User" e botão "OK"
        Assert.Single(mainPage.ChildPages);
        FormigaPage dialog = mainPage.ChildPages[0];
        Assert.False(dialog.IsClosed);
        Assert.True(dialog.IsEmbeddedChild);

        FormigaText? helloUserText = dialog.Views.OfType<FormigaText>().FirstOrDefault(t => t.Text == "Hello User");
        FormigaButton? okButton = dialog.Views.OfType<FormigaButton>().FirstOrDefault(b => b.Text == "OK");
        Assert.NotNull(helloUserText);
        Assert.NotNull(okButton);

        // Simula clique no botão "OK" dentro da janela secundária
        api.Application.InputManager.HandlePointerDown(mainPage, okButton!.Bounds.CenterX, okButton.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(mainPage, okButton.Bounds.CenterX, okButton.Bounds.CenterY);

        // A tela "Hello User" deve ser fechada, mantendo a janela principal aberta
        Assert.True(dialog.IsClosed);
        Assert.Empty(mainPage.ChildPages);
        Assert.False(mainPage.IsClosed);
    }

    [Theory]
    [InlineData(ThemePreset.MacOsMojaveLight)]
    [InlineData(ThemePreset.MacOsMojaveDark)]
    [InlineData(ThemePreset.WindowsVistaAero)]
    public void SkiaRenderer_RendersMainAndEmbeddedDialogForAllThemes(ThemePreset preset)
    {
        using var api = new FormigaAPI();
        api.ThemeApp(preset);

        var events = new GreetingEvents(api);
        FormigaPage mainPage = MainPage.Create(api, events);
        events.HandleSayHiClick(mainPage);
        api.Application.AnimationEngine.Update(1.0f, api.Application.WindowManager.OpenPages, 0.2f);

        var info = new SKImageInfo(mainPage.Width, mainPage.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        Assert.NotNull(surface);

        var ctx = new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            DpiScale = 1f,
            LogicalWidth = mainPage.Width,
            LogicalHeight = mainPage.Height
        };

        api.Application.Renderer.RenderRootPage(mainPage, ctx);

        using SKPixmap pixmap = surface.PeekPixels();
        SKColor centerPixel = pixmap.GetPixelColor(mainPage.Width / 2, mainPage.Height / 2);
        Assert.True(centerPixel.Alpha > 0);
    }

    [Fact]
    public void ConsoleVisibility_HidesConsoleByDefault_AndRespectsShowAndHideCalls()
    {
        var fakePlatform = new FakePlatformAdapter();
        using var app = new FormigaApplication(fakePlatform);
        using var api = new FormigaAPI(app);

        // Por padrão a API deve estar configurada para ocultar o console ao iniciar
        Assert.True(api.HideConsoleOnStart);

        api.ShowConsole();
        Assert.False(api.HideConsoleOnStart);
        Assert.Equal(1, fakePlatform.ShowCalls);
        Assert.True(fakePlatform.IsConsoleVisible);

        api.HideConsole();
        Assert.True(api.HideConsoleOnStart);
        Assert.Equal(1, fakePlatform.HideCalls);
        Assert.False(fakePlatform.IsConsoleVisible);
    }

    [Fact]
    public void DevMode_WhenDisabled_DoesNotDragOrOpenInspectorWindow()
    {
        var clipboard = new InMemoryClipboard();
        using var app = new FormigaApplication(new FakePlatformAdapter(), new FormigaAppConfig { DevMode = false }, clipboard);
        using var api = new FormigaAPI(app);

        Assert.False(api.DevMode);

        FormigaPage main = api.CreatePage("App", 800, 500);
        FormigaButton btn = api.CreateButton(main, new ButtonOptions
        {
            Text = "Static",
            X = 100,
            Y = 100,
            Width = 140,
            Height = 40
        });

        // Tenta arrastar com DevMode = false
        app.InputManager.HandlePointerDown(main, btn.Bounds.CenterX, btn.Bounds.CenterY);
        app.InputManager.HandlePointerMove(main, btn.Bounds.CenterX + 80, btn.Bounds.CenterY + 60);
        app.InputManager.HandlePointerUp(main, btn.Bounds.CenterX + 80, btn.Bounds.CenterY + 60);

        Assert.Equal(100f, btn.Layout.X);
        Assert.Equal(100f, btn.Layout.Y);
        Assert.Null(app.DevModeManager.InspectorPage);
    }

    [Fact]
    public void DevMode_WhenEnabled_DragOpensExternalDevModeWindow_UpdatesLive_SupportsCopyPasteAndHide()
    {
        var clipboard = new InMemoryClipboard();
        using var app = new FormigaApplication(new FakePlatformAdapter(), new FormigaAppConfig { DevMode = true }, clipboard);
        using var api = new FormigaAPI(app);

        Assert.True(api.DevMode);

        int clickCount = 0;
        FormigaPage main = api.CreatePage("MainApp", 800, 500);
        FormigaButton btnA = api.CreateButton(main, new ButtonOptions
        {
            Text = "Say HI",
            X = 50,
            Y = 60,
            Width = 140,
            Height = 40,
            OnClick = () => clickCount++
        });
        FormigaText txtB = api.CreateText(main, new TextOptions
        {
            Text = "Hello World",
            X = 10,
            Y = 10,
            Width = 220,
            Height = 36
        });

        // Arrasta btnA em (+75, +45)
        float startX = btnA.Bounds.CenterX;
        float startY = btnA.Bounds.CenterY;
        app.InputManager.HandlePointerDown(main, startX, startY);
        app.InputManager.HandlePointerMove(main, startX + 75f, startY + 45f);
        app.InputManager.HandlePointerUp(main, startX + 75f, startY + 45f);

        // Posição atualizada em tempo real e OnClick não disparado acidentalmente durante arraste
        Assert.Equal(125f, btnA.Layout.X);
        Assert.Equal(105f, btnA.Layout.Y);
        Assert.Equal(0, clickCount);

        // Janela externa "DevMode" deve ter aberto automaticamente fora da janela principal
        FormigaPage? inspector = app.DevModeManager.InspectorPage;
        Assert.NotNull(inspector);
        Assert.Equal("DevMode", inspector!.Title);
        Assert.True(inspector.Outside);
        Assert.True(inspector.IsNativeWindow);
        Assert.True(inspector.IsDevToolWindow);

        // Deve listar as coordenadas atualizadas de btnA na janela DevMode
        Assert.Contains(inspector.Views.OfType<FormigaText>(), t => t.Text.Contains("Layout X: 125") && t.Text.Contains("Y: 105"));

        // Copiar posição de btnA e colar em txtB
        string copied = app.DevModeManager.CopyViewPosition(btnA);
        Assert.Contains("X = 125f, Y = 105f", copied);
        Assert.Equal(copied, clipboard.GetText());

        Assert.True(app.DevModeManager.PastePositionToView(txtB));
        Assert.Equal(125f, txtB.Layout.X);
        Assert.Equal(105f, txtB.Layout.Y);

        // Ocultar e reexibir componente pelo DevMode
        app.DevModeManager.ToggleViewVisibility(btnA);
        Assert.False(btnA.IsVisible);
        Assert.Contains(inspector.Views.OfType<FormigaText>(), t => t.Text.Contains("[OCULTO]"));

        app.DevModeManager.ShowAllViews();
        Assert.True(btnA.IsVisible);

        // Copiar todas as posições
        string all = app.DevModeManager.CopyAllPositions();
        Assert.Contains("Say HI", all);
        Assert.Contains("Hello World", all);

        // Desativar DevMode fecha automaticamente a janela DevMode
        api.DevMode = false;
        Assert.Null(app.DevModeManager.InspectorPage);
        Assert.True(inspector.IsClosed);
    }

    [Fact]
    public void DevMode_SkiaRenderer_DrawsBlueHoverHighlightOnlyWhenDevModeEnabled()
    {
        using var api = new FormigaAPI(new FormigaAppConfig { DevMode = true });
        FormigaPage main = api.CreatePage("BlueHover", 400, 300);
        FormigaPanel panel = api.CreatePanel(main, x: 50, y: 50, width: 120, height: 80,
            backgroundColor: FormigaColor.White, borderColor: FormigaColor.White);

        // Passa o mouse sobre o painel branco -> deve ficar azulado em DevMode
        api.Application.InputManager.HandlePointerMove(main, panel.Bounds.CenterX, panel.Bounds.CenterY);
        Assert.True(panel.IsHovered);

        var info = new SKImageInfo(main.Width, main.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        api.Application.Renderer.RenderRootPage(main, new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            DpiScale = 1f,
            LogicalWidth = main.Width,
            LogicalHeight = main.Height,
            DevModeEnabled = true
        });

        using SKPixmap pixmap = surface.PeekPixels();
        SKColor centerPixel = pixmap.GetPixelColor((int)panel.Bounds.CenterX, (int)panel.Bounds.CenterY);
        // Sobre fundo branco com overlay azul (10, 132, 255), o canal Azul deve ser significativamente maior que o Vermelho
        Assert.True(centerPixel.Blue > centerPixel.Red + 40);
    }

    private sealed class InMemoryClipboard : IClipboardService
    {
        private string _buffer = string.Empty;
        public bool SetText(string text) { _buffer = text; return true; }
        public string GetText() => _buffer;
    }

    private sealed class FakePlatformAdapter : IPlatformAdapter
    {
        public string PlatformName => "TestOS";
        public string DefaultFontFamily => "Segoe UI";
        public bool IsConsoleVisible { get; private set; } = true;
        public int HideCalls { get; private set; }
        public int ShowCalls { get; private set; }

        public void HideConsole()
        {
            HideCalls++;
            IsConsoleVisible = false;
        }

        public void ShowConsole()
        {
            ShowCalls++;
            IsConsoleVisible = true;
        }
    }
}
