# IPlatformAdapter

- **Finalidade:** Abstração multiplataforma para operações e convenções específicas de sistema operacional (Windows, Linux e macOS), como nome da plataforma, fonte padrão recomendada e controle de visibilidade do console do processo.
- **Namespace:** `FormigaPresentationView.APIFormiga.Platform`
- **Arquivo fonte:** `APIFormiga\Platform\IPlatformAdapter.cs`
- **Herança / Interfaces:** `public interface IPlatformAdapter` (implementada por `WinPlatform`, `LinuxPlatform` e `MacOsPlatform`)

---

## Visão Geral

`IPlatformAdapter` isola as diferenças específicas de sistema operacional do restante do **FormigaPresentationView**, sem modificar configurações globais do sistema do usuário.

Ele é instanciado automaticamente por `PlatformFactory.CreateCurrent()` durante a criação de `FormigaApplication` e utilizado para:

- Selecionar a família tipográfica padrão mais adequada ao SO atual (`Segoe UI`, `DejaVu Sans` ou `Helvetica Neue`) ao inicializar o `ThemeManager`;
- Ocultar ou exibir a janela de console associada ao processo (`HideConsoleOnStart`, `FormigaAPI.HideConsole()`, `FormigaAPI.ShowConsole()`);
- Permitir substituição por implementações customizadas ou mocks via construtor de `FormigaApplication(platform: ...)`.

---

## Propriedades e Eventos

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `PlatformName` | `string` | `get;` | Nome amigável do sistema operacional atual (ex.: `"Windows"`, `"Linux"`, `"macOS"`). |
| `DefaultFontFamily` | `string` | `get;` | Família de fonte padrão recomendada para a interface no sistema operacional atual. |
| `IsConsoleVisible` | `bool` | `get;` | Indica se a janela de console do processo está atualmente visível (quando suportado pelo SO). |

`IPlatformAdapter` não declara eventos.

---

## Métodos

### HideConsole

```csharp
void HideConsole()
```

- **Para que serve:** Oculta a janela de console associada ao processo atual quando o sistema operacional suporta essa operação (no Windows usa Win32; em Linux e macOS atualiza o estado lógico de forma segura sem interferir no emulador de terminal pai).
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
IPlatformAdapter platform = api.Application.Platform;
platform.HideConsole();
```

---

### ShowConsole

```csharp
void ShowConsole()
```

- **Para que serve:** Exibe novamente a janela de console associada ao processo atual (ou aloca uma nova janela de console no Windows caso tenha sido desconectada).
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
IPlatformAdapter platform = api.Application.Platform;
platform.ShowConsole();
```

---

## Exemplo Completo

Exemplo criando uma implementação personalizada de `IPlatformAdapter` para forçar uma tipografia específica ou auditar chamadas de console em testes:

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Platform;

public sealed class CustomPlatformAdapter : IPlatformAdapter
{
    public string PlatformName => "CustomTestOS";
    public string DefaultFontFamily => "Inter";
    public bool IsConsoleVisible { get; private set; } = true;

    public void HideConsole() => IsConsoleVisible = false;
    public void ShowConsole() => IsConsoleVisible = true;
}

using var app = new FormigaApplication(platform: new CustomPlatformAdapter());
using var api = new FormigaAPI(app);

Console.WriteLine($"Plataforma: {api.Application.Platform.PlatformName}");
Console.WriteLine($"Fonte padrão: {api.Application.Platform.DefaultFontFamily}");
```
