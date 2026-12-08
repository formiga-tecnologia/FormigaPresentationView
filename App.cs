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
        _api = new FormigaAPI(new FormigaAppConfig
        {
            // Defina DevMode = true para ativar o Modo Desenvolvimento:
            // realce azul ao passar o mouse, arraste de componentes e janela externa "DevMode"
            DevMode = false,
            HideConsoleOnStart = true,
            // Defina HideStandartMenu = true para ocultar a barra de título padrão do SO (Windows, Linux e macOS),
            // exibindo Minimizar, Maximizar e Fechar ao final do menu superior e permitindo arrastar a janela por ele
            HideStandartMenu = true,
            InitialTheme = ThemePreset.MacOsMojaveLight
        });
    }

    /// <summary>
    /// Configura o tema inicial, registra a página principal e inicia o ciclo da aplicação.
    /// </summary>
    public void Run()
    {
        using (_api)
        {
            // Também é possível alternar o modo desenvolvimento diretamente pela propriedade:
            // _api.DevMode = true;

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
