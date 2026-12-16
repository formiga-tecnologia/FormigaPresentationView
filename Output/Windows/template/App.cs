using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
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
            InitialTheme = ThemePreset.Glass
        });

        api.ShowSplashScreen(new SplashScreenOptions
        {
            Title = "FormigaProject",
            Subtitle = "Carregando aplicativo (Windows)...",
            VersionText = "v1.2.0",
            DurationSeconds = 1.6f,
            AutoAdvance = true,
            AutoCloseOnComplete = true
        });

        MainPage.Create(api);
        api.StartApp();
    }
}