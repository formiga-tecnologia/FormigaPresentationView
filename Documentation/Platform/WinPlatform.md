# WinPlatform

- **Finalidade:** Implementação específica para Windows da interface `IPlatformAdapter`, fornecendo a fonte padrão `"Segoe UI"` e controle nativo seguro (Win32) da visibilidade do console para tanto o host clássico (`conhost`) quanto o Windows Terminal (Windows 11).
- **Namespace:** `FormigaPresentationView.APIFormiga.Platform`
- **Arquivo fonte:** `APIFormiga\Platform\win.cs`
- **Herança / Interfaces:** `public sealed class WinPlatform : IPlatformAdapter`

---

## Visão Geral

`WinPlatform` gerencia a visibilidade da janela de console do próprio processo no Windows via P/Invoke das bibliotecas nativas `kernel32.dll` (`GetConsoleWindow`, `FreeConsole`, `AllocConsole`, `GetConsoleProcessList`) e `user32.dll` (`ShowWindow`).

Ela distingue inteligentemente dois cenários comuns de execução no Windows:

1. **Console exclusivo do executável** (ex.: usuário abriu o `.exe` com duplo clique): `GetConsoleProcessList` retorna `<= 1` processo anexado. Ao ocultar, além de `ShowWindow(handle, SW_HIDE)`, chama `FreeConsole()` para garantir que o console também feche corretamente no Windows Terminal do Windows 11.
2. **Console compartilhado** (ex.: desenvolvedor executou `dotnet run` em um terminal existente): `GetConsoleProcessList` retorna `> 1` processo. Nesse caso, apenas oculta a janela (`SW_HIDE`) e marca `_hidSharedConsole = true` para que `RestoreSharedConsoleIfNeeded()` restaure o terminal do desenvolvedor ao encerrar a aplicação.

Todas as chamadas P/Invoke são protegidas por verificações `OperatingSystem.IsWindows()`, evitando falhas caso a classe seja instanciada fora do Windows.

---

## Construtores

```csharp
public WinPlatform()
```

- **Para que serve:** Cria uma instância do adaptador Windows com `IsConsoleVisible` inicialmente igual a `true`.
- **Como usar:**

```csharp
IPlatformAdapter platform = new WinPlatform();
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `PlatformName` | `string` | `"Windows"` (`get;`) | Nome amigável da plataforma Windows. |
| `DefaultFontFamily` | `string` | `"Segoe UI"` (`get;`) | Família de fonte padrão do Windows usada pelo `ThemeManager`. |
| `IsConsoleVisible` | `bool` | `true` (`get; private set;`) | Indica se o console do processo está atualmente visível. |

`WinPlatform` não declara eventos.

---

## Métodos

### HideConsole

```csharp
public void HideConsole()
```

- **Para que serve:** Oculta a janela de console associada ao processo no Windows:
  - Se não estiver executando no Windows, retorna imediatamente.
  - Se não houver janela de console (`GetConsoleWindow() == IntPtr.Zero`), define `IsConsoleVisible = false` e retorna.
  - Chama `ShowWindow(handle, 0)` (`SW_HIDE`).
  - Consulta `GetConsoleProcessList`: se o console pertencer exclusivamente a este processo (`attachedCount <= 1`), chama `FreeConsole()` e define `_hidSharedConsole = false`; caso contrário, define `_hidSharedConsole = true`.
  - Atualiza `IsConsoleVisible = false`.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
var win = new WinPlatform();
win.HideConsole();
```

---

### ShowConsole

```csharp
public void ShowConsole()
```

- **Para que serve:** Exibe a janela de console no Windows:
  - Se não estiver no Windows, retorna imediatamente.
  - Se o processo não possuir console anexado (`GetConsoleWindow() == IntPtr.Zero`), tenta alocar um novo console com `AllocConsole()` e reconecta `Console.Out` e `Console.Error` aos fluxos padrão via `RebindStandardStreams()`.
  - Quando há um handle válido, chama `ShowWindow(handle, 5)` (`SW_SHOW`), limpa `_hidSharedConsole = false` e define `IsConsoleVisible = true`.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
var win = new WinPlatform();
win.ShowConsole();
Console.WriteLine("Console reexibido com sucesso!");
```

---

### RestoreSharedConsoleIfNeeded (`internal`)

```csharp
internal void RestoreSharedConsoleIfNeeded()
```

- **Visibilidade:** `internal` (utilizado no encerramento de `FormigaApplication`).
- **Para que serve:** Se o console ocultado anteriormente era compartilhado com outro processo (como o terminal aberto pelo desenvolvedor via `dotnet run`), restaura sua visibilidade (`ShowWindow(handle, SW_SHOW)`), atualiza `IsConsoleVisible = true` e limpa `_hidSharedConsole = false` ao encerrar a aplicação, evitando que o terminal pai permaneça invisível.
- **Parâmetros / Retorno:** Nenhum / `void`.

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Controle de Console (Windows)", 560, 300);

    api.CreateButton(page, "Mostrar Console", x: 30, y: 40, width: 170, height: 42, onClick: () =>
    {
        api.ShowConsole();
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Console ativo em {api.Application.Platform.PlatformName}");
    });

    api.CreateButton(page, "Ocultar Console", x: 220, y: 40, width: 170, height: 42, onClick: () =>
    {
        api.HideConsole();
    });
});
```
