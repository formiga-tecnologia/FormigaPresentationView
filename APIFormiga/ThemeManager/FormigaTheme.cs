namespace FormigaPresentationView.APIFormiga.ThemeManager;

/// <summary>
/// Tema completo da aplicação contendo paleta de cores, tipografia,
/// cantos arredondados, sombras, transparências e animações.
/// </summary>
public sealed class FormigaTheme
{
    public string Name { get; set; } = "macOS Mojave Light";
    public bool IsDark { get; set; }
    public WindowChromeStyle ChromeStyle { get; set; } = WindowChromeStyle.MacOsMojave;

    // Cores da janela principal / superfície
    public FormigaColor WindowBackgroundStart { get; set; } = FormigaColor.FromHex("#F4F6FA");
    public FormigaColor WindowBackgroundEnd { get; set; } = FormigaColor.FromHex("#E6EBF3");
    public FormigaColor SurfaceColor { get; set; } = new(255, 255, 255, 232);
    public FormigaColor SurfaceBorderColor { get; set; } = new(190, 200, 215, 200);

    // Barra de título das janelas internas (MDI)
    public FormigaColor TitleBarStart { get; set; } = FormigaColor.FromHex("#ECEEF2");
    public FormigaColor TitleBarEnd { get; set; } = FormigaColor.FromHex("#D9DCE2");
    public FormigaColor TitleBarTextColor { get; set; } = FormigaColor.FromHex("#2C313A");
    public float TitleBarHeight { get; set; } = 34f;

    // Cores de texto e destaque
    public FormigaColor TextColor { get; set; } = FormigaColor.FromHex("#1D222B");
    public FormigaColor MutedTextColor { get; set; } = FormigaColor.FromHex("#5C6678");
    public FormigaColor AccentColor { get; set; } = FormigaColor.FromHex("#0A84FF");
    public FormigaColor FocusRingColor { get; set; } = new(10, 132, 255, 160);

    // Estilo padrão de botões
    public FormigaColor ButtonBackgroundStart { get; set; } = FormigaColor.FromHex("#2A92FF");
    public FormigaColor ButtonBackgroundEnd { get; set; } = FormigaColor.FromHex("#006CE0");
    public FormigaColor ButtonHoverColor { get; set; } = FormigaColor.FromHex("#45A2FF");
    public FormigaColor ButtonPressedColor { get; set; } = FormigaColor.FromHex("#0055B8");
    public FormigaColor ButtonTextColor { get; set; } = FormigaColor.White;
    public FormigaColor ButtonBorderColor { get; set; } = new(0, 90, 195, 220);

    // Efeitos visuais
    public float WindowCornerRadius { get; set; } = 12f;
    public float ControlCornerRadius { get; set; } = 8f;
    public bool EnableGlossyHighlight { get; set; } = true;
    public float AnimationDurationSeconds { get; set; } = 0.22f;
    public FormigaColor ModalBackdropColor { get; set; } = new(15, 23, 42, 65);

    public ShadowStyle WindowShadow { get; set; } = new()
    {
        OffsetX = 0f,
        OffsetY = 12f,
        BlurRadius = 26f,
        Color = new(0, 0, 0, 85)
    };

    public ShadowStyle ControlShadow { get; set; } = new()
    {
        OffsetX = 0f,
        OffsetY = 3f,
        BlurRadius = 8f,
        Color = new(0, 0, 0, 45)
    };

    public TypographyStyle Typography { get; set; } = new();

    /// <summary>Cria um tema pré-configurado inspirado no macOS Mojave ou Windows Vista Aero.</summary>
    public static FormigaTheme FromPreset(ThemePreset preset, string? defaultFontFamily = null)
    {
        string font = string.IsNullOrWhiteSpace(defaultFontFamily) ? "Segoe UI" : defaultFontFamily;

        return preset switch
        {
            ThemePreset.MacOsMojaveDark => new FormigaTheme
            {
                Name = "macOS Mojave Dark",
                IsDark = true,
                ChromeStyle = WindowChromeStyle.MacOsMojave,
                WindowBackgroundStart = FormigaColor.FromHex("#2B2D31"),
                WindowBackgroundEnd = FormigaColor.FromHex("#1E1F23"),
                SurfaceColor = new(44, 46, 52, 238),
                SurfaceBorderColor = new(92, 96, 108, 190),
                TitleBarStart = FormigaColor.FromHex("#3D4046"),
                TitleBarEnd = FormigaColor.FromHex("#31343A"),
                TitleBarTextColor = FormigaColor.FromHex("#EAECEF"),
                TextColor = FormigaColor.FromHex("#F2F4F8"),
                MutedTextColor = FormigaColor.FromHex("#A5ADBC"),
                AccentColor = FormigaColor.FromHex("#0A84FF"),
                FocusRingColor = new(10, 132, 255, 190),
                ButtonBackgroundStart = FormigaColor.FromHex("#2490FF"),
                ButtonBackgroundEnd = FormigaColor.FromHex("#006AE6"),
                ButtonHoverColor = FormigaColor.FromHex("#45A3FF"),
                ButtonPressedColor = FormigaColor.FromHex("#0052BA"),
                ButtonTextColor = FormigaColor.White,
                ButtonBorderColor = new(80, 165, 255, 140),
                WindowCornerRadius = 12f,
                ControlCornerRadius = 8f,
                EnableGlossyHighlight = false,
                ModalBackdropColor = new(0, 0, 0, 110),
                WindowShadow = new ShadowStyle { OffsetY = 14f, BlurRadius = 30f, Color = new(0, 0, 0, 150) },
                ControlShadow = new ShadowStyle { OffsetY = 3f, BlurRadius = 8f, Color = new(0, 0, 0, 90) },
                Typography = new TypographyStyle { FontFamily = font }
            },

            ThemePreset.WindowsVistaAero => new FormigaTheme
            {
                Name = "Windows Vista Aero",
                IsDark = false,
                ChromeStyle = WindowChromeStyle.WindowsVistaAero,
                WindowBackgroundStart = FormigaColor.FromHex("#DCECF9"),
                WindowBackgroundEnd = FormigaColor.FromHex("#B8D5EE"),
                SurfaceColor = new(242, 248, 254, 235),
                SurfaceBorderColor = new(74, 128, 178, 220),
                TitleBarStart = new(156, 206, 245, 235),
                TitleBarEnd = new(96, 158, 212, 235),
                TitleBarTextColor = FormigaColor.FromHex("#0B2540"),
                TitleBarHeight = 32f,
                TextColor = FormigaColor.FromHex("#0F2438"),
                MutedTextColor = FormigaColor.FromHex("#3B5978"),
                AccentColor = FormigaColor.FromHex("#1D84D8"),
                FocusRingColor = new(52, 168, 255, 200),
                ButtonBackgroundStart = FormigaColor.FromHex("#EEF7FF"),
                ButtonBackgroundEnd = FormigaColor.FromHex("#BEDCF5"),
                ButtonHoverColor = FormigaColor.FromHex("#D4EEFF"),
                ButtonPressedColor = FormigaColor.FromHex("#95C6EC"),
                ButtonTextColor = FormigaColor.FromHex("#0A2540"),
                ButtonBorderColor = FormigaColor.FromHex("#3C7FB1"),
                WindowCornerRadius = 9f,
                ControlCornerRadius = 5f,
                EnableGlossyHighlight = true,
                ModalBackdropColor = new(18, 42, 70, 75),
                WindowShadow = new ShadowStyle { OffsetY = 10f, BlurRadius = 24f, Color = new(10, 35, 65, 115) },
                ControlShadow = new ShadowStyle { OffsetY = 2f, BlurRadius = 6f, Color = new(15, 50, 90, 60) },
                Typography = new TypographyStyle { FontFamily = font }
            },

            _ => new FormigaTheme
            {
                Name = "macOS Mojave Light",
                IsDark = false,
                ChromeStyle = WindowChromeStyle.MacOsMojave,
                Typography = new TypographyStyle { FontFamily = font }
            }
        };
    }
}
