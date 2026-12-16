using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Ações da barra de navegação do <see cref="FormigaWebBrowser"/>.</summary>
public enum WebBrowserAction
{
    None,
    Back,
    Forward,
    Reload,
    Go,
    OpenExternal
}

/// <summary>Tipo de bloco de conteúdo extraído de um documento HTML para renderização embarcada.</summary>
public enum WebBlockKind
{
    Heading1,
    Heading2,
    Heading3,
    Paragraph,
    ListItem,
    CodeBlock,
    Quote,
    Link,
    Divider,
    Image
}

/// <summary>Bloco estruturado extraído do HTML renderizado dentro do <see cref="FormigaWebBrowser"/>.</summary>
public sealed class WebDocumentBlock
{
    public WebBlockKind Kind { get; init; }
    public string Text { get; init; } = string.Empty;
    public string? Href { get; init; }
    public string? ImageUrl { get; init; }
    public FormigaColor? BackgroundColor { get; init; }
    public FormigaColor? TextColor { get; init; }
}

/// <summary>Área clicável de um link renderizado na tela Web do <see cref="FormigaWebBrowser"/>.</summary>
public sealed class WebLinkHitRegion
{
    public required RectF Bounds { get; init; }
    public required string Href { get; init; }
    public required string Text { get; init; }
}

/// <summary>Opções de criação do componente <see cref="FormigaWebBrowser"/> via API <c>CreateWebBrowser</c>.</summary>
public sealed class WebBrowserOptions
{
    /// <summary>URL inicial para carregar (ex.: <c>https://example.com</c> ou <c>file:///...</c>).</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Conteúdo HTML direto opcional para renderização imediata offline/local.</summary>
    public string? HtmlContent { get; set; }

    public bool ShowNavigationBar { get; set; } = true;
    public bool ShowStatusBar { get; set; } = true;
    public float NavigationBarHeight { get; set; } = 38f;
    public float StatusBarHeight { get; set; } = 24f;
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 640f;
    public float Height { get; set; } = 420f;
    public float? CornerRadius { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<string>? OnNavigated { get; set; }
    public Action<string>? OnTitleChanged { get; set; }
    public Action<string, string>? OnLoadFailed { get; set; }
}

/// <summary>
/// Componente WebBrowser embarcado e multiplataforma (Windows, Linux e macOS) que carrega e renderiza
/// páginas Web (HTTP/HTTPS, arquivos locais ou HTML direto) exatamente na posição (<see cref="LayoutConfig.X"/>, <see cref="LayoutConfig.Y"/>)
/// e tamanho (<see cref="LayoutConfig.Width"/>, <see cref="LayoutConfig.Height"/>) escolhidos dentro do programa,
/// com barra de endereço editável, histórico Voltar/Avançar, links clicáveis, imagens e rolagem vertical.
/// </summary>
public sealed partial class FormigaWebBrowser : FormigaView
{
    private static readonly HttpClient SharedHttpClient = CreateSharedHttpClient();

    private readonly Stack<string> _backStack = new();
    private readonly Stack<string> _forwardStack = new();
    private readonly List<WebDocumentBlock> _blocks = new();
    private readonly List<WebLinkHitRegion> _linkRegions = new();
    private readonly Dictionary<string, SKBitmap> _imageCache = new(StringComparer.OrdinalIgnoreCase);

    private CancellationTokenSource? _loadCts;
    private string _url = string.Empty;
    private string _addressText = string.Empty;
    private string _pageTitle = "Nova guia";
    private string _htmlContent = string.Empty;
    private string _statusMessage = "Pronto";
    private bool _isLoading;
    private bool _isAddressFocused;
    private bool _showNavigationBar = true;
    private bool _showStatusBar = true;
    private float _navigationBarHeight = 38f;
    private float _statusBarHeight = 24f;
    private float _scrollY;
    private float _contentHeight;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _accentColor;
    private FormigaColor? _documentBackgroundColor;

    public const float ScrollbarWidth = 10f;

    public override bool CanFocus => true;

    internal Action<Action>? DispatchToMainThread { get; set; }

    public string Url => _url;

    public string AddressText
    {
        get => _addressText;
        set { _addressText = value ?? string.Empty; Invalidate(); }
    }

    public string PageTitle => _pageTitle;
    public string HtmlContent => _htmlContent;
    public string StatusMessage => _statusMessage;
    public bool IsLoading => _isLoading;

    public bool IsAddressFocused
    {
        get => _isAddressFocused;
        internal set { if (_isAddressFocused == value) return; _isAddressFocused = value; Invalidate(); }
    }

    public bool ShowNavigationBar
    {
        get => _showNavigationBar;
        set { _showNavigationBar = value; UpdateScrollBounds(); Invalidate(); }
    }

    public bool ShowStatusBar
    {
        get => _showStatusBar;
        set { _showStatusBar = value; UpdateScrollBounds(); Invalidate(); }
    }

    public float NavigationBarHeight
    {
        get => _navigationBarHeight;
        set { _navigationBarHeight = Math.Clamp(value, 30f, 56f); UpdateScrollBounds(); Invalidate(); }
    }

    public float StatusBarHeight
    {
        get => _statusBarHeight;
        set { _statusBarHeight = Math.Clamp(value, 18f, 40f); UpdateScrollBounds(); Invalidate(); }
    }

    public float? CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; Invalidate(); }
    }

    public FormigaColor? BackgroundColor
    {
        get => _backgroundColor;
        set { _backgroundColor = value; Invalidate(); }
    }

    public FormigaColor? BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public FormigaColor? AccentColor
    {
        get => _accentColor;
        set { _accentColor = value; Invalidate(); }
    }

    public FormigaColor? DocumentBackgroundColor => _documentBackgroundColor;

    public bool CanGoBack => _backStack.Count > 0;
    public bool CanGoForward => _forwardStack.Count > 0;

    public IReadOnlyList<WebDocumentBlock> DocumentBlocks => _blocks;
    public IReadOnlyList<WebLinkHitRegion> LinkHitRegions => _linkRegions;

    public WebBrowserAction HoveredAction { get; internal set; } = WebBrowserAction.None;
    public string? HoveredLinkHref { get; internal set; }
    public bool IsVerticalScrollbarHovered { get; internal set; }

    public float ScrollY
    {
        get => _scrollY;
        set
        {
            UpdateScrollBounds();
            float clamped = Math.Clamp(value, 0f, MaxScrollY);
            if (MathF.Abs(_scrollY - clamped) < 0.01f) return;
            _scrollY = clamped;
            Invalidate();
        }
    }

    public float MaxScrollY { get; private set; }
    public bool HasVerticalScrollbar => MaxScrollY > 0.5f;

    public event Action<string>? OnNavigated;
    public event Action<string>? OnTitleChanged;
    public event Action<string, string>? OnLoadFailed;

    public FormigaWebBrowser(WebBrowserOptions? options = null)
    {
        if (options is null)
            return;

        _showNavigationBar = options.ShowNavigationBar;
        _showStatusBar = options.ShowStatusBar;
        _navigationBarHeight = Math.Clamp(options.NavigationBarHeight, 30f, 56f);
        _statusBarHeight = Math.Clamp(options.StatusBarHeight, 18f, 40f);
        _cornerRadius = options.CornerRadius;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _accentColor = options.AccentColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.OnNavigated is not null) OnNavigated += options.OnNavigated;
        if (options.OnTitleChanged is not null) OnTitleChanged += options.OnTitleChanged;
        if (options.OnLoadFailed is not null) OnLoadFailed += options.OnLoadFailed;

        if (!string.IsNullOrWhiteSpace(options.HtmlContent))
        {
            LoadHtml(options.HtmlContent, string.IsNullOrWhiteSpace(options.Url) ? "about:html" : options.Url);
        }
        else if (!string.IsNullOrWhiteSpace(options.Url))
        {
            _url = NormalizeUrl(options.Url);
            _addressText = _url;
            Navigate(_url);
        }
        else
        {
            LoadHtml(BuildWelcomeHtml(), "about:formiga");
        }
    }

    public RectF GetNavigationBarRect() =>
        _showNavigationBar
            ? new RectF(Bounds.X, Bounds.Y, Bounds.Width, Math.Min(_navigationBarHeight, Bounds.Height))
            : new RectF(Bounds.X, Bounds.Y, Bounds.Width, 0f);

    public RectF GetStatusBarRect() =>
        _showStatusBar
            ? new RectF(Bounds.X, Bounds.Bottom - Math.Min(_statusBarHeight, Bounds.Height), Bounds.Width, Math.Min(_statusBarHeight, Bounds.Height))
            : new RectF(Bounds.X, Bounds.Bottom, Bounds.Width, 0f);

    public RectF GetContentViewportRect()
    {
        float top = Bounds.Y + (_showNavigationBar ? _navigationBarHeight : 0f);
        float bottom = Bounds.Bottom - (_showStatusBar ? _statusBarHeight : 0f);
        float w = Math.Max(20f, Bounds.Width - (HasVerticalScrollbar ? ScrollbarWidth : 0f));
        float h = Math.Max(20f, bottom - top);
        return new RectF(Bounds.X, top, w, h);
    }

    public (RectF BackBtn, RectF ForwardBtn, RectF ReloadBtn, RectF AddressRect, RectF GoBtn, RectF ExternalBtn) GetNavigationControlRects()
    {
        if (!_showNavigationBar)
            return default;

        RectF bar = GetNavigationBarRect();
        const float btnW = 28f;
        const float btnH = 26f;
        const float gap = 4f;
        float y = bar.Y + (bar.Height - btnH) * 0.5f;

        var backBtn = new RectF(bar.X + 8f, y, btnW, btnH);
        var fwdBtn = new RectF(backBtn.Right + gap, y, btnW, btnH);
        var reloadBtn = new RectF(fwdBtn.Right + gap, y, btnW, btnH);

        var extBtn = new RectF(bar.Right - 8f - btnW, y, btnW, btnH);
        var goBtn = new RectF(extBtn.X - gap - 36f, y, 36f, btnH);

        float addrX = reloadBtn.Right + 6f;
        float addrW = Math.Max(40f, goBtn.X - 6f - addrX);
        var addrRect = new RectF(addrX, y, addrW, btnH);

        return (backBtn, fwdBtn, reloadBtn, addrRect, goBtn, extBtn);
    }

    public WebBrowserAction HitTestNavigationAction(float localX, float localY)
    {
        if (!_showNavigationBar || !GetNavigationBarRect().Contains(localX, localY))
            return WebBrowserAction.None;

        var (back, fwd, reload, _, go, ext) = GetNavigationControlRects();
        if (back.Contains(localX, localY)) return WebBrowserAction.Back;
        if (fwd.Contains(localX, localY)) return WebBrowserAction.Forward;
        if (reload.Contains(localX, localY)) return WebBrowserAction.Reload;
        if (go.Contains(localX, localY)) return WebBrowserAction.Go;
        if (ext.Contains(localX, localY)) return WebBrowserAction.OpenExternal;
        return WebBrowserAction.None;
    }

    public bool IsPointInAddressBar(float localX, float localY) =>
        _showNavigationBar && GetNavigationControlRects().AddressRect.Contains(localX, localY);

    public string? HitTestLink(float localX, float localY)
    {
        if (!GetContentViewportRect().Contains(localX, localY))
            return null;

        for (int i = _linkRegions.Count - 1; i >= 0; i--)
        {
            if (_linkRegions[i].Bounds.Contains(localX, localY))
                return _linkRegions[i].Href;
        }
        return null;
    }

    public RectF GetVerticalScrollbarTrackRect()
    {
        if (!HasVerticalScrollbar)
            return new RectF(0, 0, 0, 0);

        RectF vp = GetContentViewportRect();
        return new RectF(Bounds.Right - ScrollbarWidth, vp.Y, ScrollbarWidth, vp.Height);
    }

    public RectF GetVerticalScrollbarThumbRect()
    {
        if (!HasVerticalScrollbar)
            return new RectF(0, 0, 0, 0);

        RectF track = GetVerticalScrollbarTrackRect();
        float viewportH = Math.Max(1f, track.Height);
        float totalH = viewportH + MaxScrollY;
        float thumbH = Math.Clamp(track.Height * (viewportH / totalH), 22f, Math.Max(22f, track.Height - 4f));
        float travel = Math.Max(0f, track.Height - 4f - thumbH);
        float ratio = MaxScrollY > 0f ? _scrollY / MaxScrollY : 0f;
        return new RectF(track.X + 2f, track.Y + 2f + travel * ratio, Math.Max(4f, track.Width - 4f), thumbH);
    }

    /// <summary>Carrega diretamente conteúdo HTML dentro do componente WebBrowser.</summary>
    public void LoadHtml(string html, string? baseUrl = null, bool pushHistory = false)
    {
        string nextUrl = string.IsNullOrWhiteSpace(baseUrl) ? "about:html" : baseUrl;
        if (pushHistory && !string.IsNullOrWhiteSpace(_url) && !string.Equals(_url, nextUrl, StringComparison.OrdinalIgnoreCase))
        {
            _backStack.Push(_url);
            _forwardStack.Clear();
        }

        _loadCts?.Cancel();
        _isLoading = false;
        _url = nextUrl;
        _addressText = nextUrl;
        _htmlContent = html ?? string.Empty;
        _scrollY = 0f;

        ParseHtmlIntoBlocks(_htmlContent);
        _statusMessage = $"Carregado ({_blocks.Count} blocos) — {_url}";
        Invalidate();

        OnTitleChanged?.Invoke(_pageTitle);
        OnNavigated?.Invoke(_url);
    }

    /// <summary>Navega para uma URL (HTTP/HTTPS, arquivo local ou página interna about:).</summary>
    public void Navigate(string url, bool pushHistory = true)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        string normalized = NormalizeUrl(url);
        if (pushHistory && !string.IsNullOrWhiteSpace(_url) && !string.Equals(_url, normalized, StringComparison.OrdinalIgnoreCase))
        {
            _backStack.Push(_url);
            _forwardStack.Clear();
        }

        _url = normalized;
        _addressText = normalized;
        _scrollY = 0f;

        if (normalized.Equals("about:blank", StringComparison.OrdinalIgnoreCase))
        {
            LoadHtml("<html><head><title>Página em branco</title></head><body></body></html>", normalized, pushHistory: false);
            return;
        }

        if (normalized.Equals("about:formiga", StringComparison.OrdinalIgnoreCase))
        {
            LoadHtml(BuildWelcomeHtml(), normalized, pushHistory: false);
            return;
        }

        if (Uri.TryCreate(normalized, UriKind.Absolute, out Uri? uri) && uri.IsFile)
        {
            if (File.Exists(uri.LocalPath))
            {
                string fileHtml = File.ReadAllText(uri.LocalPath);
                LoadHtml(fileHtml, normalized, pushHistory: false);
            }
            else
            {
                ApplyLoadError(normalized, $"Arquivo local não encontrado: {uri.LocalPath}");
            }
            return;
        }

        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        CancellationToken ct = _loadCts.Token;

        _isLoading = true;
        _statusMessage = $"Carregando {normalized}...";
        Invalidate();

        _ = FetchUrlAsync(normalized, ct);
    }

    public void GoBack()
    {
        if (!CanGoBack) return;
        string prev = _backStack.Pop();
        if (!string.IsNullOrWhiteSpace(_url))
            _forwardStack.Push(_url);
        Navigate(prev, pushHistory: false);
    }

    public void GoForward()
    {
        if (!CanGoForward) return;
        string next = _forwardStack.Pop();
        if (!string.IsNullOrWhiteSpace(_url))
            _backStack.Push(_url);
        Navigate(next, pushHistory: false);
    }

    public void Reload()
    {
        if (string.IsNullOrWhiteSpace(_url))
            return;

        if (_url.StartsWith("about:html", StringComparison.OrdinalIgnoreCase))
            LoadHtml(_htmlContent, _url, pushHistory: false);
        else
            Navigate(_url, pushHistory: false);
    }

    public void NavigateFromAddressBar()
    {
        _isAddressFocused = false;
        Navigate(_addressText, pushHistory: true);
    }

    public void OpenInExternalBrowser()
    {
        if (string.IsNullOrWhiteSpace(_url) || _url.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _statusMessage = $"Não foi possível abrir navegador externo: {ex.Message}";
            Invalidate();
        }
    }

    internal void HandleLinkClick(string href)
    {
        if (string.IsNullOrWhiteSpace(href))
            return;

        string target = ResolveRelativeUrl(_url, href);
        Navigate(target, pushHistory: true);
    }

    internal void InsertAddressText(string text)
    {
        if (!_isAddressFocused || string.IsNullOrEmpty(text))
            return;

        _addressText += text.Replace("\r", string.Empty).Replace("\n", string.Empty);
        Invalidate();
    }

    internal void BackspaceAddress()
    {
        if (!_isAddressFocused || _addressText.Length == 0)
            return;

        _addressText = _addressText[..^1];
        Invalidate();
    }

    internal void SetLayoutMetrics(float contentHeight, List<WebLinkHitRegion> linkRegions)
    {
        _contentHeight = contentHeight;
        _linkRegions.Clear();
        _linkRegions.AddRange(linkRegions);
        UpdateScrollBounds();
    }

    internal SKBitmap? GetCachedImage(string imageUrl) =>
        _imageCache.TryGetValue(imageUrl, out SKBitmap? bmp) ? bmp : null;

    public void ScrollBy(float deltaY)
    {
        UpdateScrollBounds();
        if (MaxScrollY <= 0f) return;
        ScrollY = _scrollY + deltaY;
    }

    internal void UpdateScrollBounds()
    {
        RectF vp = GetContentViewportRect();
        MaxScrollY = Math.Max(0f, _contentHeight - vp.Height);
        _scrollY = Math.Clamp(_scrollY, 0f, MaxScrollY);
    }

    private async Task FetchUrlAsync(string targetUrl, CancellationToken ct)
    {
        try
        {
            using var response = await SharedHttpClient.GetAsync(targetUrl, ct).ConfigureAwait(false);
            string finalUrl = response.RequestMessage?.RequestUri?.ToString() ?? targetUrl;
            string body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            if (ct.IsCancellationRequested || IsDisposed)
                return;

            RunOnUiThread(() =>
            {
                if (IsDisposed || ct.IsCancellationRequested)
                    return;

                _isLoading = false;
                _url = finalUrl;
                _addressText = finalUrl;
                _htmlContent = body;
                ParseHtmlIntoBlocks(body);
                _statusMessage = response.IsSuccessStatusCode
                    ? $"HTTP {(int)response.StatusCode} — {_url}"
                    : $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})";
                Invalidate();

                OnTitleChanged?.Invoke(_pageTitle);
                OnNavigated?.Invoke(_url);
                StartPrefetchImages(finalUrl, ct);
            });
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (IsDisposed || ct.IsCancellationRequested)
                return;

            RunOnUiThread(() => ApplyLoadError(targetUrl, ex.Message));
        }
    }

    private void ApplyLoadError(string targetUrl, string error)
    {
        _isLoading = false;
        _pageTitle = "Não foi possível carregar a página";
        _statusMessage = $"Erro: {error}";
        string safeErr = WebUtility.HtmlEncode(error);
        string safeUrl = WebUtility.HtmlEncode(targetUrl);
        string fallbackHtml = $"<html><head><title>Erro ao carregar</title></head><body>" +
                              $"<h1>Não foi possível carregar a página</h1>" +
                              $"<p>Endereço solicitado: {safeUrl}</p>" +
                              $"<blockquote>{safeErr}</blockquote>" +
                              $"<p>Verifique a conexão de rede ou carregue conteúdo local via <code>LoadHtml(...)</code>.</p>" +
                              $"<a href=\"about:formiga\">Voltar para a página inicial do WebBrowser</a>" +
                              $"</body></html>";
        ParseHtmlIntoBlocks(fallbackHtml);
        Invalidate();
        OnLoadFailed?.Invoke(targetUrl, error);
    }

    private void StartPrefetchImages(string baseUrl, CancellationToken ct)
    {
        foreach (WebDocumentBlock block in _blocks)
        {
            if (block.Kind != WebBlockKind.Image || string.IsNullOrWhiteSpace(block.ImageUrl))
                continue;

            string resolved = ResolveRelativeUrl(baseUrl, block.ImageUrl);
            if (_imageCache.ContainsKey(resolved))
                continue;

            _ = Task.Run(async () =>
            {
                try
                {
                    byte[] bytes;
                    if (Uri.TryCreate(resolved, UriKind.Absolute, out Uri? u) && u.IsFile && File.Exists(u.LocalPath))
                        bytes = await File.ReadAllBytesAsync(u.LocalPath, ct).ConfigureAwait(false);
                    else
                        bytes = await SharedHttpClient.GetByteArrayAsync(resolved, ct).ConfigureAwait(false);

                    SKBitmap? bmp = SKBitmap.Decode(bytes);
                    if (bmp is null) return;

                    RunOnUiThread(() =>
                    {
                        if (IsDisposed) { bmp.Dispose(); return; }
                        _imageCache[resolved] = bmp;
                        Invalidate();
                    });
                }
                catch
                {
                    // Ignora imagens indisponíveis sem interromper o documento
                }
            }, ct);
        }
    }

    private void RunOnUiThread(Action action)
    {
        if (DispatchToMainThread is not null)
            DispatchToMainThread(action);
        else
            action();
    }

    private void ParseHtmlIntoBlocks(string html)
    {
        _blocks.Clear();
        _documentBackgroundColor = null;

        if (string.IsNullOrWhiteSpace(html))
        {
            _pageTitle = _url;
            return;
        }

        Match titleMatch = TitleRegex().Match(html);
        _pageTitle = titleMatch.Success
            ? CleanInlineText(titleMatch.Groups[1].Value)
            : (_url.StartsWith("about:", StringComparison.OrdinalIgnoreCase) ? "Formiga WebBrowser" : _url);

        Match bodyStyleMatch = BodyBgColorRegex().Match(html);
        if (bodyStyleMatch.Success && TryParseHexColor(bodyStyleMatch.Groups[1].Value, out FormigaColor parsedBg))
            _documentBackgroundColor = parsedBg;

        // Remove scripts, styles, comments e head
        string cleaned = CommentRegex().Replace(html, string.Empty);
        cleaned = ScriptStyleRegex().Replace(cleaned, string.Empty);
        cleaned = HeadRegex().Replace(cleaned, string.Empty);

        // Extrai blocos semânticos em ordem de aparição
        MatchCollection matches = BlockElementRegex().Matches(cleaned);
        foreach (Match m in matches)
        {
            string tag = m.Groups["tag"].Value.ToLowerInvariant();
            string attrs = m.Groups["attrs"].Value;
            string inner = m.Groups["inner"].Value;

            if (tag == "hr")
            {
                _blocks.Add(new WebDocumentBlock { Kind = WebBlockKind.Divider });
                continue;
            }

            if (tag == "img")
            {
                string src = ExtractAttr(attrs, "src");
                string alt = ExtractAttr(attrs, "alt");
                if (!string.IsNullOrWhiteSpace(src))
                {
                    _blocks.Add(new WebDocumentBlock
                    {
                        Kind = WebBlockKind.Image,
                        ImageUrl = ResolveRelativeUrl(_url, src),
                        Text = CleanInlineText(alt)
                    });
                }
                continue;
            }

            if (tag == "a")
            {
                string href = ExtractAttr(attrs, "href");
                string text = CleanInlineText(inner);
                if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(href))
                {
                    _blocks.Add(new WebDocumentBlock
                    {
                        Kind = WebBlockKind.Link,
                        Text = text,
                        Href = ResolveRelativeUrl(_url, href)
                    });
                }
                continue;
            }

            string textContent = CleanInlineText(inner);
            if (string.IsNullOrWhiteSpace(textContent))
                continue;

            FormigaColor? bg = TryExtractInlineColor(attrs, "background-color") ?? TryExtractInlineColor(attrs, "background");
            FormigaColor? fg = TryExtractInlineColor(attrs, "color");

            WebBlockKind kind = tag switch
            {
                "h1" => WebBlockKind.Heading1,
                "h2" => WebBlockKind.Heading2,
                "h3" or "h4" or "h5" or "h6" => WebBlockKind.Heading3,
                "li" => WebBlockKind.ListItem,
                "pre" or "code" => WebBlockKind.CodeBlock,
                "blockquote" => WebBlockKind.Quote,
                _ => WebBlockKind.Paragraph
            };

            _blocks.Add(new WebDocumentBlock
            {
                Kind = kind,
                Text = textContent,
                BackgroundColor = bg,
                TextColor = fg
            });

            // Se o parágrafo/container tiver links internos, expõe como links clicáveis logo abaixo
            foreach (Match linkMatch in AnchorRegex().Matches(inner))
            {
                string href = ExtractAttr(linkMatch.Groups[1].Value, "href");
                string linkText = CleanInlineText(linkMatch.Groups[2].Value);
                if (!string.IsNullOrWhiteSpace(href) && !string.IsNullOrWhiteSpace(linkText) && !string.Equals(linkText, textContent, StringComparison.Ordinal))
                {
                    _blocks.Add(new WebDocumentBlock
                    {
                        Kind = WebBlockKind.Link,
                        Text = linkText,
                        Href = ResolveRelativeUrl(_url, href)
                    });
                }
            }
        }

        // Fallback para documentos de texto puro ou HTML mínimo sem tags de bloco
        if (_blocks.Count == 0)
        {
            string plain = CleanInlineText(cleaned);
            if (!string.IsNullOrWhiteSpace(plain))
                _blocks.Add(new WebDocumentBlock { Kind = WebBlockKind.Paragraph, Text = plain });
        }
    }

    private static string NormalizeUrl(string url)
    {
        string trimmed = url.Trim();
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("file://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        if (File.Exists(trimmed))
            return new Uri(Path.GetFullPath(trimmed)).AbsoluteUri;

        return "https://" + trimmed;
    }

    private static string ResolveRelativeUrl(string baseUrl, string href)
    {
        string clean = href.Trim();
        if (clean.StartsWith("about:", StringComparison.OrdinalIgnoreCase)
            || clean.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || clean.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || clean.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            return clean;
        }

        if (Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri? baseUri)
            && Uri.TryCreate(baseUri, clean, out Uri? resolved))
        {
            return resolved.ToString();
        }

        return clean;
    }

    private static string CleanInlineText(string raw)
    {
        string noTags = AnyTagRegex().Replace(raw, " ");
        string decoded = WebUtility.HtmlDecode(noTags);
        return WhitespaceRegex().Replace(decoded, " ").Trim();
    }

    private static string ExtractAttr(string attrs, string name)
    {
        Match m = Regex.Match(attrs, $@"\b{name}\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))", RegexOptions.IgnoreCase);
        if (!m.Success) return string.Empty;
        return m.Groups[1].Success ? m.Groups[1].Value
            : m.Groups[2].Success ? m.Groups[2].Value
            : m.Groups[3].Value;
    }

    private static FormigaColor? TryExtractInlineColor(string attrs, string cssProp)
    {
        string style = ExtractAttr(attrs, "style");
        if (string.IsNullOrWhiteSpace(style)) return null;
        Match m = Regex.Match(style, $@"(?:^|;)\s*{cssProp}\s*:\s*(#[0-9a-fA-F]{{6,8}})", RegexOptions.IgnoreCase);
        return m.Success && TryParseHexColor(m.Groups[1].Value, out FormigaColor c) ? c : null;
    }

    private static bool TryParseHexColor(string hex, out FormigaColor color)
    {
        try
        {
            color = FormigaColor.FromHex(hex);
            return true;
        }
        catch
        {
            color = default;
            return false;
        }
    }

    private static HttpClient CreateSharedHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FormigaPresentationView-WebBrowser/1.2");
        return client;
    }

    private static string BuildWelcomeHtml() => """
        <html>
          <head><title>Formiga WebBrowser</title></head>
          <body>
            <h1>Formiga WebBrowser Embarcado</h1>
            <p>Este componente carrega e exibe páginas Web diretamente dentro da sua aplicação, respeitando exatamente a posição (X, Y) e as dimensões (Width, Height) configuradas.</p>
            <h2>Recursos suportados</h2>
            <li>Navegação HTTP / HTTPS com barra de endereço editável e histórico Voltar / Avançar</li>
            <li>Renderização de títulos, parágrafos, listas, citações, blocos de código, links clicáveis e imagens</li>
            <li>Carregamento instantâneo de HTML local com <code>LoadHtml(...)</code></li>
            <hr/>
            <a href="https://example.com">Abrir example.com</a>
          </body>
        </html>
        """;

    [GeneratedRegex(@"<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TitleRegex();

    [GeneratedRegex(@"<body[^>]*?(?:bgcolor\s*=\s*[""']?(#[0-9a-fA-F]{6})|background(?:-color)?\s*:\s*(#[0-9a-fA-F]{6}))", RegexOptions.IgnoreCase)]
    private static partial Regex BodyBgColorRegex();

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex CommentRegex();

    [GeneratedRegex(@"<(script|style|noscript|svg)[^>]*>.*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ScriptStyleRegex();

    [GeneratedRegex(@"<head[^>]*>.*?</head>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex HeadRegex();

    [GeneratedRegex(@"<(?<tag>hr|img)(?<attrs>[^>]*)/?>|<(?<tag>h1|h2|h3|h4|h5|h6|p|li|blockquote|pre|tr|a)(?<attrs>[^>]*)>(?<inner>.*?)</\k<tag>>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex BlockElementRegex();

    [GeneratedRegex(@"<a([^>]*)>(.*?)</a>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex AnchorRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex AnyTagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    public override void Dispose()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;

        foreach (SKBitmap bmp in _imageCache.Values)
            bmp.Dispose();
        _imageCache.Clear();

        _blocks.Clear();
        _linkRegions.Clear();
        OnNavigated = null;
        OnTitleChanged = null;
        OnLoadFailed = null;
        base.Dispose();
    }
}
