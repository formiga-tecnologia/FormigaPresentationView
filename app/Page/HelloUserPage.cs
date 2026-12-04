using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Tela secundária exibida ao clicar em "Say HI".
/// Abre por padrão dentro da janela principal (Outside = false), contendo o texto "Hello User"
/// e o botão "OK" com layout totalmente proporcional ao tamanho atual da janela.
/// </summary>
public static class HelloUserPage
{
    public static FormigaPage Create(FormigaAPI api, FormigaPage parentPage, Action<FormigaPage> onOkClicked)
    {
        FormigaPage dialog = api.CreatePage(new PageOptions
        {
            Title = "Saudação",
            Width = 340,
            Height = 200,
            Parent = parentPage,
            Outside = false, // Janela secundária interna (movida apenas dentro da janela principal)
            Resize = true,
            DimParentBackdrop = true
        });

        FormigaText title = api.CreateText(dialog, new TextOptions
        {
            Text = "Hello User",
            Width = 280f,
            Height = 40f,
            FontSize = 24f,
            Bold = true,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16f)
        });
        title.Layout.WidthPercent = 0.88f;
        title.Layout.HeightPercent = 0.28f;
        title.Layout.YPercent = -0.15f;
        title.Layout.MinWidth = 160f;
        title.Layout.MinHeight = 32f;

        FormigaButton okButton = api.CreateButton(dialog, new ButtonOptions
        {
            Text = "OK",
            Width = 120f,
            Height = 38f,
            FontSize = 15f,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16f),
            OnClick = () => onOkClicked(dialog)
        });
        okButton.Layout.WidthPercent = 0.40f;
        okButton.Layout.HeightPercent = 0.24f;
        okButton.Layout.YPercent = 0.19f;
        okButton.Layout.MinWidth = 96f;
        okButton.Layout.MaxWidth = 280f;
        okButton.Layout.MinHeight = 34f;
        okButton.Layout.MaxHeight = 62f;

        void ApplyResponsiveTypography(FormigaPage p)
        {
            title.FontSize = Math.Clamp(MathF.Min(p.Width * 0.072f, p.Height * 0.12f), 18f, 44f);
            okButton.FontSize = Math.Clamp(MathF.Min(p.Width * 0.042f, p.Height * 0.075f), 13f, 22f);
        }

        dialog.LayoutRecalculated += ApplyResponsiveTypography;
        api.Application.WindowManager.RecalculateLayout(dialog);
        ApplyResponsiveTypography(dialog);

        return dialog;
    }
}
