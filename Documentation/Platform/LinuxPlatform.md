# LinuxPlatform

- **Finalidade:** Implementação específica para Linux da interface `IPlatformAdapter`, definindo a fonte padrão `"DejaVu Sans"` e um gerenciamento seguro de estado do console sem interferir em emuladores de terminal externos.
- **Namespace:** `FormigaPresentationView.APIFormiga.Platform`
- **Arquivo fonte:** `APIFormiga\Platform\Linux.cs`
- **Herança / Interfaces:** `public sealed class LinuxPlatform : IPlatformAdapter`

---

## Visão Geral

`LinuxPlatform` é o adaptador retornado por `PlatformFactory.CreateCurrent()` em ambientes Linux (e demais sistemas Unix-like que não sejam Windows nem macOS).

Em sistemas Linux, o terminal é gerenciado externamente pelo emulador de terminal pai (como GNOME Terminal, Konsole, Kitty, Alacritty, etc.). Para não modificar nem encerrar processos externos do usuário, `HideConsole()` e `ShowConsole()` atuam como operações seguras (no-op no SO) que apenas atualizam a propriedade `IsConsoleVisible`.

---

## Construtores

```csharp
public LinuxPlatform()
```

- **Para que serve:** Instancia o adaptador Linux com `IsConsoleVisible` inicialmente `true`.
- **Como usar:**

```csharp
IPlatformAdapter platform = new LinuxPlatform();
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `PlatformName` | `string` | `"Linux"` (`get;`) | Nome amigável da plataforma Linux. |
| `DefaultFontFamily` | `string` | `"DejaVu Sans"` (`get;`) | Família tipográfica padrão recomendada para ambientes Linux. |
| `IsConsoleVisible` | `bool` | `true` (`get; private set;`) | Estado lógico de visibilidade do console. |

`LinuxPlatform` não declara eventos.

---

## Métodos

### HideConsole

```csharp
public void HideConsole()
```

- **Para que serve:** Define `IsConsoleVisible = false` sem alterar processos ou janelas de emuladores de terminal externos.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
var linux = new LinuxPlatform();
linux.HideConsole(); // linux.IsConsoleVisible == false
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
var linux = new LinuxPlatform();
linux.ShowConsole(); // linux.IsConsoleVisible == true
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Platform;

// Instanciando explicitamente o adaptador Linux (ex.: para pré-visualizar fonte padrão Linux)
using var app = new FormigaApplication(platform: new LinuxPlatform());
using var api = new FormigaAPI(app);

var page = api.CreatePage("Ambiente Linux", 600, 320);
api.CreateText(page, $"Plataforma: {api.Application.Platform.PlatformName}", x: 24, y: 24, fontSize: 18, bold: true);
api.CreateText(page, $"Fonte padrão: {api.Application.Platform.DefaultFontFamily}", x: 24, y: 64, fontSize: 15);
```
