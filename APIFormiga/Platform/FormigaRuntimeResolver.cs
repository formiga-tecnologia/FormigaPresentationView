using System.Collections.Concurrent;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace FormigaPresentationView.APIFormiga.Platform;

/// <summary>
/// Resolve automaticamente dependências gerenciadas (<c>SDL3-CS</c>, <c>SkiaSharp</c>) e bibliotecas nativas
/// (<c>SDL3</c>, <c>libSkiaSharp</c>) quando <c>FormigaPresentationView.dll</c> é importada diretamente
/// em um novo projeto sem configuração manual de pacotes ou cópia de arquivos nativos.
/// </summary>
internal static class FormigaRuntimeResolver
{
    private const string ManagedResourcePrefix = "FormigaBundle.managed.";
    private const string NativeResourcePrefix = "FormigaBundle.native.";

    private static readonly HashSet<string> ManagedDependencyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "SDL3-CS",
        "SkiaSharp"
    };

    private static readonly ConcurrentDictionary<Assembly, byte> RegisteredNativeResolvers = new();
    private static readonly object ExtractionLock = new();
    private static int _initialized;

    /// <summary>Indica se esta cópia da DLL contém dependências embutidas para uso standalone.</summary>
    internal static bool HasEmbeddedDependencies
    {
        get
        {
            Assembly asm = typeof(FormigaRuntimeResolver).Assembly;
            foreach (string name in asm.GetManifestResourceNames())
            {
                if (name.StartsWith(ManagedResourcePrefix, StringComparison.Ordinal) ||
                    name.StartsWith(NativeResourcePrefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }

#pragma warning disable CA2255 // Intencional: inicializa o resolver automaticamente ao carregar a DLL em projetos consumidores
    [ModuleInitializer]
    internal static void Initialize()
#pragma warning restore CA2255
    {
        if (Interlocked.Exchange(ref _initialized, 1) != 0)
            return;

        AssemblyLoadContext.Default.Resolving += ResolveManagedAssembly;
        AssemblyLoadContext.Default.ResolvingUnmanagedDll += ResolveUnmanagedDll;
        AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoaded;

        // Caso SDL3-CS ou SkiaSharp já estejam carregados antes da inicialização do módulo,
        // registra também o resolver nativo neles de forma segura.
        foreach (Assembly loaded in AppDomain.CurrentDomain.GetAssemblies())
        {
            TryAttachNativeResolver(loaded);
        }
    }

    private static void OnAssemblyLoaded(object? sender, AssemblyLoadEventArgs args)
    {
        TryAttachNativeResolver(args.LoadedAssembly);
    }

    private static void TryAttachNativeResolver(Assembly? assembly)
    {
        if (assembly is null)
            return;

        string? simpleName = assembly.GetName().Name;
        if (string.IsNullOrEmpty(simpleName) || !ManagedDependencyNames.Contains(simpleName))
            return;

        if (!RegisteredNativeResolvers.TryAdd(assembly, 0))
            return;

        try
        {
            NativeLibrary.SetDllImportResolver(assembly, ResolveNativeLibrary);
        }
        catch (InvalidOperationException)
        {
            // Outro resolver já foi registrado para este assembly; mantém o existente.
        }
    }

    private static Assembly? ResolveManagedAssembly(AssemblyLoadContext alc, AssemblyName assemblyName)
    {
        string? name = assemblyName.Name;
        if (string.IsNullOrEmpty(name) || !ManagedDependencyNames.Contains(name))
            return null;

        string fileName = name + ".dll";

        // 1. Procura ao lado do executável ou ao lado da própria FormigaPresentationView.dll
        foreach (string probeDir in GetProbeDirectories())
        {
            string candidate = Path.Combine(probeDir, fileName);
            if (File.Exists(candidate))
            {
                Assembly loaded = alc.LoadFromAssemblyPath(candidate);
                TryAttachNativeResolver(loaded);
                return loaded;
            }
        }

        // 2. Procura recurso embutido comprimido (modo DLL standalone)
        string resourceName = $"{ManagedResourcePrefix}{fileName}.gz";
        string? extractedPath = ExtractEmbeddedResource(resourceName, Path.Combine("managed", fileName));
        if (extractedPath is not null && File.Exists(extractedPath))
        {
            Assembly loaded = alc.LoadFromAssemblyPath(extractedPath);
            TryAttachNativeResolver(loaded);
            return loaded;
        }

        return null;
    }

    private static IntPtr ResolveUnmanagedDll(Assembly requestingAssembly, string unmanagedDllName)
    {
        return ResolveNativeLibrary(unmanagedDllName, requestingAssembly, null);
    }

    private static IntPtr ResolveNativeLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (!TryMapNativeLibrary(libraryName, out string nativeFileName))
            return IntPtr.Zero;

        string[] rids = GetCandidateRuntimeIdentifiers();

        // 1. Procura nos diretórios locais (AppContext.BaseDirectory e diretório da DLL) e em runtimes/<rid>/native/
        foreach (string probeDir in GetProbeDirectories())
        {
            string directPath = Path.Combine(probeDir, nativeFileName);
            if (File.Exists(directPath) && NativeLibrary.TryLoad(directPath, out IntPtr directHandle))
                return directHandle;

            foreach (string rid in rids)
            {
                string runtimePath = Path.Combine(probeDir, "runtimes", rid, "native", nativeFileName);
                if (File.Exists(runtimePath) && NativeLibrary.TryLoad(runtimePath, out IntPtr runtimeHandle))
                    return runtimeHandle;
            }
        }

        // 2. Procura recurso embutido comprimido (modo DLL standalone)
        foreach (string rid in rids)
        {
            string resourceName = $"{NativeResourcePrefix}{rid}.{nativeFileName}.gz";
            string? extractedPath = ExtractEmbeddedResource(resourceName, Path.Combine("native", rid, nativeFileName));
            if (extractedPath is not null && File.Exists(extractedPath) && NativeLibrary.TryLoad(extractedPath, out IntPtr embeddedHandle))
                return embeddedHandle;
        }

        // 3. Deixa o runtime .NET usar sua resolução padrão (deps.json / PATH / cache NuGet)
        return IntPtr.Zero;
    }

    internal static bool TryMapNativeLibrary(string libraryName, out string nativeFileName)
    {
        string normalized = Path.GetFileName(libraryName.Trim());
        if (string.IsNullOrEmpty(normalized))
        {
            nativeFileName = string.Empty;
            return false;
        }

        bool isSdl =
            normalized.Equals("SDL3", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("SDL3.dll", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("libSDL3", StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith("libSDL3.so", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("libSDL3.dylib", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("libSDL3.0.dylib", StringComparison.OrdinalIgnoreCase);

        if (isSdl)
        {
            if (OperatingSystem.IsWindows())
                nativeFileName = "SDL3.dll";
            else if (OperatingSystem.IsMacOS())
                nativeFileName = "libSDL3.dylib";
            else
                nativeFileName = "libSDL3.so";
            return true;
        }

        bool isSkia =
            normalized.Equals("libSkiaSharp", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("libSkiaSharp.dll", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("libSkiaSharp.so", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("libSkiaSharp.dylib", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("SkiaSharp", StringComparison.OrdinalIgnoreCase);

        if (isSkia)
        {
            if (OperatingSystem.IsWindows())
                nativeFileName = "libSkiaSharp.dll";
            else if (OperatingSystem.IsMacOS())
                nativeFileName = "libSkiaSharp.dylib";
            else
                nativeFileName = "libSkiaSharp.so";
            return true;
        }

        nativeFileName = string.Empty;
        return false;
    }

    internal static string[] GetCandidateRuntimeIdentifiers()
    {
        Architecture arch = RuntimeInformation.ProcessArchitecture;

        if (OperatingSystem.IsWindows())
        {
            return arch switch
            {
                Architecture.X64 => ["win-x64"],
                Architecture.Arm64 => ["win-arm64"],
                Architecture.X86 => ["win-x86"],
                _ => ["win-x64"]
            };
        }

        if (OperatingSystem.IsMacOS())
        {
            return arch switch
            {
                Architecture.Arm64 => ["osx-arm64", "osx"],
                Architecture.X64 => ["osx-x64", "osx"],
                _ => ["osx"]
            };
        }

        return arch switch
        {
            Architecture.Arm64 => ["linux-arm64", "linux-musl-arm64"],
            Architecture.X64 => ["linux-x64", "linux-musl-x64"],
            Architecture.Arm => ["linux-arm", "linux-musl-arm"],
            Architecture.X86 => ["linux-x86"],
            _ => ["linux-x64"]
        };
    }

    private static IEnumerable<string> GetProbeDirectories()
    {
        string? baseDir = AppContext.BaseDirectory;
        string? assemblyLocation = typeof(FormigaRuntimeResolver).Assembly.Location;
        string? assemblyDir = string.IsNullOrEmpty(assemblyLocation) ? null : Path.GetDirectoryName(assemblyLocation);

        if (!string.IsNullOrEmpty(baseDir))
            yield return baseDir;

        if (!string.IsNullOrEmpty(assemblyDir) &&
            !string.Equals(assemblyDir, baseDir, StringComparison.OrdinalIgnoreCase))
        {
            yield return assemblyDir;
        }
    }

    private static string? ExtractEmbeddedResource(string resourceName, string relativeTargetPath)
    {
        Assembly asm = typeof(FormigaRuntimeResolver).Assembly;
        using Stream? resourceStream = asm.GetManifestResourceStream(resourceName);
        if (resourceStream is null)
            return null;

        string targetPath = Path.Combine(GetExtractionRootDirectory(asm), relativeTargetPath);
        if (File.Exists(targetPath) && new FileInfo(targetPath).Length > 0)
            return targetPath;

        lock (ExtractionLock)
        {
            if (File.Exists(targetPath) && new FileInfo(targetPath).Length > 0)
                return targetPath;

            string? dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string tempPath = $"{targetPath}.{Environment.ProcessId}.{Guid.NewGuid():N}.tmp";
            try
            {
                using (var gzip = new GZipStream(resourceStream, CompressionMode.Decompress))
                using (var output = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    gzip.CopyTo(output);
                }

                try
                {
                    File.Move(tempPath, targetPath, overwrite: false);
                }
                catch (IOException) when (File.Exists(targetPath) && new FileInfo(targetPath).Length > 0)
                {
                    // Outro processo extraiu o mesmo arquivo simultaneamente.
                }
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { /* ignora limpeza concorrente */ }
                }
            }
        }

        return targetPath;
    }

    private static string GetExtractionRootDirectory(Assembly asm)
    {
        string moduleStamp = asm.ManifestModule.ModuleVersionId.ToString("N");
        string baseCacheDir;

        if (OperatingSystem.IsWindows())
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            baseCacheDir = string.IsNullOrWhiteSpace(localAppData)
                ? Path.GetTempPath()
                : localAppData;
        }
        else
        {
            string? xdgCache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
            if (!string.IsNullOrWhiteSpace(xdgCache))
            {
                baseCacheDir = xdgCache;
            }
            else
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                baseCacheDir = string.IsNullOrWhiteSpace(home)
                    ? Path.GetTempPath()
                    : Path.Combine(home, ".cache");
            }
        }

        return Path.Combine(baseCacheDir, "FormigaPresentationView", "runtime", moduleStamp);
    }
}
