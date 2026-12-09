using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>
/// Opções de criação de um botão via API <c>CreateButton</c>.
/// </summary>
public sealed class ButtonOptions
{
    public string Text { get; set; } = "Button";
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 140f;
    public float Height { get; set; } = 38f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? HoverColor { get; set; }
    public FormigaColor? PressedColor { get; set; }
    public FormigaColor? FontColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public float? FontSize { get; set; }
    public float? CornerRadius { get; set; }
    public float Opacity { get; set; } = 1f;
    public string? Icon { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action? OnClick { get; set; }
}

/// <summary>
/// Componente interativo de botão com suporte a animações suaves de hover/clique,
/// ícone opcional, cores personalizadas e eventos OnClick/OnHover/OnFocus.
/// </summary>
public sealed class FormigaButton : FormigaView
{
    private string _text = "Button";
    private string? _icon;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _hoverColor;
    private FormigaColor? _pressedColor;
    private FormigaColor? _fontColor;
    private FormigaColor? _borderColor;
    private float? _fontSize;
    private float? _cornerRadius;

    internal Action? PendingOptionsClick { get; set; }

    public override bool CanFocus => true;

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

    /// <summary>Glifo ou texto de ícone exibido antes do rótulo do botão (opcional).</summary>
    public string? Icon
    {
        get => _icon;
        set
        {
            if (_icon == value) return;
            _icon = value;
            Invalidate();
        }
    }

    public FormigaColor? BackgroundColor
    {
        get => _backgroundColor;
        set { _backgroundColor = value; Invalidate(); }
    }

    public FormigaColor? HoverColor
    {
        get => _hoverColor;
        set { _hoverColor = value; Invalidate(); }
    }

    public FormigaColor? PressedColor
    {
        get => _pressedColor;
        set { _pressedColor = value; Invalidate(); }
    }

    public FormigaColor? FontColor
    {
        get => _fontColor;
        set { _fontColor = value; Invalidate(); }
    }

    public FormigaColor? BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public float? FontSize
    {
        get => _fontSize;
        set { _fontSize = value; Invalidate(); }
    }

    public float? CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; Invalidate(); }
    }

    public FormigaButton(ButtonOptions? options = null)
    {
        if (options is null)
            return;

        _text = options.Text;
        _icon = options.Icon;
        _backgroundColor = options.BackgroundColor;
        _hoverColor = options.HoverColor;
        _pressedColor = options.PressedColor;
        _fontColor = options.FontColor;
        _borderColor = options.BorderColor;
        _fontSize = options.FontSize;
        _cornerRadius = options.CornerRadius;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.OnClick is not null)
        {
            PendingOptionsClick = options.OnClick;
            OnClick += _ => PendingOptionsClick?.Invoke();
        }
    }

    public override SizeF? MeasureContent(FormigaTheme theme)
    {
        float size = _fontSize ?? Style?.FontSize ?? theme.Typography.BodyFontSize;
        string display = string.IsNullOrEmpty(_icon) ? _text : $"{_icon}  {_text}";
        float estimatedWidth = Math.Max(64f, display.Length * (size * 0.62f));
        float estimatedHeight = size * 1.6f;
        return new SizeF(estimatedWidth, estimatedHeight);
    }
}
