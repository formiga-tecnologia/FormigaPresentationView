# DevModeManager

- **Finalidade:** Gerencia o Modo Desenvolvimento Visual (DevMode) do FormigaPresentationView, permitindo inspecionar, arrastar, copiar/colar coordenadas e alternar visibilidade de componentes em tempo real por meio de uma janela inspetora externa dedicada.
- **Namespace:** `FormigaPresentationView.APIFormiga.DevTools`
- **Arquivo fonte:** `APIFormiga\DevTools\DevModeManager.cs`
- **Herança / Interfaces:** `public sealed partial class DevModeManager` (usa `partial` para regex compiladas com `[GeneratedRegex]`)

---

## Visão Geral

`DevModeManager` coordena toda a experiência de ajuste visual de layout em tempo de execução. Quando habilitado (`IsEnabled = true`, ou via `api.DevMode = true`):

- O `SkiaRenderer` destaca componentes em azul ao passar o mouse (`IsHovered`), desenha alças de canto e exibe uma etiqueta flutuante com `X` e `Y`.
- O `InputManager` intercepta cliques e arrastes nos componentes da aplicação e atualiza sua posição via `ApplyDraggedLayoutPosition`.
- A janela externa `"DevMode"` (`540×560`, `Outside = true`, `IsDevToolWindow = true`) lista em tempo real todas as páginas da aplicação e seus componentes com botões **Copiar**, **Colar**, **Ocultar/Mostrar**, **Copiar Tudo** e **Mostrar Todos**.

Use `DevModeManager` durante o desenvolvimento de telas para posicionar componentes visualmente e copiar trechos prontos em C# diretamente para o código-fonte.

---

## Construtores

```csharp
public DevModeManager(
    WindowManager.WindowManager windowManager,
    EventManager eventManager,
    IClipboardService? clipboard = null)
```

- **Para que serve:** Inicializa o gerenciador do Modo Desenvolvimento conectando-o ao gerenciador de janelas, ao gerenciador de eventos e ao serviço de área de transferência.
- **Parâmetros:**
  - `windowManager` (`WindowManager`): gerenciador de páginas usado para criar/fechar a janela inspetora e recalcular layouts.
  - `eventManager` (`EventManager`): usado para assinar/desassinar eventos `OnClick` dos botões internos do inspetor.
  - `clipboard` (`IClipboardService?`): implementação de área de transferência opcional; quando `null`, instancia `new SdlClipboardService()`.
- **Como usar:**

```csharp
var devMode = new DevModeManager(windowManager, eventManager);
// Em testes unitários, pode-se injetar um IClipboardService mockado:
var testDevMode = new DevModeManager(windowManager, eventManager, customClipboard);
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `false` (`get; set;`) | Habilita ou desabilita o Modo Desenvolvimento. Ao mudar para `false`, limpa `ActiveDragView` e `SelectedView`, fecha a janela inspetora e invalida todas as páginas. |
| `ActiveDragView` | `FormigaView?` | `null` (`get; internal set;`) | Componente atualmente sendo arrastado no DevMode. Ao definir um valor não nulo, também atualiza `SelectedView`. |
| `SelectedView` | `FormigaView?` | `null` (`get; internal set;`) | Último componente selecionado, arrastado ou manipulado no DevMode. |
| `InspectorPage` | `FormigaPage?` | `null` (`get;`) | Retorna a instância da janela externa `"DevMode"` se estiver aberta e não fechada (`IsClosed == false`); caso contrário, `null`. |
| `StatusMessage` | `string` | `"Arraste qualquer componente na tela ou use Copiar / Colar / Ocultar."` (`get;`) | Última mensagem de status exibida no cabeçalho da janela inspetora. |
| `ResolveSuggestedWindowPosition` | `Func<(int X, int Y)?>?` | `null` (`internal get; set;`) | Callback interno fornecido por `FormigaApplication` para sugerir as coordenadas iniciais da janela externa `"DevMode"` ao lado da janela principal. |

`DevModeManager` não declara eventos públicos.

---

## Métodos

### EnsureInspectorOpen

```csharp
public FormigaPage? EnsureInspectorOpen()
```

- **Para que serve:** Abre a janela externa `"DevMode"` caso `IsEnabled` seja `true` e ela ainda não esteja aberta. Se já existir e não estiver fechada, retorna a instância atual. Se `IsEnabled` for `false`, retorna `null`.
- **Parâmetros:** Nenhum.
- **Retorno:** `FormigaPage?` — a janela do inspetor ou `null` quando o DevMode está desativado.
- **Como usar:**

```csharp
api.DevMode = true;
FormigaPage? inspector = api.Application.DevModeManager.EnsureInspectorOpen();
```

---

### CloseInspector

```csharp
public void CloseInspector()
```

- **Para que serve:** Fecha e remove a janela externa `"DevMode"` via `WindowManager.DeletePage`, caso ela esteja aberta.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
api.Application.DevModeManager.CloseInspector();
```

---

### NotifyLayoutChanged

```csharp
public void NotifyLayoutChanged(FormigaView? changedView = null)
```

- **Para que serve:** Notifica o inspetor que algum componente teve seu layout alterado em tempo de execução. Atualiza `SelectedView` (se `changedView` for válido e não descartado) e reconstrói as views da janela inspetora se ela estiver aberta. Não faz nada quando `IsEnabled` é `false`.
- **Parâmetros:**
  - `changedView` (`FormigaView?`): componente alterado (opcional).
- **Retorno:** `void`.
- **Como usar:**

```csharp
button.Layout.X = 120f;
api.Application.DevModeManager.NotifyLayoutChanged(button);
```

---

### NotifySceneStructureChanged

```csharp
public void NotifySceneStructureChanged()
```

- **Para que serve:** Notifica o inspetor quando páginas ou componentes são adicionados ou removidos da cena. Limpa referências para `SelectedView` ou `ActiveDragView` descartadas e reconstrói o inspetor se aberto (protegido contra reentrância por `_isRebuilding`).
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
api.Application.DevModeManager.NotifySceneStructureChanged();
```

---

### HandleInspectorScroll

```csharp
public void HandleInspectorScroll(float deltaY)
```

- **Para que serve:** Rola verticalmente a lista de componentes exibidos dentro da janela inspetora `"DevMode"`, ajustando `_scrollOffset` em `deltaY * 34f` (com piso em `0f`) e reconstruindo a listagem visível.
- **Parâmetros:**
  - `deltaY` (`float`): deslocamento da roda do mouse (positivo rola para cima, negativo rola para baixo).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.DevModeManager.HandleInspectorScroll(wheelDeltaY);
```

---

### CopyViewPosition

```csharp
public string CopyViewPosition(FormigaView view)
```

- **Para que serve:** Formata as coordenadas, dimensões e alinhamentos de um componente específico (via `FormatViewPosition`), grava o trecho na área de transferência (`IClipboardService.SetText`), seleciona o componente, atualiza `StatusMessage` e recarrega o inspetor se aberto.
- **Parâmetros:**
  - `view` (`FormigaView`): componente alvo (não pode ser `null`).
- **Retorno:** `string` contendo o snippet formatado em C# que foi copiado.
- **Como usar:**

```csharp
string snippet = api.Application.DevModeManager.CopyViewPosition(submitButton);
Console.WriteLine(snippet);
```

---

### CopyAllPositions

```csharp
public string CopyAllPositions()
```

- **Para que serve:** Gera um bloco consolidado com as posições de todos os componentes não descartados de todas as páginas da aplicação (excluindo janelas de ferramenta `IsDevToolWindow`), copia para a área de transferência e atualiza `StatusMessage`.
- **Parâmetros:** Nenhum.
- **Retorno:** `string` contendo o resumo completo copiado.
- **Como usar:**

```csharp
string allPositions = api.Application.DevModeManager.CopyAllPositions();
```

---

### PastePositionToView

```csharp
public bool PastePositionToView(FormigaView view)
```

- **Para que serve:** Lê texto da área de transferência (`_clipboard.GetText()`), tenta extrair coordenadas `(X, Y)` usando `TryParsePosition` e, em caso de sucesso, aplica-as ao componente via `ApplyDraggedLayoutPosition`, atualiza `SelectedView`, `StatusMessage` e a janela inspetora.
- **Parâmetros:**
  - `view` (`FormigaView`): componente que receberá a nova posição (não pode ser `null`).
- **Retorno:** `true` se as coordenadas foram extraídas e aplicadas; `false` se o componente estiver descartado/sem página ou se a área de transferência não contiver coordenadas válidas.
- **Como usar:**

```csharp
bool applied = api.Application.DevModeManager.PastePositionToView(cardPanel);
```

---

### ToggleViewVisibility

```csharp
public void ToggleViewVisibility(FormigaView view)
```

- **Para que serve:** Alterna `view.IsVisible` (`true ↔ false`) em tempo de execução para testar layouts sem remover componentes, atualizando `SelectedView`, `StatusMessage` e o inspetor.
- **Parâmetros:**
  - `view` (`FormigaView`): componente alvo (não pode ser `null`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.DevModeManager.ToggleViewVisibility(bannerPanel);
```

---

### ShowAllViews

```csharp
public void ShowAllViews()
```

- **Para que serve:** Restaura `IsVisible = true` em todos os componentes não descartados que estiverem ocultos em todas as páginas da aplicação (excluindo janelas DevTool) e informa em `StatusMessage` quantos foram restaurados.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
api.Application.DevModeManager.ShowAllViews();
```

---

### ApplyDraggedLayoutPosition

```csharp
public void ApplyDraggedLayoutPosition(FormigaView view, float newLayoutX, float newLayoutY)
```

- **Para que serve:** Aplica novas coordenadas arredondadas (`MathF.Round`) ao `Layout.X` e `Layout.Y` de um componente, recalcula imediatamente o layout da `OwnerPage` e a marca como suja (`MarkDirty`). Caso o componente utilize `HorizontalAlignment.Stretch` ou `VerticalAlignment.Stretch`, converte automaticamente para `Left`/`Top` preservando a largura/altura atual (`Bounds.Width`/`Bounds.Height`) para permitir posicionamento livre.
- **Parâmetros:**
  - `view` (`FormigaView`): componente a reposicionar.
  - `newLayoutX` (`float`): nova coordenada X desejada.
  - `newLayoutY` (`float`): nova coordenada Y desejada.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.DevModeManager.ApplyDraggedLayoutPosition(submitButton, 180f, 95f);
```

---

### FormatViewPosition

```csharp
public static string FormatViewPosition(FormigaView view)
```

- **Para que serve:** Gera um trecho em C# pronto para colar nas propriedades de criação de componente, incluindo comentário com o rótulo legível, marcação `[OCULTO]` (se invisível), posição absoluta em tela, `X`, `Y`, `Width`, `Height`, `HorizontalAlignment` e `VerticalAlignment`.
- **Parâmetros:**
  - `view` (`FormigaView`): componente a formatar.
- **Retorno:** `string` com duas linhas formatadas em cultura invariante (`CultureInfo.InvariantCulture`).
- **Como usar:**

```csharp
string code = DevModeManager.FormatViewPosition(submitButton);
// Exemplo de saída:
// // Button "Salvar" | Tela: (180, 95)
// X = 180f, Y = 95f, Width = 150f, Height = 40f, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
```

---

### TryParsePosition

```csharp
public static bool TryParsePosition(string? text, out float x, out float y)
```

- **Para que serve:** Extrai coordenadas `(x, y)` de um texto copiado, aceitando tanto formatos nomeados (como `"X = 120, Y = 45"`, `"X = 120f, Y = 45.5f"`, `"X: 120 Y: 45"`, inclusive com vírgula decimal) quanto pares numéricos simples (como `"120, 45"`, `"120; 45"` ou `"120 45"`).
- **Parâmetros:**
  - `text` (`string?`): texto a analisar.
  - `x` (`out float`): coordenada X extraída (`0` em caso de falha).
  - `y` (`out float`): coordenada Y extraída (`0` em caso de falha).
- **Retorno:** `true` se o parsing for bem-sucedido; `false` caso contrário.
- **Como usar:**

```csharp
if (DevModeManager.TryParsePosition("X = 240f, Y = 110f", out float x, out float y))
{
    Console.WriteLine($"Coordenadas extraídas: ({x}, {y})");
}
```

---

### GetViewDisplayLabel

```csharp
public static string GetViewDisplayLabel(FormigaView view)
```

- **Para que serve:** Constrói um rótulo descritivo amigável para exibição no inspetor e nos comentários de código copiados, incluindo tipo do componente, trecho truncado de texto/metadados (como texto do botão, quantidade de itens no `ComboBox`, dimensões naturais de `FormigaImage`) e o `Name` customizado entre parênteses, se definido.
- **Parâmetros:**
  - `view` (`FormigaView`): componente a descrever.
- **Retorno:** `string` com o rótulo descritivo.
- **Como usar:**

```csharp
string label = DevModeManager.GetViewDisplayLabel(myButton);
// Ex.: Button "Confirmar" (btnConfirmar)
```

---

### RebuildInspectorViews

```csharp
public void RebuildInspectorViews()
```

- **Para que serve:** Reconstrói integralmente os controles visuais dentro da janela externa `"DevMode"` (cabeçalho fixo com status e botões `"Copiar Tudo"` / `"Mostrar Todos"`, além da lista virtualizada por janela de cartões de componentes com coordenadas e botões `"Copiar"`, `"Colar"` e `"Ocultar"`/`"Mostrar"`). Desassina e descarta as views anteriores do inspetor antes de recriar, prevenindo vazamentos de memória.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
api.Application.DevModeManager.RebuildInspectorViews();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.WindowManager;

var config = new FormigaAppConfig
{
    DevMode = true // Habilita automaticamente o DevMode ao iniciar
};

FormigaAPI.Run(api =>
{
    FormigaPage page = api.CreatePage("Tela em Edição Visual", 900, 540);

    var titulo = api.CreateText(page, "Arraste-me no DevMode!", x: 30, y: 24, fontSize: 22, bold: true);
    var btnCopiar = api.CreateButton(page, "Copiar Posição do Título", x: 30, y: 80, width: 220, height: 40, onClick: () =>
    {
        string snippet = api.Application.DevModeManager.CopyViewPosition(titulo);
        api.ShowToast(page, "Coordenadas copiadas para a área de transferência!");
        Console.WriteLine(snippet);
    });

    api.CreateButton(page, "Alternar DevMode", x: 270, y: 80, width: 170, height: 40, onClick: () =>
    {
        api.DevMode = !api.DevMode;
        if (api.DevMode)
            api.Application.DevModeManager.EnsureInspectorOpen();
    });
}, config);
```
