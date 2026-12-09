using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.ThemeManager;

/// <summary>
/// Cor RGBA multiplataforma com conversões diretas para SkiaSharp e hexadecimal.
/// </summary>
public readonly record struct FormigaColor(byte R, byte G, byte B, byte A = 255)
{
    public SKColor ToSKColor() => new(R, G, B, A);

    public FormigaColor WithAlpha(byte alpha) => new(R, G, B, alpha);

    public static FormigaColor FromHex(string hex)
    {
        string clean = hex.Trim().TrimStart('#');
        if (clean.Length == 6)
        {
            byte r = Convert.ToByte(clean.Substring(0, 2), 16);
            byte g = Convert.ToByte(clean.Substring(2, 2), 16);
            byte b = Convert.ToByte(clean.Substring(4, 2), 16);
            return new FormigaColor(r, g, b, 255);
        }

        if (clean.Length == 8)
        {
            byte a = Convert.ToByte(clean.Substring(0, 2), 16);
            byte r = Convert.ToByte(clean.Substring(2, 2), 16);
            byte g = Convert.ToByte(clean.Substring(4, 2), 16);
            byte b = Convert.ToByte(clean.Substring(6, 2), 16);
            return new FormigaColor(r, g, b, a);
        }

        throw new ArgumentException($"Formato de cor hexadecimal inválido: '{hex}'. Use #RRGGBB ou #AARRGGBB.", nameof(hex));
    }

    public static FormigaColor Lerp(FormigaColor from, FormigaColor to, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new FormigaColor(
            (byte)Math.Clamp(from.R + (to.R - from.R) * t, 0, 255),
            (byte)Math.Clamp(from.G + (to.G - from.G) * t, 0, 255),
            (byte)Math.Clamp(from.B + (to.B - from.B) * t, 0, 255),
            (byte)Math.Clamp(from.A + (to.A - from.A) * t, 0, 255));
    }

    public static FormigaColor Transparent => new(0, 0, 0, 0);
    public static FormigaColor White => new(255, 255, 255, 255);
    public static FormigaColor Black => new(0, 0, 0, 255);
}

/// <summary>Estilo visual da barra de título e controles das janelas internas.</summary>
public enum WindowChromeStyle
{
    /// <summary>Estilo minimalista (controles circulares à esquerda e título centralizado).</summary>
    Minimal,
    /// <summary>Estilo clássico vítreo (reflexo brilhante e controles retangulares à direita).</summary>
    Classic
}

/// <summary>Temas integrados prontos para uso.</summary>
public enum ThemePreset
{
    /// <summary>Tema claro moderno com superfície limpa.</summary>
    Light,
    /// <summary>Tema escuro moderno de alto contraste suave.</summary>
    Dark,
    /// <summary>Tema vítreo translúcido com brilho suave.</summary>
    Glass
}

/// <summary>Configuração de sombra projetada.</summary>
public sealed class ShadowStyle
{
    public float OffsetX { get; set; }
    public float OffsetY { get; set; } = 8f;
    public float BlurRadius { get; set; } = 18f;
    public FormigaColor Color { get; set; } = new(0, 0, 0, 75);
}

/// <summary>Configuração tipográfica.</summary>
public sealed class TypographyStyle
{
    public string FontFamily { get; set; } = "Segoe UI";
    public float BodyFontSize { get; set; } = 15f;
    public float TitleFontSize { get; set; } = 24f;
    public float WindowTitleFontSize { get; set; } = 13.5f;
    public bool Bold { get; set; }
}

/// <summary>
/// Sobrescrita de estilo por componente ou janela (usado com ThemeView).
/// Propriedades nulas herdam automaticamente do tema global (ThemeApp).
/// </summary>
public sealed class ViewStyle
{
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BackgroundGradientEnd { get; set; }
    public FormigaColor? HoverBackgroundColor { get; set; }
    public FormigaColor? PressedBackgroundColor { get; set; }
    public FormigaColor? ForegroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? FocusRingColor { get; set; }
    public float? BorderWidth { get; set; }
    public float? CornerRadius { get; set; }
    public float? Opacity { get; set; }
    public float? FontSize { get; set; }
    public string? FontFamily { get; set; }
    public bool? FontBold { get; set; }
    public ShadowStyle? Shadow { get; set; }
    public bool? GlossyHighlight { get; set; }
}
