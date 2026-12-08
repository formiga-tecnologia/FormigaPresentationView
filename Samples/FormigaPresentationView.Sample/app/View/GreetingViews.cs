using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.app.View;

/// <summary>
/// Componentes visuais reutilizáveis do aplicativo de amostra.
/// Centraliza a criação estilizada e responsiva de cartões, títulos e botões.
/// </summary>
public static class GreetingViews
{
    private static readonly Thickness MainContentMargin = new(28f, 86f, 28f, 62f);

    public static FormigaPanel CreateCenterCard(FormigaAPI api, FormigaPage page, float widthPercent = 0.88f, float heightPercent = 0.84f)
    {
        FormigaPanel card = api.CreatePanel(
            page,
            width: 440f,
            height: 250f,
            horizontalAlignment: HorizontalAlignment.Center,
            verticalAlignment: VerticalAlignment.Center);

        card.Layout.Margin = MainContentMargin;
        card.Layout.WidthPercent = widthPercent;
        card.Layout.HeightPercent = heightPercent;
        card.Layout.MinWidth = 260f;
        card.Layout.MinHeight = 160f;
        api.Application.WindowManager.RecalculateLayout(page);
        return card;
    }

    public static FormigaText CreateTitleText(FormigaAPI api, FormigaPage page, string text, float yPercent = -0.15f)
    {
        FormigaText title = api.CreateText(page, new TextOptions
        {
            Text = text,
            Width = 380f,
            Height = 46f,
            FontSize = 30f,
            Bold = true,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = MainContentMargin
        });

        title.Layout.WidthPercent = 0.80f;
        title.Layout.HeightPercent = 0.16f;
        title.Layout.YPercent = yPercent;
        title.Layout.MinWidth = 200f;
        title.Layout.MinHeight = 36f;
        api.Application.WindowManager.RecalculateLayout(page);
        return title;
    }

    public static FormigaText CreateSubtitleText(FormigaAPI api, FormigaPage page, string text, float yPercent = 0.0f)
    {
        FormigaText subtitle = api.CreateText(page, new TextOptions
        {
            Text = text,
            Width = 380f,
            Height = 28f,
            FontSize = 14f,
            FontColor = api.Application.ThemeManager.CurrentTheme.MutedTextColor,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = MainContentMargin
        });

        subtitle.Layout.WidthPercent = 0.78f;
        subtitle.Layout.HeightPercent = 0.12f;
        subtitle.Layout.YPercent = yPercent;
        subtitle.Layout.MinWidth = 200f;
        subtitle.Layout.MinHeight = 24f;
        api.Application.WindowManager.RecalculateLayout(page);
        return subtitle;
    }

    public static FormigaButton CreatePrimaryButton(
        FormigaAPI api,
        FormigaPage page,
        string text,
        Action onClick,
        float yPercent = 0.16f)
    {
        FormigaButton button = api.CreateButton(page, new ButtonOptions
        {
            Text = text,
            Width = 160f,
            Height = 42f,
            FontSize = 15f,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = MainContentMargin,
            OnClick = onClick
        });

        button.Layout.WidthPercent = 0.28f;
        button.Layout.HeightPercent = 0.13f;
        button.Layout.YPercent = yPercent;
        button.Layout.MinWidth = 130f;
        button.Layout.MaxWidth = 360f;
        button.Layout.MinHeight = 38f;
        button.Layout.MaxHeight = 68f;
        api.Application.WindowManager.RecalculateLayout(page);
        return button;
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

        button.Layout.WidthPercent = 0.28f;
        button.Layout.MinWidth = 190f;
        button.Layout.MaxWidth = 300f;

        api.ThemeView(button, new ViewStyle
        {
            BackgroundColor = new FormigaColor(120, 130, 148, 210),
            HoverBackgroundColor = new FormigaColor(100, 112, 132, 235),
            PressedBackgroundColor = new FormigaColor(80, 90, 108, 245),
            ForegroundColor = FormigaColor.White,
            BorderColor = new FormigaColor(255, 255, 255, 80),
            CornerRadius = 16f
        });

        api.Application.WindowManager.RecalculateLayout(page);
        return button;
    }
}
