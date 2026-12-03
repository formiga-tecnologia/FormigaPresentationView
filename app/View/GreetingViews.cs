using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.app.View;

/// <summary>
/// Componentes visuais reutilizáveis do aplicativo de amostra.
/// Centraliza a criação estilizada de cartões, títulos e botões.
/// </summary>
public static class GreetingViews
{
    public static FormigaPanel CreateCenterCard(FormigaAPI api, FormigaPage page, float width = 440f, float height = 250f)
    {
        return api.CreatePanel(
            page,
            width: width,
            height: height,
            horizontalAlignment: HorizontalAlignment.Center,
            verticalAlignment: VerticalAlignment.Center);
    }

    public static FormigaText CreateTitleText(FormigaAPI api, FormigaPage page, string text, float offsetY = -48f)
    {
        return api.CreateText(page, new TextOptions
        {
            Text = text,
            Y = offsetY,
            Width = 380f,
            Height = 46f,
            FontSize = 30f,
            Bold = true,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
    }

    public static FormigaText CreateSubtitleText(FormigaAPI api, FormigaPage page, string text, float offsetY = -6f)
    {
        return api.CreateText(page, new TextOptions
        {
            Text = text,
            Y = offsetY,
            Width = 380f,
            Height = 28f,
            FontSize = 14f,
            FontColor = api.Application.ThemeManager.CurrentTheme.MutedTextColor,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
    }

    public static FormigaButton CreatePrimaryButton(
        FormigaAPI api,
        FormigaPage page,
        string text,
        Action onClick,
        float offsetY = 52f,
        float width = 160f,
        float height = 42f)
    {
        return api.CreateButton(page, new ButtonOptions
        {
            Text = text,
            Y = offsetY,
            Width = width,
            Height = height,
            FontSize = 15f,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = onClick
        });
    }

    public static FormigaButton CreateThemeSwitchButton(
        FormigaAPI api,
        FormigaPage page,
        string initialLabel,
        Action onClick)
    {
        FormigaButton button = api.CreateButton(page, new ButtonOptions
        {
            Text = initialLabel,
            X = 0,
            Y = 0,
            Width = 220f,
            Height = 32f,
            FontSize = 12.5f,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 18f, 16f),
            OnClick = onClick
        });

        api.ThemeView(button, new ViewStyle
        {
            BackgroundColor = new FormigaColor(120, 130, 148, 210),
            HoverBackgroundColor = new FormigaColor(100, 112, 132, 235),
            PressedBackgroundColor = new FormigaColor(80, 90, 108, 245),
            ForegroundColor = FormigaColor.White,
            BorderColor = new FormigaColor(255, 255, 255, 80),
            CornerRadius = 16f
        });

        return button;
    }
}
