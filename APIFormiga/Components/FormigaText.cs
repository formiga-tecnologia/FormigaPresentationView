using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>
/// Opções de criação de um texto em tela via API <c>CreateText</c>.
/// </summary>
public sealed class TextOptions
{
    public string Text { get; set; } = string.Empty;
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 300f;
    public float Height { get; set; } = 32f;
    public float? FontSize { get; set; }
    public FormigaColor? FontColor { get; set; }
    public string? FontFamily { get; set; }
    public bool Bold { get; set; }
    public float Opacity { get; set; } = 1f;
    public TextAlignment TextAlignment { get; set; } = TextAlignment.Left;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public bool AutoSize { get; set; }
}

/// <summary>
/// Componente de texto estático ou dinâmico renderizado com alta nitidez via SkiaSharp.
/// </summary>
public sealed class FormigaText : FormigaView
{
    private string _text = string.Empty;
    private float? _fontSize;
    private FormigaColor? _fontColor;
    private string? _fontFamily;
    private bool _bold;
    private TextAlignment _textAlignment = TextAlignment.Left;

    public string Text
    {
        get => _text;
        set
        {
            if (_text == value) return;
            _text = value ?? string.Empty;
            Invalidate();
        }
    }

    public float? FontSize
    {
        get => _fontSize;
        set { _fontSize = value; Invalidate(); }
    }

    public FormigaColor? FontColor
    {
        get => _fontColor;
        set { _fontColor = value; Invalidate(); }
    }

    public string? FontFamily
    {
        get => _fontFamily;
        set { _fontFamily = value; Invalidate(); }
    }

    public bool Bold
    {
        get => _bold;
        set { _bold = value; Invalidate(); }
    }

    public TextAlignment TextAlignment
    {
        get => _textAlignment;
        set { _textAlignment = value; Invalidate(); }
    }

    public FormigaText(TextOptions? options = null)
    {
        if (options is null)
            return;

        _text = options.Text;
        _fontSize = options.FontSize;
        _fontColor = options.FontColor;
        _fontFamily = options.FontFamily;
        _bold = options.Bold;
        _textAlignment = options.TextAlignment;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;
        Layout.AutoSize = options.AutoSize;
        Layout.Padding = new Thickness(4f, 2f);
    }

    public override SizeF? MeasureContent(FormigaTheme theme)
    {
        float size = _fontSize ?? Style?.FontSize ?? theme.Typography.BodyFontSize;
        float estimatedWidth = Math.Max(20f, _text.Length * (size * 0.58f));
        float estimatedHeight = size * 1.45f;
        return new SizeF(estimatedWidth, estimatedHeight);
    }
}
