using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaProject.app.Page;

/// <summary>
/// Tela inicial do projeto. Edite livremente para construir sua aplicacao.
/// </summary>
public static class MainPage
{
    public static FormigaPage Create(FormigaAPI api)
    {
        FormigaPage mainPage = api.CreatePage(new PageOptions
        {
            Title = "Formiga Presentation View (Windows)",
            Width = 820,
            Height = 500
        });

        api.CreatePanel(mainPage, new PanelOptions
        {
            Width = 600,
            Height = 310,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        FormigaText title = api.CreateText(mainPage, new TextOptions
        {
            Text = "Bem-vindo ao Formiga Presentation View!",
            Y = -92,
            Width = 560,
            Height = 40,
            FontSize = 24,
            Bold = true,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        string bundleInfo = FormigaAPI.IsStandaloneBundle
            ? "Biblioteca Standalone ativa (Windows) - zero dependencias externas."
            : "Biblioteca FormigaPresentationView carregada.";

        api.CreateText(mainPage, new TextOptions
        {
            Text = bundleInfo,
            Y = -46,
            Width = 560,
            Height = 28,
            FontSize = 14,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        api.CreateButton(mainPage, new ButtonOptions
        {
            Text = "Abrir Janela Secundaria",
            Y = 12,
            Width = 230,
            Height = 42,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () => OpenSampleModal(api, mainPage)
        });

        api.CreateButton(mainPage, new ButtonOptions
        {
            Text = "Vista Aero",
            X = -170,
            Y = 82,
            Width = 150,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () =>
            {
                api.ThemeApp(ThemePreset.WindowsVistaAero);
                title.Text = "Tema ativo: Windows Vista Aero";
            }
        });

        api.CreateButton(mainPage, new ButtonOptions
        {
            Text = "Mojave Light",
            X = 0,
            Y = 82,
            Width = 150,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () =>
            {
                api.ThemeApp(ThemePreset.MacOsMojaveLight);
                title.Text = "Tema ativo: macOS Mojave Light";
            }
        });

        api.CreateButton(mainPage, new ButtonOptions
        {
            Text = "Mojave Dark",
            X = 170,
            Y = 82,
            Width = 150,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () =>
            {
                api.ThemeApp(ThemePreset.MacOsMojaveDark);
                title.Text = "Tema ativo: macOS Mojave Dark";
            }
        });

        return mainPage;
    }

    private static void OpenSampleModal(FormigaAPI api, FormigaPage parent)
    {
        FormigaPage modal = api.CreatePage(new PageOptions
        {
            Title = "Janela Secundaria",
            Width = 360,
            Height = 200,
            Parent = parent,
            Outside = false
        });

        api.CreateText(modal, new TextOptions
        {
            Text = "Seu projeto Formiga esta pronto!",
            Y = -24,
            Width = 320,
            Height = 32,
            FontSize = 16,
            Bold = true,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        api.CreateButton(modal, new ButtonOptions
        {
            Text = "OK",
            Y = 36,
            Width = 110,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () => api.DeletePage(modal)
        });
    }
}