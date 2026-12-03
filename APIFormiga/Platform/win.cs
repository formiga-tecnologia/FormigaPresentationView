using System.Runtime.InteropServices;

namespace FormigaPresentationView.APIFormiga.Platform;

/// <summary>
/// Adaptador específico para Windows.
/// Gerencia visibilidade da janela de console do próprio processo de forma segura,
/// suportando tanto o host clássico (conhost) quanto o Windows Terminal (Windows 11).
/// </summary>
public sealed class WinPlatform : IPlatformAdapter
{
    private const int SwHide = 0;
    private const int SwShow = 5;

    private bool _hidSharedConsole;

    public string PlatformName => "Windows";
    public string DefaultFontFamily => "Segoe UI";
    public bool IsConsoleVisible { get; private set; } = true;

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeConsole();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetConsoleProcessList(uint[] lpdwProcessList, uint dwProcessCount);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    public void HideConsole()
    {
        if (!OperatingSystem.IsWindows())
            return;

        IntPtr handle = GetConsoleWindow();
        if (handle == IntPtr.Zero)
        {
            IsConsoleVisible = false;
            return;
        }

        // Oculta a janela do console imediatamente
        ShowWindow(handle, SwHide);

        // Se o console pertence exclusivamente a este executável (ex.: duplo clique no .exe),
        // desconecta o console para que também feche no Windows Terminal (Windows 11)
        uint[] processList = new uint[4];
        uint attachedCount = GetConsoleProcessList(processList, (uint)processList.Length);

        if (attachedCount <= 1)
        {
            FreeConsole();
            _hidSharedConsole = false;
        }
        else
        {
            _hidSharedConsole = true;
        }

        IsConsoleVisible = false;
    }

    public void ShowConsole()
    {
        if (!OperatingSystem.IsWindows())
            return;

        IntPtr handle = GetConsoleWindow();
        if (handle == IntPtr.Zero)
        {
            if (AllocConsole())
            {
                handle = GetConsoleWindow();
                RebindStandardStreams();
            }
        }

        if (handle != IntPtr.Zero)
        {
            ShowWindow(handle, SwShow);
            _hidSharedConsole = false;
            IsConsoleVisible = true;
        }
    }

    /// <summary>
    /// Restaura um console compartilhado (ex.: terminal aberto pelo desenvolvedor via dotnet run)
    /// ao encerrar a aplicação, evitando que o terminal pai fique oculto após fechar o app.
    /// </summary>
    internal void RestoreSharedConsoleIfNeeded()
    {
        if (!OperatingSystem.IsWindows() || !_hidSharedConsole)
            return;

        IntPtr handle = GetConsoleWindow();
        if (handle != IntPtr.Zero)
        {
            ShowWindow(handle, SwShow);
            IsConsoleVisible = true;
        }

        _hidSharedConsole = false;
    }

    private static void RebindStandardStreams()
    {
        try
        {
            var stdout = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
            var stderr = new StreamWriter(Console.OpenStandardError()) { AutoFlush = true };
            Console.SetOut(stdout);
            Console.SetError(stderr);
        }
        catch
        {
            // Mantém execução segura caso o redirecionamento não esteja disponível
        }
    }
}
