using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Opções de criação de um RadioButton via API <c>CreateRadioButton</c>.</summary>
public sealed class RadioButtonOptions
{
    public string Text { get; set; } = "Opção";
    public string GroupName { get; set; } = "default";
    public bool IsChecked { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 190f;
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
/// Controle de botão de opção exclusiva (RadioButton).
/// Ao ser selecionado, desmarca automaticamente outros RadioButtons com o mesmo <see cref="GroupName"/>.
/// </summary>
public sealed class FormigaRadioButton : FormigaView
{
    private string _text = "Opção";
    private string _groupName = "default";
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

    /// <summary>Nome do grupo de exclusão mútua.</summary>
    public string GroupName
    {
        get => _groupName;
        set { _groupName = string.IsNullOrWhiteSpace(value) ? "default" : value; Invalidate(); }
    }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked == value) return;
            if (value)
                UncheckSiblings();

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

    /// <summary>Evento disparado quando o estado selecionado deste RadioButton muda.</summary>
    public event Action<bool>? OnChanged;

    public FormigaRadioButton(RadioButtonOptions? options = null)
    {
        if (options is null)
            return;

        _text = options.Text;
        _groupName = string.IsNullOrWhiteSpace(options.GroupName) ? "default" : options.GroupName;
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

    /// <summary>Seleciona este RadioButton e desmarca os demais do mesmo grupo.</summary>
    public void Select()
    {
        if (_isChecked)
            return;
        IsChecked = true;
    }

    internal void SetCheckedSilent(bool value)
    {
        if (_isChecked == value) return;
        _isChecked = value;
        Invalidate();
        OnChanged?.Invoke(_isChecked);
    }

    private void UncheckSiblings()
    {
        IEnumerable<FormigaView>? siblings = ParentPanel is not null
            ? ParentPanel.Children
            : OwnerPage?.Views;

        if (siblings is null)
            return;

        foreach (FormigaView view in siblings)
        {
            if (view is FormigaRadioButton other
                && !ReferenceEquals(other, this)
                && string.Equals(other.GroupName, _groupName, StringComparison.OrdinalIgnoreCase)
                && other.IsChecked)
            {
                other.SetCheckedSilent(false);
            }
        }
    }

    public override void Dispose()
    {
        OnChanged = null;
        base.Dispose();
    }
}
