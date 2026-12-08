using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaProject.app.Page;

namespace FormigaProject;

/// <summary>
/// Ponto de configuracao principal do aplicativo Formiga (Windows).
/// </summary>
public sealed class App
{
    public void Run()
    {
        using var api = new FormigaAPI(new FormigaAppConfig
        {
            DevMode = false,
            HideConsoleOnStart = true,
            InitialTheme = ThemePreset.WindowsVistaAero
        });

        MainPage.Create(api);
        api.StartApp();
    }
}