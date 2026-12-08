using System.Diagnostics;
using System.Reflection;
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Platform;
using Xunit;

namespace FormigaPresentationView.Tests;

public sealed class DllPackagingTests
{
    [Fact]
    public void LibraryAssembly_IsClassLibrary_AndContainsOnlyApiFormigaModules()
    {
        Assembly libraryAssembly = typeof(FormigaAPI).Assembly;

        Assert.Equal("FormigaPresentationView", libraryAssembly.GetName().Name);
        Assert.Null(libraryAssembly.EntryPoint);

        HashSet<string?> namespaces = libraryAssembly
            .GetTypes()
            .Select(t => t.Namespace)
            .ToHashSet();

        string[] expectedNamespaces =
        [
            "FormigaPresentationView.APIFormiga.Application",
            "FormigaPresentationView.APIFormiga.Components",
            "FormigaPresentationView.APIFormiga.DevTools",
            "FormigaPresentationView.APIFormiga.Events",
            "FormigaPresentationView.APIFormiga.InputManager",
            "FormigaPresentationView.APIFormiga.Layout",
            "FormigaPresentationView.APIFormiga.Platform",
            "FormigaPresentationView.APIFormiga.Rendering",
            "FormigaPresentationView.APIFormiga.ThemeManager",
            "FormigaPresentationView.APIFormiga.WindowManager"
        ];

        foreach (string expected in expectedNamespaces)
        {
            Assert.Contains(expected, namespaces);
        }

        // Garante que páginas/views do projeto de amostra não vazaram para dentro da DLL
        Assert.DoesNotContain(namespaces, ns => ns is not null && ns.StartsWith("FormigaPresentationView.app", StringComparison.Ordinal));
    }

    [Fact]
    public void RuntimeResolver_MapsNativeLibraryNames_AndDetectsPlatformRids()
    {
        Assert.True(FormigaRuntimeResolver.TryMapNativeLibrary("SDL3", out string sdlName));
        Assert.True(FormigaRuntimeResolver.TryMapNativeLibrary("libSkiaSharp", out string skiaName));
        Assert.False(FormigaRuntimeResolver.TryMapNativeLibrary("unknown_lib", out _));

        if (OperatingSystem.IsWindows())
        {
            Assert.Equal("SDL3.dll", sdlName);
            Assert.Equal("libSkiaSharp.dll", skiaName);
        }
        else if (OperatingSystem.IsMacOS())
        {
            Assert.Equal("libSDL3.dylib", sdlName);
            Assert.Equal("libSkiaSharp.dylib", skiaName);
        }
        else
        {
            Assert.Equal("libSDL3.so", sdlName);
            Assert.Equal("libSkiaSharp.so", skiaName);
        }

        string[] rids = FormigaRuntimeResolver.GetCandidateRuntimeIdentifiers();
        Assert.NotEmpty(rids);
    }

    [Fact]
    public void FormigaApiRun_ThrowsWhenConfigureCallbackIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => FormigaAPI.Run(null!));
    }

    [Fact]
    public void StandaloneDll_WorksInExternalProject_WithSingleDllReferenceOnly()
    {
        string repoRoot = FindRepoRoot();
        string standaloneDll = Path.Combine(repoRoot, "dist", "standalone", "FormigaPresentationView.dll");
        string? tempBundleDir = null;

        if (!File.Exists(standaloneDll))
        {
            tempBundleDir = Path.Combine(Path.GetTempPath(), $"FormigaBundleBuild_{Guid.NewGuid():N}");
            string rid = FormigaRuntimeResolver.GetCandidateRuntimeIdentifiers()[0];
            string csprojPath = Path.Combine(repoRoot, "FormigaPresentationView.csproj");
            RunDotnet(
                $"build \"{csprojPath}\" -c Release -o \"{tempBundleDir}\" -p:FormigaBundleDependencies=true -p:FormigaBundleRids={rid}",
                repoRoot);
            standaloneDll = Path.Combine(tempBundleDir, "FormigaPresentationView.dll");
        }

        Assert.True(File.Exists(standaloneDll), $"DLL standalone não encontrada em: {standaloneDll}");

        string consumerDir = Path.Combine(Path.GetTempPath(), $"FormigaDllConsumer_{Guid.NewGuid():N}");
        Directory.CreateDirectory(consumerDir);

        try
        {
            // Copia APENAS o arquivo único FormigaPresentationView.dll para o novo projeto externo
            string localLibDir = Path.Combine(consumerDir, "libs");
            Directory.CreateDirectory(localLibDir);
            string copiedDllPath = Path.Combine(localLibDir, "FormigaPresentationView.dll");
            File.Copy(standaloneDll, copiedDllPath, overwrite: true);

            string consumerCsproj = Path.Combine(consumerDir, "NovoProjetoExterno.csproj");
            File.WriteAllText(consumerCsproj, """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>Exe</OutputType>
                    <TargetFramework>net9.0</TargetFramework>
                    <ImplicitUsings>enable</ImplicitUsings>
                    <Nullable>enable</Nullable>
                  </PropertyGroup>
                  <ItemGroup>
                    <Reference Include="libs\FormigaPresentationView.dll" />
                  </ItemGroup>
                </Project>
                """);

            string consumerProgram = Path.Combine(consumerDir, "Program.cs");
            File.WriteAllText(consumerProgram, """
                using System.Reflection;
                using FormigaPresentationView.APIFormiga.Application;
                using FormigaPresentationView.APIFormiga.Components;
                using FormigaPresentationView.APIFormiga.Layout;
                using FormigaPresentationView.APIFormiga.ThemeManager;
                using FormigaPresentationView.APIFormiga.WindowManager;

                if (!FormigaAPI.IsStandaloneBundle)
                    throw new Exception("Esperado FormigaAPI.IsStandaloneBundle == true.");

                using var api = new FormigaAPI(new FormigaAppConfig
                {
                    InitialTheme = ThemePreset.WindowsVistaAero,
                    HideConsoleOnStart = false
                });

                FormigaPage page = api.CreatePage(new PageOptions
                {
                    Title = "Projeto Externo via DLL",
                    Width = 640,
                    Height = 400
                });

                FormigaPanel panel = api.CreatePanel(page, new PanelOptions
                {
                    Width = 400,
                    Height = 200,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                });

                api.CreateText(page, "Texto criado via DLL!", x: 20, y: 20, fontSize: 20, bold: true);
                api.CreateButton(page, "Botão DLL", x: 20, y: 70, width: 140, height: 38);

                // Valida SkiaSharp gerenciado + nativo (libSkiaSharp) decodificando um PNG 1x1 real
                byte[] png1x1 = Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
                FormigaImage img = api.CreateImage(page, new ImageOptions
                {
                    ImageBytes = png1x1,
                    Width = 64,
                    Height = 64
                });

                if (!img.IsLoaded)
                    throw new Exception($"Falha ao carregar imagem via SkiaSharp nativo: {img.LoadError}");

                bool skiaLoaded = img.IsLoaded;

                // Valida SDL3-CS gerenciado + nativo (SDL3) chamando SDL.GetVersion()
                Assembly sdlAsm = Assembly.Load("SDL3-CS");
                Type sdlType = sdlAsm.GetType("SDL3.SDL") ?? throw new Exception("Tipo SDL3.SDL não encontrado.");
                MethodInfo getVersion = sdlType.GetMethod("GetVersion", BindingFlags.Public | BindingFlags.Static)
                    ?? throw new Exception("Método SDL3.SDL.GetVersion não encontrado.");
                int sdlVersion = (int)(getVersion.Invoke(null, null) ?? 0);
                if (sdlVersion <= 0)
                    throw new Exception($"Versão SDL3 inválida retornada pelo nativo: {sdlVersion}");

                api.DeletePage(page);
                Console.WriteLine($"DLL_OK|STANDALONE={FormigaAPI.IsStandaloneBundle}|SKIA={skiaLoaded}|CLEANUP={!img.IsLoaded}|SDL={sdlVersion}|PANEL={panel.Name ?? "ok"}");
                """);

            string output = RunDotnet($"run --project \"{consumerCsproj}\" -c Release", consumerDir);
            Assert.Contains("DLL_OK|STANDALONE=True|SKIA=True|CLEANUP=True|SDL=", output);
        }
        finally
        {
            TryDeleteDirectory(consumerDir);
            if (tempBundleDir is not null)
                TryDeleteDirectory(tempBundleDir);
        }
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "FormigaPresentationView.sln")))
                return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Não foi possível localizar FormigaPresentationView.sln.");
    }

    private static string RunDotnet(string arguments, string workingDirectory)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        Assert.True(
            process.ExitCode == 0,
            $"Comando 'dotnet {arguments}' falhou (ExitCode={process.ExitCode}).\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");

        return stdout;
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch
        {
            // Ignora bloqueios temporários de arquivo no Windows durante limpeza de teste
        }
    }
}
