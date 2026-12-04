using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Opções de criação de uma CheckBox via API <c>CreateCheckBox</c>.</summary>
public sealed class CheckBoxOptions
{
    public string Text { get; set; } = "CheckBox";
    public bool IsChecked { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 210f;
    public float Height { get; set; } = 28f;
    public float? FontSize { get; set; }
    public FormigaColor? FontColor { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public float Opacity { get; set; } = 1f;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<bool>? OnChanged { get; set; }
}

/// <summary>
/// Controle de caixa de seleção (CheckBox) com alternância de estado booleano e evento <see cref="OnChanged"/>.
/// </summary>
public sealed class FormigaCheckBox : FormigaView
{
    private string _text = "CheckBox";
    private bool _isChecked;
    private float? _fontSize;
    private FormigaColor? _fontColor;
    private FormigaColor? _accentColor;

    public override bool CanFocus => true;

    public string Text
    {
        get => _text;
        set { if (_text == value) return; _text = value ?? string.Empty; Invalidate(); }
    }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked == value) return;
            _isChecked = value;
            Invalidate();
            OnChanged?.Invoke(_isChecked);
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

    public FormigaColor? AccentColor
    {
        get => _accentColor;
        set { _accentColor = value; Invalidate(); }
    }

    /// <summary>Evento disparado sempre que o estado marcado/desmarcado muda.</summary>
    public event Action<bool>? OnChanged;

    public FormigaCheckBox(CheckBoxOptions? options = null)
    {
        if (options is null)
            return;

        _text = options.Text;
        _isChecked = options.IsChecked;
        _fontSize = options.FontSize;
        _fontColor = options.FontColor;
        _accentColor = options.AccentColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.OnChanged is not null)
            OnChanged += options.OnChanged;
    }

    /// <summary>Alterna o estado atual entre marcado e desmarcado.</summary>
    public void Toggle() => IsChecked = !IsChecked;

    public override void Dispose()
    {
        OnChanged = null;
        base.Dispose();
    }
}
