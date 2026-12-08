using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.app.Event;

/// <summary>
/// Controlador de eventos da <c>ControlPage</c>, demonstrando interações em tempo real
/// de menus, barra de ferramentas, controles de formulário, imagens, overflow e menu de contexto.
/// </summary>
public sealed class ControlEvents
{
    private static readonly ThemePreset[] Presets =
    [
        ThemePreset.MacOsMojaveLight,
        ThemePreset.WindowsVistaAero,
        ThemePreset.MacOsMojaveDark
    ];

    private static readonly ImageScaleMode[] ScaleModes =
    [
        ImageScaleMode.Contain,
        ImageScaleMode.Cover,
        ImageScaleMode.Stretch,
        ImageScaleMode.None
    ];

    private readonly FormigaAPI _api;
    private int _themeIndex;
    private int _scaleModeIndex;

    public FormigaText? StatusText { get; set; }
    public FormigaTextBox? NameTextBox { get; set; }
    public FormigaInput? FreeTextInput { get; set; }
    public FormigaInput? NumericInput { get; set; }
    public FormigaInput? DateInput { get; set; }
    public FormigaInput? PasswordInput { get; set; }
    public FormigaRichBox? RichBox { get; set; }
    public FormigaSlider? Slider { get; set; }
    public FormigaComboBox? ComboBox { get; set; }
    public FormigaCheckBox? NotifyCheckBox { get; set; }
    public FormigaCheckBox? AutoThemeCheckBox { get; set; }
    public FormigaRadioButton? RadioSmall { get; set; }
    public FormigaRadioButton? RadioMedium { get; set; }
    public FormigaRadioButton? RadioLarge { get; set; }
    public FormigaImage? PngImage { get; set; }
    public FormigaImage? JpegImage { get; set; }
    public FormigaText? ImageSizeLabel { get; set; }

    public ControlEvents(FormigaAPI api)
    {
        _api = api;
    }

    public void SetStatus(string message)
    {
        if (StatusText is not null && !StatusText.IsDisposed)
            StatusText.Text = message;
    }

    public void ApplyTheme(ThemePreset preset)
    {
        _api.ThemeApp(preset);
        _themeIndex = Array.IndexOf(Presets, preset);
        if (_themeIndex < 0) _themeIndex = 0;
        SetStatus($"Tema aplicado: {_api.Application.ThemeManager.CurrentTheme.Name}");
    }

    public void CycleTheme()
    {
        _themeIndex = (_themeIndex + 1) % Presets.Length;
        ApplyTheme(Presets[_themeIndex]);
    }

    public void FillSampleValues()
    {
        if (NameTextBox is not null) NameTextBox.Value = "Maria Formiga";
        if (FreeTextInput is not null) FreeTextInput.Value = "Interface Multiplataforma";
        if (NumericInput is not null) NumericInput.Value = "2026";
        if (DateInput is not null) DateInput.Value = "04/12/2026";
        if (PasswordInput is not null) PasswordInput.Value = "Formiga#2026";
        if (Slider is not null) Slider.Value = 8f;
        if (ComboBox is not null && ComboBox.Items.Count > 1) ComboBox.SelectIndex(1);
        if (NotifyCheckBox is not null) NotifyCheckBox.IsChecked = true;
        if (AutoThemeCheckBox is not null) AutoThemeCheckBox.IsChecked = true;
        if (RadioLarge is not null) RadioLarge.Select();
        if (RichBox is not null)
        {
            RichBox.Text = "Campo prolongado preenchido com exemplo.\n" +
                           "Suporta múltiplas linhas, edição pelo teclado (Enter, Backspace, setas) " +
                           "e rolagem vertical automática quando o conteúdo cresce.";
        }

        SetStatus("Dados de exemplo preenchidos em todos os controles.");
    }

    public void ResetAllFields()
    {
        if (NameTextBox is not null) NameTextBox.Value = string.Empty;
        if (FreeTextInput is not null) FreeTextInput.Value = string.Empty;
        if (NumericInput is not null) NumericInput.Value = "0";
        if (DateInput is not null) DateInput.Value = string.Empty;
        if (PasswordInput is not null) PasswordInput.Value = string.Empty;
        if (RichBox is not null) RichBox.Text = string.Empty;
        if (Slider is not null) Slider.Value = 1f;
        if (ComboBox is not null) ComboBox.SelectedIndex = -1;
        if (NotifyCheckBox is not null) NotifyCheckBox.IsChecked = false;
        if (AutoThemeCheckBox is not null) AutoThemeCheckBox.IsChecked = false;
        if (RadioSmall is not null) RadioSmall.Select();

        SetStatus("Todos os campos foram redefinidos.");
    }

    public void ResizeImages(float deltaW, float deltaH)
    {
        if (PngImage is not null && !PngImage.IsDisposed)
        {
            float baseW = PngImage.Bounds.Width > 0f ? PngImage.Bounds.Width : PngImage.Layout.Width;
            float baseH = PngImage.Bounds.Height > 0f ? PngImage.Bounds.Height : PngImage.Layout.Height;
            float nextW = Math.Clamp(baseW + deltaW, 70f, 360f);
            float nextH = Math.Clamp(baseH + deltaH, 70f, 300f);
            PngImage.Layout.XPercent = null;
            PngImage.Layout.X = 0f;
            PngImage.SetSize(nextW, nextH);
        }

        if (JpegImage is not null && !JpegImage.IsDisposed)
        {
            float baseW = JpegImage.Bounds.Width > 0f ? JpegImage.Bounds.Width : JpegImage.Layout.Width;
            float baseH = JpegImage.Bounds.Height > 0f ? JpegImage.Bounds.Height : JpegImage.Layout.Height;
            float nextW = Math.Clamp(baseW + deltaW, 100f, 520f);
            float nextH = Math.Clamp(baseH + deltaH, 70f, 300f);
            JpegImage.Layout.XPercent = null;
            if (PngImage is not null && !PngImage.IsDisposed)
                JpegImage.Layout.X = PngImage.Layout.Width + 14f;
            JpegImage.SetSize(nextW, nextH);
        }

        if (PngImage?.OwnerPage is not null)
            _api.Application.WindowManager.RecalculateLayout(PngImage.OwnerPage);

        UpdateImageSizeLabel();
        SetStatus($"Dimensões das imagens atualizadas: PNG {PngImage?.Bounds.Width:0}×{PngImage?.Bounds.Height:0} | JPEG {JpegImage?.Bounds.Width:0}×{JpegImage?.Bounds.Height:0}");
    }

    public void CycleImageScaleMode()
    {
        _scaleModeIndex = (_scaleModeIndex + 1) % ScaleModes.Length;
        ImageScaleMode mode = ScaleModes[_scaleModeIndex];
        SetImageScaleMode(mode);
    }

    public void SetImageScaleMode(ImageScaleMode mode)
    {
        if (PngImage is not null) PngImage.ScaleMode = mode;
        if (JpegImage is not null) JpegImage.ScaleMode = mode;
        UpdateImageSizeLabel();
        SetStatus($"Modo de escala das imagens alterado para: {mode}");
    }

    public void RotateJpeg(float deltaDegrees)
    {
        if (JpegImage is null) return;
        JpegImage.RotationDegrees = (JpegImage.RotationDegrees + deltaDegrees) % 360f;
        SetStatus($"Rotação da imagem JPEG: {JpegImage.RotationDegrees:0}°");
    }

    public void ShowSummary()
    {
        string radio = RadioSmall?.IsChecked == true ? RadioSmall.Text
            : RadioMedium?.IsChecked == true ? RadioMedium.Text
            : RadioLarge?.IsChecked == true ? RadioLarge.Text
            : "Nenhum";

        SetStatus($"Resumo → Nome: \"{NameTextBox?.Value}\" | Slider: {Slider?.IntValue}/10 | Radio: {radio} | Combo: {ComboBox?.SelectedItem ?? "(vazio)"}");
    }

    public void ClosePage(FormigaPage page)
    {
        _api.DeletePage(page);
    }

    public void UpdateImageSizeLabel()
    {
        if (ImageSizeLabel is not null && !ImageSizeLabel.IsDisposed && PngImage is not null && JpegImage is not null)
        {
            float pngW = PngImage.Bounds.Width > 0f ? PngImage.Bounds.Width : PngImage.Layout.Width;
            float pngH = PngImage.Bounds.Height > 0f ? PngImage.Bounds.Height : PngImage.Layout.Height;
            float jpgW = JpegImage.Bounds.Width > 0f ? JpegImage.Bounds.Width : JpegImage.Layout.Width;
            float jpgH = JpegImage.Bounds.Height > 0f ? JpegImage.Bounds.Height : JpegImage.Layout.Height;

            ImageSizeLabel.Text =
                $"PNG: {pngW:0}×{pngH:0}  |  JPEG: {jpgW:0}×{jpgH:0}  |  Escala: {JpegImage.ScaleMode}";
        }
    }
}
