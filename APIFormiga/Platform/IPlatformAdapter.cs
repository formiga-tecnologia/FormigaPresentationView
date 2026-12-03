namespace FormigaPresentationView.APIFormiga.Platform;

/// <summary>
/// Abstração multiplataforma para operações específicas de sistema operacional
/// (Windows, Linux e macOS) sem modificar configurações do sistema do usuário.
/// </summary>
public interface IPlatformAdapter
{
    /// <summary>Nome amigável do sistema operacional atual.</summary>
    string PlatformName { get; }

    /// <summary>Fonte padrão recomendada para o sistema operacional atual.</summary>
    string DefaultFontFamily { get; }

    /// <summary>Indica se o console está atualmente visível (quando suportado).</summary>
    bool IsConsoleVisible { get; }

    /// <summary>Oculta a janela de console associada ao processo, quando suportado pelo SO.</summary>
    void HideConsole();

    /// <summary>Exibe novamente a janela de console associada ao processo, quando suportado pelo SO.</summary>
    void ShowConsole();
}
