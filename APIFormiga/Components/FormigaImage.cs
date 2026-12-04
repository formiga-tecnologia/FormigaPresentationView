using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Modo de ajuste de uma imagem dentro das dimensões (Width/Height) configuradas.</summary>
public enum ImageScaleMode
{
    /// <summary>Mantém a proporção exibindo toda a imagem dentro da área (sem cortes).</summary>
    Contain,
    /// <summary>Mantém a proporção preenchendo toda a área (recortando excessos).</summary>
    Cover,
    /// <summary>Estica a imagem para preencher exatamente a largura e altura informadas.</summary>
    Stretch,
    /// <summary>Centraliza a imagem em seu tamanho natural sem redimensionar.</summary>
    None
}

/// <summary>Opções de criação de um componente de imagem (.png, .jpg, .jpeg) via API <c>CreateImage</c>.</summary>
public sealed class ImageOptions
{
    /// <summary>Caminho do arquivo de imagem (.png, .jpg, .jpeg).</summary>
    public string? SourcePath { get; set; }

    /// <summary>Bytes codificados da imagem (.png, .jpg, .jpeg) para carregamento em memória.</summary>
    public byte[]? ImageBytes { get; set; }

    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 180f;
    public float Height { get; set; } = 120f;
    public ImageScaleMode ScaleMode { get; set; } = ImageScaleMode.Contain;
    public float Opacity { get; set; } = 1f;
    public float CornerRadius { get; set; } = 6f;
    public float RotationDegrees { get; set; }
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public float BorderWidth { get; set; } = 1f;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
}

/// <summary>
/// Componente de exibição de imagens (.png e .jpg/.jpeg) com controle completo de
/// largura, altura, modo de escala, opacidade, rotação, bordas e cantos arredondados.
/// </summary>
public sealed class FormigaImage : FormigaView
{
    private SKImage? _skImage;
    private string? _sourcePath;
    private ImageScaleMode _scaleMode = ImageScaleMode.Contain;
    private float _opacity = 1f;
    private float _cornerRadius = 6f;
    private float _rotationDegrees;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private float _borderWidth = 1f;

    /// <summary>Instância SkiaSharp decodificada em memória (somente leitura interna).</summary>
    internal SKImage? SkiaImage => _skImage;

    /// <summary>Caminho do arquivo carregado (quando carregado de disco).</summary>
    public string? SourcePath
    {
        get => _sourcePath;
        set
        {
            if (_sourcePath == value) return;
            if (!string.IsNullOrWhiteSpace(value))
                LoadFromFile(value);
            else
                ClearImage();
        }
    }

    /// <summary>Indica se a imagem foi carregada com sucesso.</summary>
    public bool IsLoaded => _skImage is not null;

    /// <summary>Mensagem de erro caso a imagem não tenha sido carregada.</summary>
    public string? LoadError { get; private set; }

    /// <summary>Largura original da imagem em pixels.</summary>
    public int NaturalWidth => _skImage?.Width ?? 0;

    /// <summary>Altura original da imagem em pixels.</summary>
    public int NaturalHeight => _skImage?.Height ?? 0;

    public ImageScaleMode ScaleMode
    {
        get => _scaleMode;
        set { if (_scaleMode == value) return; _scaleMode = value; Invalidate(); }
    }

    public float Opacity
    {
        get => _opacity;
        set { _opacity = Math.Clamp(value, 0f, 1f); Invalidate(); }
    }

    public float CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = Math.Max(0f, value); Invalidate(); }
    }

    public float RotationDegrees
    {
        get => _rotationDegrees;
        set { _rotationDegrees = value; Invalidate(); }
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

    public float BorderWidth
    {
        get => _borderWidth;
        set { _borderWidth = Math.Max(0f, value); Invalidate(); }
    }

    public FormigaImage(ImageOptions? options = null)
    {
        if (options is null)
            return;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        _scaleMode = options.ScaleMode;
        _opacity = Math.Clamp(options.Opacity, 0f, 1f);
        _cornerRadius = Math.Max(0f, options.CornerRadius);
        _rotationDegrees = options.RotationDegrees;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _borderWidth = Math.Max(0f, options.BorderWidth);

        if (options.ImageBytes is not null && options.ImageBytes.Length > 0)
            LoadFromBytes(options.ImageBytes);
        else if (!string.IsNullOrWhiteSpace(options.SourcePath))
            LoadFromFile(options.SourcePath);
    }

    /// <summary>Carrega uma imagem .png, .jpg ou .jpeg a partir de um arquivo em disco.</summary>
    public bool LoadFromFile(string path)
    {
        _sourcePath = path;
        LoadError = null;

        try
        {
            string resolved = ResolvePath(path);
            if (!File.Exists(resolved))
            {
                ClearImageInternal($"Arquivo não encontrado: {Path.GetFileName(path)}");
                return false;
            }

            using SKData data = SKData.Create(resolved);
            if (data is null)
            {
                ClearImageInternal("Não foi possível ler os dados do arquivo.");
                return false;
            }

            SKImage? img = SKImage.FromEncodedData(data);
            if (img is null)
            {
                ClearImageInternal("Formato de imagem inválido ou corrompido.");
                return false;
            }

            _skImage?.Dispose();
            _skImage = img;
            Invalidate();
            return true;
        }
        catch (Exception ex)
        {
            ClearImageInternal(ex.Message);
            return false;
        }
    }

    /// <summary>Carrega uma imagem .png, .jpg ou .jpeg a partir de um array de bytes em memória.</summary>
    public bool LoadFromBytes(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        LoadError = null;

        try
        {
            using SKData data = SKData.CreateCopy(bytes);
            SKImage? img = SKImage.FromEncodedData(data);
            if (img is null)
            {
                ClearImageInternal("Bytes de imagem inválidos.");
                return false;
            }

            _skImage?.Dispose();
            _skImage = img;
            Invalidate();
            return true;
        }
        catch (Exception ex)
        {
            ClearImageInternal(ex.Message);
            return false;
        }
    }

    /// <summary>Ajusta dinamicamente a largura e a altura da imagem na tela.</summary>
    public void SetSize(float width, float height)
    {
        Layout.Width = Math.Max(16f, width);
        Layout.Height = Math.Max(16f, height);
        if (OwnerPage is not null)
            OwnerPage.NeedsLayout = true;
        Invalidate();
    }

    /// <summary>Limpa a imagem atualmente carregada.</summary>
    public void ClearImage()
    {
        _sourcePath = null;
        ClearImageInternal(null);
    }

    private void ClearImageInternal(string? error)
    {
        _skImage?.Dispose();
        _skImage = null;
        LoadError = error;
        Invalidate();
    }

    private static string ResolvePath(string path)
    {
        if (Path.IsPathRooted(path) && File.Exists(path))
            return path;

        if (File.Exists(path))
            return Path.GetFullPath(path);

        string fromBase = Path.Combine(AppContext.BaseDirectory, path);
        if (File.Exists(fromBase))
            return fromBase;

        return path;
    }

    public override void Dispose()
    {
        _skImage?.Dispose();
        _skImage = null;
        base.Dispose();
    }
}
