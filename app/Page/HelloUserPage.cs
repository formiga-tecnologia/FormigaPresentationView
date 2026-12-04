using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Tela secundária exibida ao clicar em "Say HI".
/// Abre por padrão dentro da janela principal (Outside = false), contendo o texto "Hello User"
/// e o botão "OK" que encerra esta tela ao ser clicado.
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
            DimParentBackdrop = true,
            Resize = false

        });

        //api.CreateText(dialog, new TextOptions
        //{
        //    Text = "Mais um texto",
        //    Y = -10f,
        //    Width = 280f,
        //    Height = 40f,
        //    FontSize = 10f,
        //    Bold = true,
        //    TextAlignment = TextAlignment.Center,
        //    HorizontalAlignment = HorizontalAlignment.Center,
        //    VerticalAlignment = VerticalAlignment.Center
        //});

        api.CreateText(dialog, new TextOptions
        {
            Text = "Hello User",
            Y = -22f,
            Width = 280f,
            Height = 40f,
            FontSize = 24f,
            Bold = true,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        api.CreateButton(dialog, new ButtonOptions
        {
            Text = "OK",
            Y = 38f,
            Width = 120f,
            Height = 38f,
            FontSize = 15f,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () => onOkClicked(dialog)
        });




        return dialog;
    }
}
