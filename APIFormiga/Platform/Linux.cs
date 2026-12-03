namespace FormigaPresentationView.APIFormiga.Platform;

/// <summary>
/// Adaptador específico para Linux.
/// Mantém comportamento seguro sem alterar configurações do sistema operacional.
/// </summary>
public sealed class LinuxPlatform : IPlatformAdapter
{
    public string PlatformName => "Linux";
    public string DefaultFontFamily => "DejaVu Sans";
    public bool IsConsoleVisible { get; private set; } = true;

    public void HideConsole()
    {
        // Em Linux, o terminal é controlado pelo emulador pai; não alteramos processos externos.
        IsConsoleVisible = false;
    }

    public void ShowConsole()
    {
        IsConsoleVisible = true;
    }
}
