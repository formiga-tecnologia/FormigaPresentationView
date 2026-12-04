using System.Runtime.InteropServices;
using System.Text;
using SDL3;

namespace FormigaPresentationView.APIFormiga.Platform;

/// <summary>
/// Metadados e utilitários de leitura para um arquivo selecionado pelo navegador do sistema
/// ou arrastado do computador (Drag and Drop) para a aplicação.
/// </summary>
public sealed class FormigaFileInfo
{
    public string FullPath { get; }
    public string FileName { get; }
    public string Extension { get; }
    public string Directory { get; }
    public bool Exists { get; }
    public long SizeBytes { get; }

    public FormigaFileInfo(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        FullPath = fullPath;
        FileName = Path.GetFileName(fullPath);
        Extension = Path.GetExtension(fullPath).ToLowerInvariant();
        Directory = Path.GetDirectoryName(fullPath) ?? string.Empty;

        try
        {
            if (File.Exists(fullPath))
            {
                Exists = true;
                SizeBytes = new FileInfo(fullPath).Length;
            }
        }
        catch
        {
            Exists = false;
            SizeBytes = 0;
        }
    }

    /// <summary>Lê todo o conteúdo textual do arquivo (UTF-8 por padrão).</summary>
    public string ReadAllText(Encoding? encoding = null) =>
        File.ReadAllText(FullPath, encoding ?? Encoding.UTF8);

    /// <summary>Lê todos os bytes do arquivo.</summary>
    public byte[] ReadAllBytes() =>
        File.ReadAllBytes(FullPath);

    /// <summary>Retorna o tamanho formatado de forma legível (ex.: "2,4 KB").</summary>
    public string FormattedSize => FormatBytes(SizeBytes);

    public static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024d:0.#} KB";
        return $"{bytes / (1024d * 1024d):0.##} MB";
    }
}

/// <summary>
/// Filtro de extensão exibido nos diálogos nativos de Abrir / Salvar arquivo.
/// Exemplo: <c>new FileDialogFilter("Arquivos de Texto", "txt;md")</c>.
/// </summary>
public sealed class FileDialogFilter
{
    /// <summary>Rótulo legível exibido ao usuário (ex.: "Arquivos de Texto (*.txt)").</summary>
    public string Name { get; set; } = "Todos os arquivos";

    /// <summary>Extensões separadas por ponto e vírgula, sem ponto (ex.: "txt;md" ou "*").</summary>
    public string Pattern { get; set; } = "*";

    public FileDialogFilter()
    {
    }

    public FileDialogFilter(string name, string pattern)
    {
        Name = string.IsNullOrWhiteSpace(name) ? "Arquivos" : name;
        Pattern = NormalizePattern(pattern);
    }

    internal static string NormalizePattern(string? pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return "*";

        string trimmed = pattern.Trim();
        if (trimmed == "*" || trimmed == "*.*")
            return "*";

        string[] parts = trimmed.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var clean = new List<string>(parts.Length);
        foreach (string part in parts)
        {
            string p = part.TrimStart('*').TrimStart('.');
            if (!string.IsNullOrWhiteSpace(p))
                clean.Add(p);
        }

        return clean.Count > 0 ? string.Join(';', clean) : "*";
    }
}

/// <summary>Opções de abertura do navegador de arquivos do sistema (Abrir arquivo).</summary>
public sealed class OpenFileDialogOptions
{
    public string? DefaultDirectory { get; set; }
    public bool AllowMultiple { get; set; }
    public List<FileDialogFilter> Filters { get; set; } =
    [
        new FileDialogFilter("Arquivos de Texto (*.txt)", "txt;md;log;csv"),
        new FileDialogFilter("Todos os arquivos", "*")
    ];
}

/// <summary>Opções de exportação/salvamento via navegador de arquivos do sistema (Salvar arquivo).</summary>
public sealed class SaveFileDialogOptions
{
    /// <summary>Pasta inicial opcional para abrir o navegador de arquivos.</summary>
    public string? DefaultDirectory { get; set; }

    /// <summary>Nome sugerido para o arquivo salvo (ex.: "documento.txt").</summary>
    public string DefaultFileName { get; set; } = "documento.txt";

    /// <summary>Extensão garantida automaticamente caso o usuário não informe extensão (padrão: ".txt").</summary>
    public string? DefaultExtension { get; set; } = ".txt";

    /// <summary>Filtros de extensão exibidos no diálogo nativo de salvar.</summary>
    public List<FileDialogFilter> Filters { get; set; } =
    [
        new FileDialogFilter("Arquivo de Texto (*.txt)", "txt"),
        new FileDialogFilter("Todos os arquivos", "*")
    ];

    /// <summary>Retorna o caminho inicial sugerido combinando pasta padrão e nome do arquivo.</summary>
    public string? ResolveDefaultLocation()
    {
        if (!string.IsNullOrWhiteSpace(DefaultDirectory))
        {
            return string.IsNullOrWhiteSpace(DefaultFileName)
                ? DefaultDirectory
                : Path.Combine(DefaultDirectory, DefaultFileName);
        }

        return string.IsNullOrWhiteSpace(DefaultFileName) ? null : DefaultFileName;
    }

    /// <summary>Aplica a extensão padrão (ex.: ".txt") caso o caminho escolhido não tenha extensão.</summary>
    public string EnsureExtension(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(DefaultExtension))
            return path;

        string ext = DefaultExtension.StartsWith('.') ? DefaultExtension : "." + DefaultExtension;
        if (!Path.HasExtension(path))
            return path + ext;

        return path;
    }
}

/// <summary>Resultado de um diálogo nativo de seleção ou salvamento de arquivos.</summary>
public sealed class FileDialogResult
{
    public bool Cancelled { get; init; }
    public string? ErrorMessage { get; init; }
    public int SelectedFilterIndex { get; init; } = -1;
    public IReadOnlyList<FormigaFileInfo> Files { get; init; } = Array.Empty<FormigaFileInfo>();

    public FormigaFileInfo? FirstFile => Files.Count > 0 ? Files[0] : null;
    public string? FirstPath => FirstFile?.FullPath;
    public bool Success => !Cancelled && string.IsNullOrEmpty(ErrorMessage) && Files.Count > 0;

    public static FileDialogResult FromPaths(IEnumerable<string> paths, int filterIndex = -1)
    {
        List<FormigaFileInfo> files = paths
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => new FormigaFileInfo(p))
            .ToList();

        return new FileDialogResult
        {
            Cancelled = files.Count == 0,
            SelectedFilterIndex = filterIndex,
            Files = files
        };
    }

    public static FileDialogResult CreateCancelled() => new() { Cancelled = true };

    public static FileDialogResult CreateError(string message) => new()
    {
        Cancelled = false,
        ErrorMessage = message
    };
}

/// <summary>Resultado da exportação/gravação de um arquivo em disco.</summary>
public sealed class FileExportResult
{
    public bool Success { get; init; }
    public bool Cancelled { get; init; }
    public string? FilePath { get; init; }
    public long BytesWritten { get; init; }
    public string? ErrorMessage { get; init; }
}

/// <summary>
/// Abstração multiplataforma para abrir os navegadores nativos de arquivos do sistema
/// (Abrir arquivo / Salvar arquivo) via SDL3 ou implementação mock em testes.
/// </summary>
public interface IFileDialogService
{
    void ShowOpenFileDialog(
        IntPtr nativeWindowHandle,
        OpenFileDialogOptions options,
        Action<FileDialogResult> onCompleted);

    void ShowSaveFileDialog(
        IntPtr nativeWindowHandle,
        SaveFileDialogOptions options,
        Action<FileDialogResult> onCompleted);
}

/// <summary>
/// Implementação multiplataforma (Windows, Linux e macOS) dos diálogos nativos
/// de Abrir e Salvar arquivos utilizando SDL3 (<c>SDL.ShowOpenFileDialog</c> / <c>SDL.ShowSaveFileDialog</c>).
/// </summary>
public sealed class SdlFileDialogService : IFileDialogService
{
    private readonly Action<Action>? _dispatchToMainThread;
    private readonly object _sync = new();
    private readonly HashSet<PendingDialogState> _pending = new();

    private sealed class PendingDialogState
    {
        public SDL.DialogFileFilter[]? Filters { get; set; }
        public SDL.DialogFileCallback? Callback { get; set; }

        public void ReleaseFilters()
        {
            if (Filters is null) return;
            foreach (SDL.DialogFileFilter filter in Filters)
                filter.Dispose();
            Filters = null;
        }
    }

    public SdlFileDialogService(Action<Action>? dispatchToMainThread = null)
    {
        _dispatchToMainThread = dispatchToMainThread;
    }

    public void ShowOpenFileDialog(
        IntPtr nativeWindowHandle,
        OpenFileDialogOptions options,
        Action<FileDialogResult> onCompleted)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(onCompleted);

        var state = new PendingDialogState
        {
            Filters = BuildSdlFilters(options.Filters)
        };

        state.Callback = (_, filelist, filterIdx) =>
        {
            FileDialogResult result = ParseFileList(filelist, filterIdx);
            CompleteDialog(state, result, onCompleted);
        };

        lock (_sync)
            _pending.Add(state);

        try
        {
            SDL.ShowOpenFileDialog(
                state.Callback,
                IntPtr.Zero,
                nativeWindowHandle,
                state.Filters,
                state.Filters?.Length ?? 0,
                options.DefaultDirectory,
                options.AllowMultiple);
        }
        catch (Exception ex)
        {
            CompleteDialog(state, FileDialogResult.CreateError(ex.Message), onCompleted);
        }
    }

    public void ShowSaveFileDialog(
        IntPtr nativeWindowHandle,
        SaveFileDialogOptions options,
        Action<FileDialogResult> onCompleted)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(onCompleted);

        var state = new PendingDialogState
        {
            Filters = BuildSdlFilters(options.Filters)
        };

        state.Callback = (_, filelist, filterIdx) =>
        {
            FileDialogResult result = ParseFileList(filelist, filterIdx);
            if (result.Success && result.FirstPath is not null)
            {
                string finalPath = options.EnsureExtension(result.FirstPath);
                result = FileDialogResult.FromPaths([finalPath], filterIdx);
            }

            CompleteDialog(state, result, onCompleted);
        };

        lock (_sync)
            _pending.Add(state);

        try
        {
            SDL.ShowSaveFileDialog(
                state.Callback,
                IntPtr.Zero,
                nativeWindowHandle,
                state.Filters,
                state.Filters?.Length ?? 0,
                options.ResolveDefaultLocation());
        }
        catch (Exception ex)
        {
            CompleteDialog(state, FileDialogResult.CreateError(ex.Message), onCompleted);
        }
    }

    private void CompleteDialog(PendingDialogState state, FileDialogResult result, Action<FileDialogResult> onCompleted)
    {
        lock (_sync)
            _pending.Remove(state);

        state.ReleaseFilters();
        state.Callback = null;

        if (_dispatchToMainThread is not null)
            _dispatchToMainThread(() => onCompleted(result));
        else
            onCompleted(result);
    }

    private static SDL.DialogFileFilter[]? BuildSdlFilters(List<FileDialogFilter>? filters)
    {
        if (filters is null || filters.Count == 0)
            return null;

        var sdlFilters = new SDL.DialogFileFilter[filters.Count];
        for (int i = 0; i < filters.Count; i++)
        {
            FileDialogFilter f = filters[i];
            sdlFilters[i] = new SDL.DialogFileFilter(
                string.IsNullOrWhiteSpace(f.Name) ? "Arquivos" : f.Name,
                FileDialogFilter.NormalizePattern(f.Pattern));
        }

        return sdlFilters;
    }

    private static FileDialogResult ParseFileList(IntPtr filelist, int filterIndex)
    {
        if (filelist == IntPtr.Zero)
        {
            string err = SDL.GetError();
            return FileDialogResult.CreateError(string.IsNullOrWhiteSpace(err) ? "Erro ao abrir diálogo de arquivos." : err);
        }

        var paths = new List<string>();
        int offset = 0;
        while (true)
        {
            IntPtr strPtr = Marshal.ReadIntPtr(filelist, offset * IntPtr.Size);
            if (strPtr == IntPtr.Zero)
                break;

            string? path = Marshal.PtrToStringUTF8(strPtr);
            if (!string.IsNullOrWhiteSpace(path))
                paths.Add(path);

            offset++;
        }

        if (paths.Count == 0)
            return FileDialogResult.CreateCancelled();

        return FileDialogResult.FromPaths(paths, filterIndex);
    }

    /// <summary>Escreve texto UTF-8 em disco de forma segura, garantindo a extensão informada.</summary>
    public static FileExportResult WriteTextToFile(string path, string content, string? defaultExtension = ".txt", Encoding? encoding = null)
    {
        if (string.IsNullOrWhiteSpace(path))
            return new FileExportResult { Success = false, ErrorMessage = "Caminho de destino inválido." };

        try
        {
            string finalPath = path;
            if (!string.IsNullOrWhiteSpace(defaultExtension))
            {
                string ext = defaultExtension.StartsWith('.') ? defaultExtension : "." + defaultExtension;
                if (!Path.HasExtension(finalPath))
                    finalPath += ext;
            }

            string? dir = Path.GetDirectoryName(finalPath);
            if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            Encoding enc = encoding ?? new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            byte[] bytes = enc.GetBytes(content ?? string.Empty);
            File.WriteAllBytes(finalPath, bytes);

            return new FileExportResult
            {
                Success = true,
                FilePath = finalPath,
                BytesWritten = bytes.Length
            };
        }
        catch (Exception ex)
        {
            return new FileExportResult
            {
                Success = false,
                FilePath = path,
                ErrorMessage = ex.Message
            };
        }
    }

    /// <summary>Escreve bytes brutos em disco de forma segura.</summary>
    public static FileExportResult WriteBytesToFile(string path, byte[] data, string? defaultExtension = null)
    {
        if (string.IsNullOrWhiteSpace(path))
            return new FileExportResult { Success = false, ErrorMessage = "Caminho de destino inválido." };

        try
        {
            string finalPath = path;
            if (!string.IsNullOrWhiteSpace(defaultExtension))
            {
                string ext = defaultExtension.StartsWith('.') ? defaultExtension : "." + defaultExtension;
                if (!Path.HasExtension(finalPath))
                    finalPath += ext;
            }

            string? dir = Path.GetDirectoryName(finalPath);
            if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            byte[] payload = data ?? Array.Empty<byte>();
            File.WriteAllBytes(finalPath, payload);

            return new FileExportResult
            {
                Success = true,
                FilePath = finalPath,
                BytesWritten = payload.Length
            };
        }
        catch (Exception ex)
        {
            return new FileExportResult
            {
                Success = false,
                FilePath = path,
                ErrorMessage = ex.Message
            };
        }
    }
}
