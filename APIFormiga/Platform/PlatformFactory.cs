namespace FormigaPresentationView.APIFormiga.Platform;

/// <summary>
/// Fábrica que seleciona automaticamente o adaptador de plataforma adequado em tempo de execução.
/// </summary>
public static class PlatformFactory
{
    /// <summary>Cria o adaptador correspondente ao sistema operacional atual.</summary>
    public static IPlatformAdapter CreateCurrent()
    {
        if (OperatingSystem.IsWindows())
            return new WinPlatform();

        if (OperatingSystem.IsMacOS())
            return new MacOsPlatform();

        return new LinuxPlatform();
    }
}
