# MacOsPlatform

- **Finalidade:** Implementação específica para macOS da interface `IPlatformAdapter`, definindo a fonte padrão `"Helvetica Neue"` e controle seguro de estado de console sem interferir no Terminal.app/iTerm.
- **Namespace:** `FormigaPresentationView.APIFormiga.Platform`
- **Arquivo fonte:** `APIFormiga\Platform\macOs.cs`
- **Herança / Interfaces:** `public sealed class MacOsPlatform : IPlatformAdapter`

---

## Visão Geral

`MacOsPlatform` é o adaptador selecionado automaticamente por `PlatformFactory.CreateCurrent()` quando `OperatingSystem.IsMacOS()` é `true`.

Assim como no Linux, no macOS o terminal é controlado externamente pelo aplicativo pai (`Terminal.app`, `iTerm2`, etc.). Por segurança e respeito às configurações do usuário, `HideConsole()` e `ShowConsole()` realizam no-op no sistema operacional e atualizam apenas o estado lógico em `IsConsoleVisible`.

---

## Construtores

```csharp
public MacOsPlatform()
```

- **Para que serve:** Cria uma instância do adaptador macOS com `IsConsoleVisible` inicialmente `true`.
- **Como usar:**

```csharp
IPlatformAdapter platform = new MacOsPlatform();
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `PlatformName` | `string` | `"macOS"` (`get;`) | Nome amigável da plataforma macOS. |
| `DefaultFontFamily` | `string` | `"Helvetica Neue"` (`get;`) | Família de fonte padrão recomendada para renderização de texto no macOS. |
| `IsConsoleVisible` | `bool` | `true` (`get; private set;`) | Estado lógico de visibilidade do console. |

`MacOsPlatform` não declara eventos.

---

## Métodos

### HideConsole

```csharp
public void HideConsole()
```

- **Para que serve:** Define `IsConsoleVisible = false` sem modificar ou fechar janelas de terminal externas do macOS.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
var mac = new MacOsPlatform();
mac.HideConsole(); // mac.IsConsoleVisible == false
```

---

### ShowConsole

```csharp
public void ShowConsole()
```

- **Para que serve:** Define `IsConsoleVisible = true`.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
var mac = new MacOsPlatform();
mac.ShowConsole(); // mac.IsConsoleVisible == true
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Platform;

// Exemplo usando MacOsPlatform explicitamente (em macOS, PlatformFactory.CreateCurrent() o escolhe automaticamente)
using var app = new FormigaApplication(platform: new MacOsPlatform());
using var api = new FormigaAPI(app);

var page = api.CreatePage("Ambiente macOS", 600, 320);
api.CreateText(page, $"Plataforma: {api.Application.Platform.PlatformName}", x: 24, y: 24, fontSize: 18, bold: true);
api.CreateText(page, $"Fonte padrão: {api.Application.Platform.DefaultFontFamily}", x: 24, y: 64, fontSize: 15);
```
