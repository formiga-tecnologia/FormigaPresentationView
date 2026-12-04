using FormigaPresentationView.APIFormiga.DevTools;
using FormigaPresentationView.APIFormiga.InputManager;
using FormigaPresentationView.APIFormiga.Rendering;
using SDL3;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.WindowManager;

/// <summary>
/// Hospedeiro de janela nativa multiplataforma usando SDL3 (janela, eventos e apresentação)
/// acoplado a uma superfície SkiaSharp de alta definição (HiDPI).
/// </summary>
internal sealed class NativeWindowHost : IDisposable
{
    private IntPtr _sdlWindow;
    private IntPtr _sdlRenderer;
    private IntPtr _sdlTexture;
    private SKSurface? _skSurface;
    private int _pixelWidth;
    private int _pixelHeight;
    private bool _isDisposed;

    public FormigaPage Page { get; }
    public uint SdlWindowId { get; }
    internal IntPtr SdlWindowHandle => _sdlWindow;
    public float DpiScale { get; private set; } = 1f;

    public NativeWindowHost(FormigaPage page)
    {
        Page = page ?? throw new ArgumentNullException(nameof(page));

        SDL.WindowFlags flags = SDL.WindowFlags.HighPixelDensity;
        if (page.Resizable)
            flags |= SDL.WindowFlags.Resizable;

        if (page.DisplayMode == WindowDisplayMode.Maximized)
            flags |= SDL.WindowFlags.Maximized;
        else if (page.DisplayMode == WindowDisplayMode.Minimized)
            flags |= SDL.WindowFlags.Minimized;

        _sdlWindow = SDL.CreateWindow(page.Title, page.Width, page.Height, flags);
        if (_sdlWindow == IntPtr.Zero)
            throw new InvalidOperationException($"Falha ao criar janela SDL3 '{page.Title}': {SDL.GetError()}");

        SdlWindowId = SDL.GetWindowID(_sdlWindow);

        if (page.X > 0 || page.Y > 0)
            SDL.SetWindowPosition(_sdlWindow, (int)page.X, (int)page.Y);

        _sdlRenderer = SDL.CreateRenderer(_sdlWindow, null);
        if (_sdlRenderer == IntPtr.Zero)
        {
            SDL.DestroyWindow(_sdlWindow);
            _sdlWindow = IntPtr.Zero;
            throw new InvalidOperationException($"Falha ao criar renderizador SDL3: {SDL.GetError()}");
        }

        SDL.SetRenderVSync(_sdlRenderer, 1);
        SDL.StartTextInput(_sdlWindow);
        SDL.SetWindowMinimumSize(_sdlWindow, page.MinWidth, page.MinHeight);

        // Sincroniza alterações de propriedades em tempo de execução com a janela nativa
        page.TitleChanged += OnTitleChanged;
        page.SizeChanged += OnSizeChanged;
        page.ResizableChanged += OnResizableChanged;
        page.DisplayModeChanged += OnDisplayModeChanged;

        EnsureBackBuffer();
    }

    private void OnTitleChanged(FormigaPage page)
    {
        if (!_isDisposed && _sdlWindow != IntPtr.Zero)
            SDL.SetWindowTitle(_sdlWindow, page.Title);
    }

    private void OnSizeChanged(FormigaPage page)
    {
        if (!_isDisposed && _sdlWindow != IntPtr.Zero)
        {
            SDL.SetWindowSize(_sdlWindow, page.Width, page.Height);
            EnsureBackBuffer();
        }
    }

    private void OnResizableChanged(FormigaPage page)
    {
        if (!_isDisposed && _sdlWindow != IntPtr.Zero)
        {
            SDL.SetWindowResizable(_sdlWindow, page.Resizable);
        }
    }

    private void OnDisplayModeChanged(FormigaPage page)
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero)
            return;

        switch (page.DisplayMode)
        {
            case WindowDisplayMode.Maximized:
                SDL.MaximizeWindow(_sdlWindow);
                break;
            case WindowDisplayMode.Minimized:
                SDL.MinimizeWindow(_sdlWindow);
                break;
            default:
                SDL.RestoreWindow(_sdlWindow);
                break;
        }
    }

    /// <summary>Chamado quando o sistema operacional redimensiona a janela.</summary>
    public void HandleNativeResize()
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero)
            return;

        if (SDL.GetWindowSize(_sdlWindow, out int logicalW, out int logicalH))
            Page.SyncNativeSize(logicalW, logicalH);

        EnsureBackBuffer();
        Page.MarkDirty();
    }

    /// <summary>Obtém a posição atual da janela nativa na tela (se disponível).</summary>
    public (int X, int Y)? GetWindowPosition()
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero)
            return null;

        if (SDL.GetWindowPosition(_sdlWindow, out int x, out int y))
            return (x, y);

        return null;
    }

    /// <summary>Renderiza o conteúdo SkiaSharp da página e apresenta na janela SDL3.</summary>
    public void RenderFrame(
        SkiaRenderer renderer,
        ThemeManager.ThemeManager themeManager,
        DevModeManager? devModeManager = null,
        InputState? inputState = null)
    {
        if (_isDisposed || _sdlRenderer == IntPtr.Zero)
            return;

        EnsureBackBuffer();
        if (_skSurface is null || _sdlTexture == IntPtr.Zero)
            return;

        bool hasDragGhost = inputState is { IsDraggingItem: true };
        var ctx = new RenderContext
        {
            Canvas = _skSurface.Canvas,
            Theme = themeManager.CurrentTheme,
            ThemeManager = themeManager,
            DpiScale = DpiScale,
            LogicalWidth = Page.Width,
            LogicalHeight = Page.Height,
            DevModeEnabled = devModeManager is { IsEnabled: true },
            DevDraggingView = devModeManager?.ActiveDragView,
            DevSelectedView = devModeManager?.SelectedView,
            DraggingCard = hasDragGhost ? inputState!.DraggingCard : null,
            DraggingItemView = hasDragGhost ? inputState!.ActiveDragSourceView : null,
            DragPointer = hasDragGhost ? inputState!.DragCurrentPointer : default,
            DragGhostWidth = hasDragGhost && inputState!.DraggingCardSourceList is not null
                ? Math.Clamp(inputState.DraggingCardSourceList.GetContentRect().Width, 140f, 340f)
                : 200f,
            DragGhostHeight = hasDragGhost && inputState!.DraggingCardSourceList is not null
                ? inputState.DraggingCardSourceList.CardHeight
                : 48f
        };

        renderer.RenderRootPage(Page, ctx);
        _skSurface.Canvas.Flush();

        using SKPixmap pixmap = _skSurface.PeekPixels();
        if (pixmap is not null)
        {
            SDL.UpdateTexture(_sdlTexture, IntPtr.Zero, pixmap.GetPixels(), pixmap.RowBytes);
        }

        SDL.SetRenderDrawColor(_sdlRenderer, 0, 0, 0, 255);
        SDL.RenderClear(_sdlRenderer);
        SDL.RenderTexture(_sdlRenderer, _sdlTexture, IntPtr.Zero, IntPtr.Zero);
        SDL.RenderPresent(_sdlRenderer);

        Page.IsDirty = false;
    }

    private void EnsureBackBuffer()
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero || _sdlRenderer == IntPtr.Zero)
            return;

        SDL.GetWindowSize(_sdlWindow, out int logicalW, out int logicalH);
        SDL.GetWindowSizeInPixels(_sdlWindow, out int pixelW, out int pixelH);

        logicalW = Math.Max(1, logicalW);
        logicalH = Math.Max(1, logicalH);
        pixelW = Math.Max(1, pixelW);
        pixelH = Math.Max(1, pixelH);

        DpiScale = (float)pixelW / logicalW;

        if (pixelW == _pixelWidth && pixelH == _pixelHeight && _skSurface is not null && _sdlTexture != IntPtr.Zero)
            return;

        _pixelWidth = pixelW;
        _pixelHeight = pixelH;

        _skSurface?.Dispose();
        if (_sdlTexture != IntPtr.Zero)
        {
            SDL.DestroyTexture(_sdlTexture);
            _sdlTexture = IntPtr.Zero;
        }

        // BGRA8888 em memória (little-endian) corresponde diretamente ao SDL_PIXELFORMAT_ARGB8888
        var imageInfo = new SKImageInfo(_pixelWidth, _pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        _skSurface = SKSurface.Create(imageInfo);

        SDL.PixelFormat sdlFormat = BitConverter.IsLittleEndian
            ? SDL.PixelFormat.ARGB8888
            : SDL.PixelFormat.BGRA8888;

        _sdlTexture = SDL.CreateTexture(
            _sdlRenderer,
            sdlFormat,
            SDL.TextureAccess.Streaming,
            _pixelWidth,
            _pixelHeight);
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;

        Page.TitleChanged -= OnTitleChanged;
        Page.SizeChanged -= OnSizeChanged;
        Page.ResizableChanged -= OnResizableChanged;
        Page.DisplayModeChanged -= OnDisplayModeChanged;

        _skSurface?.Dispose();
        _skSurface = null;

        if (_sdlTexture != IntPtr.Zero)
        {
            SDL.DestroyTexture(_sdlTexture);
            _sdlTexture = IntPtr.Zero;
        }

        if (_sdlRenderer != IntPtr.Zero)
        {
            SDL.DestroyRenderer(_sdlRenderer);
            _sdlRenderer = IntPtr.Zero;
        }

        if (_sdlWindow != IntPtr.Zero)
        {
            SDL.DestroyWindow(_sdlWindow);
            _sdlWindow = IntPtr.Zero;
        }
    }
}
