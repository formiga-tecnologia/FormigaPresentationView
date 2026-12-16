# FormigaRuntimeResolver

- **Finalidade:** Resolvedor automático de dependências gerenciadas (`SDL3-CS`, `SkiaSharp`) e bibliotecas nativas (`SDL3`, `libSkiaSharp`) que permite importar `FormigaPresentationView.dll` diretamente em projetos consumidores (incluindo o modo DLL standalone com binários embutidos comprimidos em GZip) sem exigir configuração manual de pacotes NuGet ou cópia de arquivos nativos.
- **Namespace:** `FormigaPresentationView.APIFormiga.Platform`
- **Arquivo fonte:** `APIFormiga\Platform\FormigaRuntimeResolver.cs`
- **Visibilidade / Declaração:** `internal static class FormigaRuntimeResolver`

---

## Visão Geral

`FormigaRuntimeResolver` é uma peça fundamental da arquitetura de distribuição do **FormigaPresentationView**. Ela é ativada automaticamente pelo runtime .NET através do atributo `[ModuleInitializer]` no método `Initialize()` no instante em que o assembly `FormigaPresentationView.dll` é carregado — antes mesmo de qualquer código do usuário invocar `FormigaAPI`.

### Fluxo de Resolução de Dependências

Quando o runtime precisa carregar `SDL3-CS`, `SkiaSharp` ou suas bibliotecas nativas correspondentes (`SDL3` / `libSkiaSharp`), `FormigaRuntimeResolver` executa uma busca em camadas ordenadas:

1. **Resolução de Assemblies Gerenciados (`ResolveManagedAssembly` via `AssemblyLoadContext.Default.Resolving`):**
   - Procura `SDL3-CS.dll` ou `SkiaSharp.dll` em `AppContext.BaseDirectory` e no diretório onde `FormigaPresentationView.dll` está localizada (`GetProbeDirectories`).
   - Se não encontrar em disco, procura o recurso embutido comprimido `FormigaBundle.managed.<Nome>.dll.gz`, extrai de forma atômica e segura para concorrência (usando arquivo temporário + `File.Move` + `lock`) no cache do usuário e carrega via `alc.LoadFromAssemblyPath`.
   - Em seguida, anexa o resolver nativo ao assembly recém-carregado (`TryAttachNativeResolver`).

2. **Resolução de Bibliotecas Nativas (`ResolveNativeLibrary` via `NativeLibrary.SetDllImportResolver` e `AssemblyLoadContext.Default.ResolvingUnmanagedDll`):**
   - Mapeia o nome lógico solicitado (`SDL3`, `libSDL3.so`, `libSkiaSharp`, `SkiaSharp`, etc.) para o nome de arquivo nativo do SO atual (`TryMapNativeLibrary`).
   - Procura em `<probeDir>/<nativeFile>` e `<probeDir>/runtimes/<rid>/native/<nativeFile>` para cada RID candidato (`GetCandidateRuntimeIdentifiers`).
   - Se não encontrar, procura o recurso embutido `FormigaBundle.native.<rid>.<nativeFile>.gz`, extrai para o cache local e carrega via `NativeLibrary.TryLoad`.
   - Caso ainda não encontre, retorna `IntPtr.Zero` para permitir o fallback padrão do runtime .NET (`deps.json`, `PATH`, cache NuGet).

### Diretório de Extração em Cache

Recursos embutidos são extraídos uma única vez por versão de módulo (`asm.ManifestModule.ModuleVersionId.ToString("N")`) para:

- **Windows:** `%LOCALAPPDATA%\FormigaPresentationView\runtime\<ModuleVersionId>\` (ou `Path.GetTempPath()` como fallback).
- **Linux / macOS:** `$XDG_CACHE_HOME/FormigaPresentationView/runtime/<ModuleVersionId>/` ou `~/.cache/FormigaPresentationView/runtime/<ModuleVersionId>/`.

---

## Propriedades e Eventos

| Nome | Visibilidade | Tipo | Acesso | Descrição |
| --- | --- | --- | --- | --- |
| `HasEmbeddedDependencies` | `internal static` | `bool` | `get;` | Inspeciona os nomes dos recursos de manifesto do assembly `FormigaPresentationView` e retorna `true` se existir ao menos um recurso com prefixo `"FormigaBundle.managed."` ou `"FormigaBundle.native."`. Exposto publicamente via `FormigaAPI.IsStandaloneBundle`. |

`FormigaRuntimeResolver` não declara eventos próprios (assina `AssemblyLoadContext.Default.Resolving`, `AssemblyLoadContext.Default.ResolvingUnmanagedDll` e `AppDomain.CurrentDomain.AssemblyLoad`).

---

## Métodos

Como `FormigaRuntimeResolver` é `internal static`, todos os seus métodos acessíveis dentro do assembly (ou a assemblies amigos via `InternalsVisibleTo`, como testes) possuem visibilidade `internal static`.

### Initialize (`internal static`, `[ModuleInitializer]`)

```csharp
[ModuleInitializer]
internal static void Initialize()
```

- **Visibilidade:** `internal static` (invocado automaticamente pelo runtime CLR na carga do módulo).
- **Para que serve:** Garante inicialização idempotente e thread-safe (via `Interlocked.Exchange(ref _initialized, 1)`), registra os handlers de resolução gerenciada (`AssemblyLoadContext.Default.Resolving`), não gerenciada (`ResolvingUnmanagedDll`) e de carga de assembly (`AppDomain.CurrentDomain.AssemblyLoad`), além de anexar o `DllImportResolver` nativo a `SDL3-CS` ou `SkiaSharp` caso já tenham sido carregados previamente no `AppDomain`.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:** Não requer chamada manual; o runtime .NET o executa automaticamente antes da primeira referência a qualquer tipo de `FormigaPresentationView`.

---

### TryMapNativeLibrary (`internal static`)

```csharp
internal static bool TryMapNativeLibrary(string libraryName, out string nativeFileName)
```

- **Visibilidade:** `internal static`.
- **Para que serve:** Identifica se `libraryName` refere-se à biblioteca nativa **SDL3** (`SDL3`, `SDL3.dll`, `libSDL3`, `libSDL3.so*`, `libSDL3.dylib`, `libSDL3.0.dylib`) ou **SkiaSharp** (`libSkiaSharp`, `libSkiaSharp.dll`, `libSkiaSharp.so`, `libSkiaSharp.dylib`, `SkiaSharp`) e retorna em `nativeFileName` o nome exato esperado no sistema operacional atual:
  - **SDL3:** `SDL3.dll` (Windows), `libSDL3.dylib` (macOS), `libSDL3.so` (Linux).
  - **SkiaSharp:** `libSkiaSharp.dll` (Windows), `libSkiaSharp.dylib` (macOS), `libSkiaSharp.so` (Linux).
- **Parâmetros:**
  - `libraryName` (`string`): nome da biblioteca solicitada por um `[DllImport]` / `[LibraryImport]`.
  - `nativeFileName` (`out string`): nome do arquivo nativo mapeado (ou `string.Empty` quando não reconhecido).
- **Retorno:** `true` se `libraryName` corresponde a SDL3 ou SkiaSharp; `false` para qualquer outra biblioteca.
- **Como usar (testes internos):**

```csharp
if (FormigaRuntimeResolver.TryMapNativeLibrary("SDL3", out string nativeFile))
{
    Console.WriteLine($"Arquivo nativo esperado: {nativeFile}");
}
```

---

### GetCandidateRuntimeIdentifiers (`internal static`)

```csharp
internal static string[] GetCandidateRuntimeIdentifiers()
```

- **Visibilidade:** `internal static`.
- **Para que serve:** Retorna a lista ordenada de Runtime Identifiers (RIDs) compatíveis com o sistema operacional e a arquitetura do processo (`RuntimeInformation.ProcessArchitecture`), usada para localizar binários em `runtimes/<rid>/native/` e nos recursos embutidos:
  - **Windows:** `["win-x64"]`, `["win-arm64"]` ou `["win-x86"]` (padrão `["win-x64"]`).
  - **macOS:** `["osx-arm64", "osx"]` ou `["osx-x64", "osx"]` (padrão `["osx"]`).
  - **Linux:** `["linux-arm64", "linux-musl-arm64"]`, `["linux-x64", "linux-musl-x64"]`, `["linux-arm", "linux-musl-arm"]` ou `["linux-x86"]` (padrão `["linux-x64"]`).
- **Parâmetros:** Nenhum.
- **Retorno:** `string[]` com os RIDs candidatos em ordem de preferência.
- **Como usar (testes internos):**

```csharp
string[] rids = FormigaRuntimeResolver.GetCandidateRuntimeIdentifiers();
Console.WriteLine("RIDs candidatos: " + string.Join(", ", rids));
```

---

## Exemplo Completo

Em projetos consumidores externos, `FormigaRuntimeResolver` trabalha de forma totalmente transparente. O desenvolvedor pode consultar se está executando a partir de um pacote standalone utilizando a propriedade pública `FormigaAPI.IsStandaloneBundle` (que delega diretamente para `FormigaRuntimeResolver.HasEmbeddedDependencies`):

```csharp
using FormigaPresentationView.APIFormiga.Application;

// FormigaRuntimeResolver.Initialize() já foi executado automaticamente via [ModuleInitializer]
bool standalone = FormigaAPI.IsStandaloneBundle;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Diagnóstico de Runtime", 600, 300);
    string modo = standalone
        ? "DLL Standalone (SDL3 e SkiaSharp embutidos e extraídos automaticamente)"
        : "Referência padrão com dependências externas/NuGet";

    api.CreateText(page, $"Modo de distribuição: {modo}", x: 24, y: 30, fontSize: 15, bold: true, width: 550);
    api.CreateText(page, $"Plataforma detectada: {api.Application.Platform.PlatformName}", x: 24, y: 74, fontSize: 14);
});
```
