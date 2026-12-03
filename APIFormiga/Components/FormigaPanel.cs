using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>
/// Painel decorativo (card/superfície translúcida) para agrupar visualmente elementos em tela.
/// </summary>
public sealed class FormigaPanel : FormigaView
{
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private float? _cornerRadius;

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

    public float? CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; Invalidate(); }
    }

    public FormigaPanel(float x = 0, float y = 0, float width = 260, float height = 160)
    {
        Layout.X = x;
        Layout.Y = y;
        Layout.Width = width;
        Layout.Height = height;
    }
}
