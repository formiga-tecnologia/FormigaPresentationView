using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

// Exemplo mínimo de um novo projeto utilizando apenas a DLL FormigaPresentationView.dll.
FormigaAPI.Run(api =>
{
    FormigaPage mainPage = api.CreatePage(new PageOptions
    {
        Title = "Novo Projeto com FormigaPresentationView.dll",
        Width = 760,
        Height = 460
    });

    api.CreatePanel(mainPage, new PanelOptions
    {
        Width = 540,
        Height = 250,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    });

    api.CreateText(mainPage, new TextOptions
    {
        Text = "Projeto rodando via FormigaPresentationView.dll!",
        Y = -55,
        Width = 500,
        Height = 40,
        FontSize = 22,
        Bold = true,
        TextAlignment = TextAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    });

    string modo = FormigaAPI.IsStandaloneBundle
        ? "Modo ativo: DLL Standalone (arquivo único com dependências embutidas)"
        : "Modo ativo: Biblioteca modular (ProjectReference / NuGet)";

    api.CreateText(mainPage, new TextOptions
    {
        Text = modo,
        Y = -12,
        Width = 500,
        Height = 28,
        FontSize = 14,
        TextAlignment = TextAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    });

    api.CreateButton(mainPage, new ButtonOptions
    {
        Text = "Abrir Janela Secundária",
        Y = 48,
        Width = 220,
        Height = 42,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        OnClick = () =>
        {
            FormigaPage modal = api.CreatePage(new PageOptions
            {
                Title = "Janela Secundária",
                Width = 340,
                Height = 190,
                Parent = mainPage,
                Outside = false
            });

            api.CreateText(modal, new TextOptions
            {
                Text = "Tudo funcionando a partir da DLL!",
                Y = -24,
                Width = 300,
                Height = 32,
                FontSize = 16,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            api.CreateButton(modal, new ButtonOptions
            {
                Text = "Fechar",
                Y = 34,
                Width = 110,
                Height = 36,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                OnClick = () => api.DeletePage(modal)
            });
        }
    });
}, new FormigaAppConfig
{
    InitialTheme = ThemePreset.MacOsMojaveLight,
    HideConsoleOnStart = true
});
