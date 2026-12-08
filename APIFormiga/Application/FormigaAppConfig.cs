using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Application;

/// <summary>
/// Configurações iniciais da aplicação Formiga (ex.: DevMode, ocultamento do console e tema inicial).
/// </summary>
public sealed class FormigaAppConfig
{
    /// <summary>
    /// Ativa o Modo Desenvolvimento: realce azul ao passar o mouse nos componentes,
    /// reposicionamento por clique-e-arraste e janela externa "DevMode" com coordenadas ao vivo.
    /// Padrão: <c>false</c>.
    /// </summary>
    public bool DevMode { get; set; }

    /// <summary>
    /// Oculta o console visualmente ao iniciar a aplicação para exibir somente a interface criada.
    /// Padrão: <c>true</c>.
    /// </summary>
    public bool HideConsoleOnStart { get; set; } = true;

    /// <summary>
    /// Oculta a barra de título padrão do sistema operacional nas janelas nativas (Windows, Linux e macOS),
    /// exibindo os botões Minimizar, Maximizar/Restaurar e Fechar integrados ao final da barra de menu superior
    /// (<c>FormigaMenuBar</c>) com suporte a arrastar a janela clicando e arrastando pela barra de menu.
    /// Padrão: <c>false</c>.
    /// </summary>
    public bool HideStandartMenu { get; set; }

    /// <summary>Tema inicial opcional.</summary>
    public ThemePreset? InitialTheme { get; set; }
}
