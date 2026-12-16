# IClipboardService

- **Finalidade:** Define a abstração multiplataforma de área de transferência (copiar/colar texto) e sua implementação padrão via SDL3 com fallback automático em memória.
- **Namespace:** `FormigaPresentationView.APIFormiga.DevTools`
- **Arquivo fonte:** `APIFormiga\DevTools\IClipboardService.cs`
- **Herança / Interfaces:**
  - `public interface IClipboardService`
  - `public sealed class SdlClipboardService : IClipboardService`

---

## Visão Geral

O arquivo `IClipboardService.cs` fornece:

1. **`IClipboardService`**: contrato mínimo e testável para leitura e escrita de texto na área de transferência do sistema operacional, utilizado pelo `DevModeManager` (para copiar/colar coordenadas de componentes) e pelo `InputManager` (operações de copiar/colar em campos de texto).
2. **`SdlClipboardService`**: implementação padrão multiplataforma (Windows, Linux e macOS) baseada em `SDL.SetClipboardText`, `SDL.HasClipboardText` e `SDL.GetClipboardText` da biblioteca SDL3. Possui um buffer de fallback interno em memória (`_fallbackBuffer`), garantindo funcionamento previsível mesmo em ambientes sem subsistema de vídeo inicializado (como suítes de testes unitários ou execução headless).

---

## Interface `IClipboardService`

### Métodos de `IClipboardService`

#### SetText

```csharp
bool SetText(string text)
```

- **Para que serve:** Grava o texto informado na área de transferência.
- **Parâmetros:**
  - `text` (`string`): conteúdo textual a ser copiado.
- **Retorno:** `bool` indicando se a gravação foi bem-sucedida.
- **Como usar:**

```csharp
clipboard.SetText("X = 120f, Y = 45f");
```

#### GetText

```csharp
string GetText()
```

- **Para que serve:** Recupera o texto atualmente presente na área de transferência.
- **Parâmetros:** Nenhum.
- **Retorno:** `string` com o texto obtido (ou `string.Empty` quando não houver texto disponível).
- **Como usar:**

```csharp
string content = clipboard.GetText();
```

---

## Classe `SdlClipboardService`

### Construtores

```csharp
public SdlClipboardService()
```

- **Para que serve:** Cria uma nova instância de `SdlClipboardService` com o buffer de fallback inicializado como `string.Empty`.
- **Como usar:**

```csharp
IClipboardService clipboard = new SdlClipboardService();
```

### Propriedades e Eventos

`SdlClipboardService` não expõe propriedades ou eventos públicos.

### Métodos de `SdlClipboardService`

#### SetText

```csharp
public bool SetText(string text)
```

- **Para que serve:** Atualiza o buffer de fallback em memória (`text ?? string.Empty`) e tenta enviar o conteúdo ao sistema operacional via `SDL.SetClipboardText`. Caso a chamada nativa ao SDL3 lance uma exceção (por exemplo, subsistema de vídeo não inicializado em testes), captura o erro silenciosamente e retorna `true` mantendo o texto disponível no buffer em memória.
- **Parâmetros:**
  - `text` (`string`): texto a copiar (valores `null` são normalizados para `string.Empty`).
- **Retorno:** `bool` — retorno de `SDL.SetClipboardText`, ou `true` em modo fallback.
- **Como usar:**

```csharp
var clipboard = new SdlClipboardService();
bool ok = clipboard.SetText("Texto copiado pelo Formiga");
```

#### GetText

```csharp
public string GetText()
```

- **Para que serve:** Verifica `SDL.HasClipboardText()` e, se houver texto não vazio na área de transferência do SO (`SDL.GetClipboardText()`), retorna-o. Em caso de exceção ou área de transferência vazia/indisponível no SDL3, retorna o último valor gravado em `_fallbackBuffer`.
- **Parâmetros:** Nenhum.
- **Retorno:** `string` contendo o texto da área de transferência nativa ou do buffer de fallback.
- **Como usar:**

```csharp
var clipboard = new SdlClipboardService();
string pasted = clipboard.GetText();
```

---

## Exemplo Completo

Exemplo mostrando como injetar uma implementação customizada (mock/in-memory) de `IClipboardService` em `FormigaApplication` para testes automatizados ou cenários isolados:

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.DevTools;

public sealed class InMemoryClipboardService : IClipboardService
{
    private string _text = string.Empty;

    public bool SetText(string text)
    {
        _text = text ?? string.Empty;
        return true;
    }

    public string GetText() => _text;
}

// Uso integrado ao FormigaApplication / FormigaAPI
var customClipboard = new InMemoryClipboardService();
using var app = new FormigaApplication(clipboard: customClipboard);
using var api = new FormigaAPI(app);

var page = api.CreatePage("Teste Clipboard", 600, 400);
var btn = api.CreateButton(page, "Exemplo", x: 50, y: 60);

api.Application.DevModeManager.CopyViewPosition(btn);
Console.WriteLine("Conteúdo no clipboard:");
Console.WriteLine(customClipboard.GetText());
```
