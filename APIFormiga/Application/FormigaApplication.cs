using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.DevTools;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using SDL3;

namespace FormigaPresentationView.APIFormiga.Application;

/// <summary>
/// Núcleo de execução da aplicação Formiga.
/// Orquestra inicialização SDL3, ciclo de vida de janelas nativas e internas,
/// despacho de eventos, animações, renderização SkiaSharp e limpeza em segundo plano.
/// </summary>
public sealed class FormigaApplication : IDisposable
{
    private readonly Dictionary<Guid, NativeWindowHost> _nativeHosts = new();
    private readonly Dictionary<uint, NativeWindowHost> _hostsBySdlId = new();
    private readonly ConcurrentQueue<Action> _mainThreadQueue = new();
    private readonly Dictionary<uint, (List<string> Files, float X, float Y)> _pendingFileDrops = new();
    private bool _sdlInitialized;
    private bool _isRunning;
    private bool _isDisposed;
    private bool _autoHidConsole;
    private bool _hideStandartMenu;

    public IPlatformAdapter Platform { get; }
    public IFileDialogService FileDialogService { get; }
    public LayoutEngine LayoutEngine { get; }
    public EventManager EventManager { get; }
    public ThemeManager.ThemeManager ThemeManager { get; }
    public WindowManager.WindowManager WindowManager { get; }
    public AnimationEngine AnimationEngine { get; }
    public SkiaRenderer Renderer { get; }
    public InputManager.InputManager InputManager { get; }
    public DevModeManager DevModeManager { get; }
    public LifecycleCleanupService CleanupService { get; }

    /// <summary>Tela de inicialização (SplashScreen) atualmente ativa, se houver.</summary>
    public FormigaSplashScreen? ActiveSplashScreen { get; private set; }

    /// <summary>
    /// Ativa ou desativa o Modo Desenvolvimento (destaque azul ao passar o mouse,
    /// arraste de componentes e janela externa "DevMode"). Padrão: <c>false</c>.
    /// </summary>
    public bool DevMode
    {
        get => DevModeManager.IsEnabled;
        set => DevModeManager.IsEnabled = value;
    }

    /// <summary>
    /// Define se o console será ocultado automaticamente ao iniciar a aplicação.
    /// Por padrão é <c>true</c>, exibindo apenas a interface gráfica criada.
    /// </summary>
    public bool HideConsoleOnStart { get; set; } = true;

    /// <summary>
    /// Oculta a barra de título padrão do sistema operacional nas janelas nativas (Windows, Linux e macOS),
    /// exibindo Minimizar, Maximizar/Restaurar e Fechar no final da barra de menu superior (<see cref="FormigaMenuBar"/>)
    /// com suporte a arrastar a janela clicando e arrastando na barra de menu.
    /// Padrão: <c>false</c>.
    /// </summary>
    public bool HideStandartMenu
    {
        get => _hideStandartMenu;
        set
        {
            if (_hideStandartMenu == value)
                return;

            _hideStandartMenu = value;
            WindowManager.DefaultHideStandartMenu = value;

            foreach (FormigaPage page in WindowManager.OpenPages.ToArray())
            {
                if (page.IsNativeWindow && !page.IsDevToolWindow && !page.IsClosed)
                    page.HideStandartMenu = value;
            }
        }
    }

    public bool IsRunning => _isRunning;

    public FormigaApplication(
        IPlatformAdapter? platform = null,
        FormigaAppConfig? config = null,
        IClipboardService? clipboard = null,
        IFileDialogService? fileDialogService = null)
    {
        Platform = platform ?? PlatformFactory.CreateCurrent();
        FileDialogService = fileDialogService ?? new SdlFileDialogService(EnqueueMainThreadAction);
        LayoutEngine = new LayoutEngine();
        EventManager = new EventManager();
        ThemeManager = new ThemeManager.ThemeManager(
            FormigaTheme.FromPreset(config?.InitialTheme ?? ThemePreset.Light, Platform.DefaultFontFamily));
        WindowManager = new WindowManager.WindowManager(LayoutEngine, EventManager, ThemeManager);
        AnimationEngine = new AnimationEngine();
        Renderer = new SkiaRenderer();
        DevModeManager = new DevModeManager(WindowManager, EventManager, clipboard)
        {
            ResolveSuggestedWindowPosition = ResolveDevModeWindowPosition
        };
        InputManager = new InputManager.InputManager(WindowManager, EventManager, ThemeManager, DevModeManager, clipboard);
        CleanupService = new LifecycleCleanupService(EventManager, WindowManager, AnimationEngine, InputManager);

        if (config is not null)
        {
            HideConsoleOnStart = config.HideConsoleOnStart;
            DevModeManager.IsEnabled = config.DevMode;
            HideStandartMenu = config.HideStandartMenu;
        }

        ThemeManager.ThemeChanged += OnThemeChanged;
        WindowManager.PageCreated += OnPageCreated;
        WindowManager.PageClosed += OnPageClosed;
        WindowManager.MainPageClosed += OnMainPageClosed;
    }

    /// <summary>Inicia a aplicação, abre todas as janelas criadas e entra no loop principal.</summary>
    public void StartApp()
    {
        if (_isDisposed)
            throw new ObjectDisposedException(nameof(FormigaApplication));

        if (_isRunning)
            return;

        if (WindowManager.MainPage is null && ActiveSplashScreen is null)
            throw new InvalidOperationException("Crie ao menos uma janela principal com CreatePage ou um SplashScreen com ShowSplashScreen antes de chamar StartApp().");

        // Por padrão, oculta o console visualmente para exibir apenas a aplicação criada
        if (HideConsoleOnStart)
        {
            Platform.HideConsole();
            _autoHidConsole = true;
        }

        if (!SDL.Init(SDL.InitFlags.Video))
            throw new InvalidOperationException($"Não foi possível inicializar o subsistema de vídeo SDL3: {SDL.GetError()}");

        _sdlInitialized = true;
        _isRunning = true;

        try
        {
            if (ActiveSplashScreen is { IsClosed: false } splash)
            {
                // Exibe inicialmente apenas a janela do SplashScreen; a janela principal abre ao concluir
                AttachNativeHost(splash.Page);
            }
            else
            {
                // Cria hosts nativos SDL3 para todas as páginas nativas já registradas antes do StartApp()
                foreach (FormigaPage page in WindowManager.OpenPages.ToArray())
                {
                    if (page.IsNativeWindow)
                        AttachNativeHost(page);
                }
            }

            WindowManager.InvalidateAllPages();
            CleanupService.Start();

            RunMainLoop();
        }
        finally
        {
            ShutdownInternal();
        }
    }

    /// <summary>Solicita o encerramento limpo da aplicação e de todas as janelas abertas.</summary>
    public void StopApp()
    {
        _isRunning = false;
        WindowManager.CloseAllPages();
    }

    /// <summary>Força recálculo de layout e redesenho imediato em todas as janelas abertas.</summary>
    public void UpdateView()
    {
        WindowManager.InvalidateAllPages();
        if (_isRunning && _sdlInitialized)
        {
            foreach (NativeWindowHost host in _nativeHosts.Values.ToArray())
            {
                if (!host.Page.IsClosed)
                    host.RenderFrame(Renderer, ThemeManager, DevModeManager, InputManager.State);
            }
        }
    }

    /// <summary>Agenda uma ação para execução segura na thread principal da interface.</summary>
    public void EnqueueMainThreadAction(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (_isRunning)
            _mainThreadQueue.Enqueue(action);
        else
            action();
    }

    /// <summary>Executa todas as ações pendentes da fila da thread principal (ex.: callbacks de diálogos de arquivo).</summary>
    public int ProcessPendingMainThreadActions()
    {
        int count = 0;
        while (_mainThreadQueue.TryDequeue(out Action? action))
        {
            action();
            count++;
        }
        return count;
    }

    /// <summary>Abre o navegador nativo do sistema operacional para seleção de arquivos.</summary>
    public void OpenFileDialog(
        FormigaPage? ownerPage,
        OpenFileDialogOptions? options,
        Action<FileDialogResult> onResult)
    {
        ArgumentNullException.ThrowIfNull(onResult);
        OpenFileDialogOptions opts = options ?? new OpenFileDialogOptions();
        IntPtr handle = ResolveNativeWindowHandle(ownerPage);
        FileDialogService.ShowOpenFileDialog(handle, opts, onResult);
    }

    /// <summary>Abre o navegador nativo do sistema operacional para escolher o local de salvamento de um arquivo.</summary>
    public void SaveFileDialog(
        FormigaPage? ownerPage,
        SaveFileDialogOptions? options,
        Action<FileDialogResult> onResult)
    {
        ArgumentNullException.ThrowIfNull(onResult);
        SaveFileDialogOptions opts = options ?? new SaveFileDialogOptions();
        IntPtr handle = ResolveNativeWindowHandle(ownerPage);
        FileDialogService.ShowSaveFileDialog(handle, opts, onResult);
    }

    /// <summary>
    /// Abre o navegador nativo de "Salvar arquivo" (padrão .txt) e grava o conteúdo textual informado no local escolhido.
    /// </summary>
    public void ExportTextFile(
        FormigaPage? ownerPage,
        string content,
        SaveFileDialogOptions? options = null,
        Action<FileExportResult>? onCompleted = null,
        Encoding? encoding = null)
    {
        SaveFileDialogOptions opts = options ?? new SaveFileDialogOptions();
        SaveFileDialog(ownerPage, opts, dialogResult =>
        {
            if (dialogResult.Cancelled)
            {
                onCompleted?.Invoke(new FileExportResult { Cancelled = true });
                return;
            }

            if (!dialogResult.Success || string.IsNullOrWhiteSpace(dialogResult.FirstPath))
            {
                onCompleted?.Invoke(new FileExportResult
                {
                    Success = false,
                    ErrorMessage = dialogResult.ErrorMessage ?? "Nenhum arquivo selecionado."
                });
                return;
            }

            FileExportResult exportResult = SdlFileDialogService.WriteTextToFile(
                dialogResult.FirstPath,
                content,
                opts.DefaultExtension,
                encoding);

            onCompleted?.Invoke(exportResult);
        });
    }

    /// <summary>
    /// Abre o navegador nativo de "Salvar arquivo" e grava os bytes informados no local escolhido.
    /// </summary>
    public void ExportBytesFile(
        FormigaPage? ownerPage,
        byte[] data,
        SaveFileDialogOptions? options = null,
        Action<FileExportResult>? onCompleted = null)
    {
        SaveFileDialogOptions opts = options ?? new SaveFileDialogOptions();
        SaveFileDialog(ownerPage, opts, dialogResult =>
        {
            if (dialogResult.Cancelled)
            {
                onCompleted?.Invoke(new FileExportResult { Cancelled = true });
                return;
            }

            if (!dialogResult.Success || string.IsNullOrWhiteSpace(dialogResult.FirstPath))
            {
                onCompleted?.Invoke(new FileExportResult
                {
                    Success = false,
                    ErrorMessage = dialogResult.ErrorMessage ?? "Nenhum arquivo selecionado."
                });
                return;
            }

            FileExportResult exportResult = SdlFileDialogService.WriteBytesToFile(
                dialogResult.FirstPath,
                data,
                opts.DefaultExtension);

            onCompleted?.Invoke(exportResult);
        });
    }

    internal void BindFilePicker(FormigaFilePicker picker)
    {
        picker.RequestOpenDialogHandler = p =>
        {
            OpenFileDialog(p.OwnerPage, p.BuildOpenDialogOptions(), result =>
            {
                if (p.IsDisposed)
                    return;

                if (result.Success && result.Files.Count > 0)
                {
                    p.ApplyReceivedFiles(result.Files, "Navegador de arquivos");
                }
                else if (!result.Cancelled && !string.IsNullOrWhiteSpace(result.ErrorMessage))
                {
                    p.StatusMessage = $"Erro: {result.ErrorMessage}";
                }
            });
        };
    }

    internal void BindWebBrowser(FormigaWebBrowser browser)
    {
        browser.DispatchToMainThread = EnqueueMainThreadAction;
    }

    /// <summary>Cria e registra uma tela de inicialização (SplashScreen) para o aplicativo.</summary>
    public FormigaSplashScreen CreateSplashScreen(SplashScreenOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Se já houver um SplashScreen anterior aberto, encerra-o antes de abrir o novo
        if (ActiveSplashScreen is { IsClosed: false } existing)
            WindowManager.DeletePage(existing.Page);

        FormigaTheme theme = ThemeManager.CurrentTheme;
        FormigaColor bgStart = options.BackgroundColor ?? (theme.IsDark ? FormigaColor.FromHex("#181C26") : FormigaColor.FromHex("#0F172A"));
        FormigaColor bgEnd = options.BackgroundGradientEnd ?? FormigaColor.FromHex("#1E3A5F");
        FormigaColor accent = options.AccentColor ?? FormigaColor.FromHex("#38BDF8");
        FormigaColor fg = options.TextColor ?? FormigaColor.White;

        FormigaPage page = WindowManager.CreatePage(new PageOptions
        {
            Title = options.Title,
            Width = Math.Max(320, options.Width),
            Height = Math.Max(200, options.Height),
            Outside = true,
            Resizable = false,
            HideStandartMenu = true,
            IsSplashScreen = true,
            BackgroundColor = bgStart,
            Style = new ViewStyle
            {
                BackgroundColor = bgStart,
                BackgroundGradientEnd = bgEnd,
                BorderColor = accent.WithAlpha(150),
                BorderWidth = 1.4f
            }
        });

        FormigaImage? logo = null;
        float contentOffsetY = 0f;
        if (!string.IsNullOrWhiteSpace(options.LogoPath) || options.LogoBytes is { Length: > 0 })
        {
            logo = new FormigaImage(new ImageOptions
            {
                SourcePath = options.LogoPath,
                ImageBytes = options.LogoBytes,
                Y = -72f,
                Width = 64f,
                Height = 64f,
                CornerRadius = 14f,
                ScaleMode = ImageScaleMode.Contain,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            page.AddView(logo);
            contentOffsetY = 26f;
        }

        var titleLabel = new FormigaText(new TextOptions
        {
            Text = options.Title,
            Y = -44f + contentOffsetY,
            Width = page.Width - 48f,
            Height = 40f,
            FontSize = 26f,
            Bold = true,
            FontColor = fg,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        page.AddView(titleLabel);

        var subtitleLabel = new FormigaText(new TextOptions
        {
            Text = options.Subtitle,
            Y = -8f + contentOffsetY,
            Width = page.Width - 64f,
            Height = 26f,
            FontSize = 14f,
            FontColor = fg.WithAlpha(210),
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        page.AddView(subtitleLabel);

        if (!string.IsNullOrWhiteSpace(options.VersionText))
        {
            page.AddView(new FormigaText(new TextOptions
            {
                Text = options.VersionText,
                X = -16f,
                Y = 12f,
                Width = 110f,
                Height = 22f,
                FontSize = 11.5f,
                Bold = true,
                FontColor = accent,
                TextAlignment = TextAlignment.Right,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top
            }));
        }

        var statusLabel = new FormigaText(new TextOptions
        {
            Text = options.StatusText,
            Y = -58f,
            Width = page.Width - 64f,
            Height = 22f,
            FontSize = 12f,
            FontColor = fg.WithAlpha(185),
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom
        });
        page.AddView(statusLabel);

        var progressBar = new FormigaProgressBar(new ProgressBarOptions
        {
            Mode = options.AutoAdvance ? ProgressBarMode.Automatic : ProgressBarMode.Determinate,
            AutoDurationSeconds = Math.Max(0.2f, options.DurationSeconds),
            AutoStart = options.AutoAdvance,
            Value = 0f,
            Y = -24f,
            Width = page.Width - 72f,
            Height = 20f,
            CornerRadius = 10f,
            ShowPercentage = true,
            ShowStripes = true,
            TrackColor = new FormigaColor(255, 255, 255, 36),
            FillColor = accent,
            FillGradientEndColor = FormigaColor.FromHex("#2563EB"),
            BorderColor = new FormigaColor(255, 255, 255, 55),
            TextColor = FormigaColor.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom
        })
        {
            IsVisible = options.ShowProgressBar
        };
        page.AddView(progressBar);

        WindowManager.RecalculateLayout(page);

        var splash = new FormigaSplashScreen(
            page,
            progressBar,
            titleLabel,
            subtitleLabel,
            statusLabel,
            logo,
            options,
            CompleteSplashScreen);

        ActiveSplashScreen = splash;

        if (_sdlInitialized && _isRunning)
            AttachNativeHost(page);

        return splash;
    }

    private void CompleteSplashScreen(FormigaSplashScreen splash)
    {
        if (ReferenceEquals(ActiveSplashScreen, splash))
            ActiveSplashScreen = null;

        if (splash.MainPageFactory is not null && (WindowManager.MainPage is null || WindowManager.MainPage.IsClosed))
            splash.MainPageFactory();

        if (!splash.Page.IsClosed)
            WindowManager.DeletePage(splash.Page);

        if (_sdlInitialized && _isRunning)
        {
            foreach (FormigaPage page in WindowManager.OpenPages.ToArray())
            {
                if (page.IsNativeWindow && !page.IsClosed && !_nativeHosts.ContainsKey(page.Id))
                    AttachNativeHost(page);
            }
            WindowManager.InvalidateAllPages();
        }
    }

    internal IntPtr ResolveNativeWindowHandle(FormigaPage? page)
    {
        FormigaPage? root = page?.GetRootNativePage() ?? WindowManager.MainPage;
        if (root is not null && _nativeHosts.TryGetValue(root.Id, out NativeWindowHost? host))
            return host.SdlWindowHandle;
        return IntPtr.Zero;
    }

    /// <summary>Oculta a janela do console (quando suportado pelo sistema operacional).</summary>
    public void HideConsole()
    {
        HideConsoleOnStart = true;
        Platform.HideConsole();
    }

    /// <summary>Exibe novamente a janela do console (e desativa o ocultamento automático ao iniciar).</summary>
    public void ShowConsole()
    {
        HideConsoleOnStart = false;
        _autoHidConsole = false;
        Platform.ShowConsole();
    }

    private void RunMainLoop()
    {
        var stopwatch = Stopwatch.StartNew();
        double lastTime = stopwatch.Elapsed.TotalSeconds;

        while (_isRunning && ((WindowManager.MainPage is not null && !WindowManager.MainPage.IsClosed)
            || (ActiveSplashScreen is not null && !ActiveSplashScreen.IsClosed)))
        {
            ProcessSdlEvents();
            ProcessPendingMainThreadActions();

            if (!_isRunning)
                break;

            double now = stopwatch.Elapsed.TotalSeconds;
            float dt = (float)(now - lastTime);
            lastTime = now;

            bool animated = AnimationEngine.Update(
                dt,
                WindowManager.OpenPages,
                ThemeManager.CurrentTheme.AnimationDurationSeconds);

            bool renderedAny = false;
            foreach (NativeWindowHost host in _nativeHosts.Values.ToArray())
            {
                if (host.Page.IsClosed)
                    continue;

                if (host.Page.NeedsLayout)
                    WindowManager.RecalculateLayout(host.Page);

                if (host.Page.IsDirty || animated)
                {
                    host.RenderFrame(Renderer, ThemeManager, DevModeManager, InputManager.State);
                    renderedAny = true;
                }
            }

            // Controla uso de CPU mantendo fluidez de ~60 FPS quando ativo e baixo consumo em repouso
            SDL.Delay(renderedAny || animated ? 12u : 16u);
        }
    }

    private void ProcessSdlEvents()
    {
        while (SDL.PollEvent(out SDL.Event e))
        {
            SDL.EventType type = (SDL.EventType)e.Type;

            switch (type)
            {
                case SDL.EventType.Quit:
                    StopApp();
                    return;

                case SDL.EventType.WindowCloseRequested:
                    if (_hostsBySdlId.TryGetValue(e.Window.WindowID, out NativeWindowHost? closeHost))
                    {
                        WindowManager.DeletePage(closeHost.Page);
                    }
                    break;

                case SDL.EventType.WindowResized:
                case SDL.EventType.WindowPixelSizeChanged:
                case SDL.EventType.WindowExposed:
                    if (_hostsBySdlId.TryGetValue(e.Window.WindowID, out NativeWindowHost? resizeHost))
                    {
                        resizeHost.HandleNativeResize();
                        WindowManager.RecalculateLayout(resizeHost.Page);
                        if (resizeHost.Page.IsDevToolWindow)
                            DevModeManager.RebuildInspectorViews();
                        else
                            DevModeManager.NotifyLayoutChanged();
                    }
                    break;

                case SDL.EventType.WindowMaximized:
                    if (_hostsBySdlId.TryGetValue(e.Window.WindowID, out NativeWindowHost? maxHost))
                    {
                        maxHost.SyncNativeDisplayMode(WindowDisplayMode.Maximized);
                        maxHost.HandleNativeResize();
                        WindowManager.RecalculateLayout(maxHost.Page);
                    }
                    break;

                case SDL.EventType.WindowMinimized:
                    if (_hostsBySdlId.TryGetValue(e.Window.WindowID, out NativeWindowHost? minHost))
                    {
                        minHost.SyncNativeDisplayMode(WindowDisplayMode.Minimized);
                    }
                    break;

                case SDL.EventType.WindowRestored:
                    if (_hostsBySdlId.TryGetValue(e.Window.WindowID, out NativeWindowHost? restoreHost))
                    {
                        restoreHost.SyncNativeWindowStateFromFlags();
                        restoreHost.HandleNativeResize();
                        WindowManager.RecalculateLayout(restoreHost.Page);
                    }
                    break;

                case SDL.EventType.WindowMouseLeave:
                    InputManager.HandleWindowMouseLeave();
                    break;

                case SDL.EventType.MouseWheel:
                    if (_hostsBySdlId.TryGetValue(e.Wheel.WindowID, out NativeWindowHost? wheelHost))
                    {
                        bool shiftHeld = (SDL.GetModState() & SDL.Keymod.Shift) != 0;
                        float wheelX = shiftHeld && MathF.Abs(e.Wheel.X) < 0.01f ? e.Wheel.Y : e.Wheel.X;
                        float wheelY = shiftHeld && MathF.Abs(e.Wheel.X) < 0.01f ? 0f : e.Wheel.Y;
                        InputManager.HandleMouseWheel(wheelHost.Page, wheelX, wheelY);
                    }
                    break;

                case SDL.EventType.MouseMotion:
                    if (_hostsBySdlId.TryGetValue(e.Motion.WindowID, out NativeWindowHost? motionHost))
                    {
                        if (motionHost.IsManualDragging)
                        {
                            motionHost.UpdateManualDrag();
                            break;
                        }
                        InputManager.HandlePointerMove(motionHost.Page, e.Motion.X, e.Motion.Y);
                    }
                    break;

                case SDL.EventType.MouseButtonDown:
                    if (_hostsBySdlId.TryGetValue(e.Button.WindowID, out NativeWindowHost? downHost))
                    {
                        if (e.Button.Button == 1)
                        {
                            if (downHost.Page.HideStandartMenu
                                && !downHost.IsNativeHitTestActive
                                && downHost.IsPointInMenuBarDragRegion(e.Button.X, e.Button.Y))
                            {
                                if (e.Button.Clicks >= 2)
                                    WindowManager.ToggleMaximizePage(downHost.Page);
                                else
                                    downHost.BeginManualDrag();
                                break;
                            }
                            InputManager.HandlePointerDown(downHost.Page, e.Button.X, e.Button.Y, e.Button.Clicks);
                        }
                        else if (e.Button.Button == 3)
                            InputManager.HandleRightClick(downHost.Page, e.Button.X, e.Button.Y);
                    }
                    break;

                case SDL.EventType.MouseButtonUp:
                    if (e.Button.Button == 1 && _hostsBySdlId.TryGetValue(e.Button.WindowID, out NativeWindowHost? upHost))
                    {
                        if (upHost.IsManualDragging)
                        {
                            upHost.EndManualDrag();
                            break;
                        }
                        InputManager.HandlePointerUp(upHost.Page, e.Button.X, e.Button.Y);
                    }
                    break;

                case SDL.EventType.KeyDown:
                    if (_hostsBySdlId.TryGetValue(e.Key.WindowID, out NativeWindowHost? keyHost))
                    {
                        bool ctrlHeld = (e.Key.Mod & SDL.Keymod.Ctrl) != 0;
                        bool shiftHeld = (e.Key.Mod & SDL.Keymod.Shift) != 0;
                        InputManager.HandleKeyDown(keyHost.Page, (uint)e.Key.Key, ctrlHeld, shiftHeld);
                    }
                    break;

                case SDL.EventType.TextInput:
                    if (_hostsBySdlId.TryGetValue(e.Text.WindowID, out NativeWindowHost? textHost))
                    {
                        string? utf8Text = Marshal.PtrToStringUTF8(e.Text.Text);
                        if (!string.IsNullOrEmpty(utf8Text))
                            InputManager.HandleTextInput(textHost.Page, utf8Text);
                    }
                    break;

                case SDL.EventType.FingerDown:
                    if (_hostsBySdlId.TryGetValue(e.TFinger.WindowID, out NativeWindowHost? fdHost))
                    {
                        InputManager.HandlePointerDown(
                            fdHost.Page,
                            e.TFinger.X * fdHost.Page.Width,
                            e.TFinger.Y * fdHost.Page.Height);
                    }
                    break;

                case SDL.EventType.FingerMotion:
                    if (_hostsBySdlId.TryGetValue(e.TFinger.WindowID, out NativeWindowHost? fmHost))
                    {
                        InputManager.HandlePointerMove(
                            fmHost.Page,
                            e.TFinger.X * fmHost.Page.Width,
                            e.TFinger.Y * fmHost.Page.Height);
                    }
                    break;

                case SDL.EventType.FingerUp:
                    if (_hostsBySdlId.TryGetValue(e.TFinger.WindowID, out NativeWindowHost? fuHost))
                    {
                        InputManager.HandlePointerUp(
                            fuHost.Page,
                            e.TFinger.X * fuHost.Page.Width,
                            e.TFinger.Y * fuHost.Page.Height);
                    }
                    break;

                case SDL.EventType.DropBegin:
                    _pendingFileDrops[e.Drop.WindowID] = (new List<string>(), e.Drop.X, e.Drop.Y);
                    break;

                case SDL.EventType.DropPosition:
                    if (_hostsBySdlId.TryGetValue(e.Drop.WindowID, out NativeWindowHost? dropPosHost))
                    {
                        if (_pendingFileDrops.TryGetValue(e.Drop.WindowID, out var pendingPos))
                            _pendingFileDrops[e.Drop.WindowID] = (pendingPos.Files, e.Drop.X, e.Drop.Y);

                        InputManager.HandleExternalFileDragOver(dropPosHost.Page, e.Drop.X, e.Drop.Y);
                    }
                    break;

                case SDL.EventType.DropFile:
                    if (e.Drop.Data != IntPtr.Zero)
                    {
                        string? droppedPath = Marshal.PtrToStringUTF8(e.Drop.Data);
                        if (!string.IsNullOrWhiteSpace(droppedPath))
                        {
                            if (!_pendingFileDrops.TryGetValue(e.Drop.WindowID, out var batch))
                            {
                                batch = (new List<string>(), e.Drop.X, e.Drop.Y);
                                _pendingFileDrops[e.Drop.WindowID] = batch;
                            }

                            batch.Files.Add(droppedPath);
                            _pendingFileDrops[e.Drop.WindowID] = (batch.Files, e.Drop.X, e.Drop.Y);
                        }
                    }
                    break;

                case SDL.EventType.DropComplete:
                    if (_hostsBySdlId.TryGetValue(e.Drop.WindowID, out NativeWindowHost? dropDoneHost))
                    {
                        if (_pendingFileDrops.Remove(e.Drop.WindowID, out var completedBatch) && completedBatch.Files.Count > 0)
                        {
                            InputManager.HandleExternalFilesDropped(
                                dropDoneHost.Page,
                                completedBatch.Files,
                                completedBatch.X,
                                completedBatch.Y);
                        }
                        else
                        {
                            InputManager.HandleExternalFileDragLeave();
                        }
                    }
                    else
                    {
                        _pendingFileDrops.Remove(e.Drop.WindowID);
                        InputManager.HandleExternalFileDragLeave();
                    }
                    break;
            }
        }
    }

    private void OnThemeChanged()
    {
        WindowManager.InvalidateAllPages();
    }

    private void OnPageCreated(FormigaPage page)
    {
        if (_sdlInitialized && _isRunning && page.IsNativeWindow)
        {
            bool deferForSplash = ActiveSplashScreen is { IsClosed: false } && !page.IsSplashScreen && !page.IsDevToolWindow;
            if (!deferForSplash)
                AttachNativeHost(page);
        }

        if (!page.IsDevToolWindow && !page.IsSplashScreen)
            DevModeManager.NotifySceneStructureChanged();
    }

    private void OnPageClosed(FormigaPage page)
    {
        DetachNativeHost(page.Id);
        InputManager.SanitizeState();

        if (!page.IsDevToolWindow)
            DevModeManager.NotifySceneStructureChanged();
    }

    private (int X, int Y)? ResolveDevModeWindowPosition()
    {
        FormigaPage? main = WindowManager.MainPage;
        if (main is not null && _nativeHosts.TryGetValue(main.Id, out NativeWindowHost? mainHost))
        {
            (int X, int Y)? pos = mainHost.GetWindowPosition();
            if (pos.HasValue)
                return (pos.Value.X + main.Width + 18, pos.Value.Y);
        }

        return null;
    }

    private void OnMainPageClosed()
    {
        _isRunning = false;
    }

    private void AttachNativeHost(FormigaPage page)
    {
        if (_nativeHosts.ContainsKey(page.Id))
            return;

        var host = new NativeWindowHost(page, () => ThemeManager.CurrentTheme.TitleBarHeight);
        _nativeHosts[page.Id] = host;
        _hostsBySdlId[host.SdlWindowId] = host;
    }

    private void DetachNativeHost(Guid pageId)
    {
        if (_nativeHosts.Remove(pageId, out NativeWindowHost? host))
        {
            _hostsBySdlId.Remove(host.SdlWindowId);
            host.Dispose();
        }
    }

    private void ShutdownInternal()
    {
        _isRunning = false;
        CleanupService.Stop();
        WindowManager.CloseAllPages();

        foreach (NativeWindowHost host in _nativeHosts.Values.ToArray())
            host.Dispose();

        _nativeHosts.Clear();
        _hostsBySdlId.Clear();

        if (_sdlInitialized)
        {
            SDL.Quit();
            _sdlInitialized = false;
        }

        if (_autoHidConsole && Platform is WinPlatform winPlatform)
        {
            winPlatform.RestoreSharedConsoleIfNeeded();
            _autoHidConsole = false;
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        ShutdownInternal();
        CleanupService.Dispose();
        Renderer.Dispose();
    }
}
