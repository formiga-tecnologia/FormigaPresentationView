using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.app.Event;
using FormigaPresentationView.app.Page;

namespace FormigaPresentationView;

/// <summary>
/// Configurações iniciais e ponto de entrada do aplicativo de amostra.
/// Demonstra a criação da tela principal com "Hello World", o botão "Say HI"
/// e a janela secundária "Hello User" com botão "OK" que fecha a tela.
/// </summary>
public sealed class App
{
    private readonly FormigaAPI _api;

    public App()
    {
        _api = new FormigaAPI();
    }

    /// <summary>
    /// Configura o tema inicial, registra a página principal e inicia o ciclo da aplicação.
    /// </summary>
    public void Run()
    {
        using (_api)
        {
            // Define o visual inicial (opções prontas: MacOsMojaveLight, MacOsMojaveDark, WindowsVistaAero)
            _api.ThemeApp(ThemePreset.MacOsMojaveLight);

            // O console é ocultado automaticamente por padrão pela API ao iniciar.
            // Caso queira exibir o console para depuração, basta chamar: _api.ShowConsole();

            // Instancia controladores de eventos e monta a janela principal
            var events = new GreetingEvents(_api);
            MainPage.Create(_api, events);

            // Inicia o loop de janelas, eventos e renderização multiplataforma
            _api.StartApp();
        }
    }
}
