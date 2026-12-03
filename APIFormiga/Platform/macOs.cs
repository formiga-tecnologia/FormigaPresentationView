namespace FormigaPresentationView.APIFormiga.Platform;

/// <summary>
/// Adaptador específico para macOS.
/// Mantém comportamento seguro sem alterar configurações do sistema operacional.
/// </summary>
public sealed class MacOsPlatform : IPlatformAdapter
{
    public string PlatformName => "macOS";
    public string DefaultFontFamily => "Helvetica Neue";
    public bool IsConsoleVisible { get; private set; } = true;

    public void HideConsole()
    {
        // Em macOS, o terminal é gerenciado externamente pelo Terminal.app/iTerm; mantemos no-op seguro.
        IsConsoleVisible = false;
    }

    public void ShowConsole()
    {
        IsConsoleVisible = true;
    }
}
