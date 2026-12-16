# InputState

- **Finalidade:** Captura e Despacho de Mouse, Teclado, Foco e Redimensionamento — armazena o estado instantâneo completo de entrada do framework (`InputState`) e define a enumeração de flags de bordas de redimensionamento de janelas internas (`WindowResizeEdges`).
- **Namespace:** `FormigaPresentationView.APIFormiga.InputManager`
- **Arquivo fonte:** `APIFormiga\InputManager\InputState.cs`
- **Herança / Interfaces:** `public sealed class InputState` (herda de `object`) e `[Flags] public enum WindowResizeEdges`.

---

## Visão Geral

`InputState` funciona como o painel de estado vivo mantido por `InputManager.State` e compartilhado com `SkiaRenderer` (por exemplo, para renderizar pré-visualizações de Drag and Drop, cursores/destaques ativos e estados de arraste).

Todas as suas propriedades possuem `public get` e `internal set`: componentes, renderizadores e código do usuário podem **ler** o estado atual com segurança, enquanto apenas o módulo `InputManager` modifica essas referências. Para evitar referências pendentes a objetos destruídos, a classe expõe o método `Sanitize()`, que limpa qualquer view descartada (`IsDisposed`) ou página encerrada (`IsClosed`).

---

## Tipos Auxiliares / Enums

### `WindowResizeEdges`

```csharp
[Flags]
public enum WindowResizeEdges
```

Enumeração combinável (`[Flags]`) que indica quais bordas de uma janela interna (`Outside = false`, `Resizable = true`) estão ativas durante um redimensionamento.

| Valor | Inteiro | Descrição |
| :--- | :--- | :--- |
| `None` | `0` | Nenhuma borda ativa (sem redimensionamento). |
| `Left` | `1` | Borda esquerda ativa (altera `X` e `Width`). |
| `Right` | `2` | Borda direita ativa (altera `Width`). |
| `Top` | `4` | Borda superior ativa (altera `Y` e `Height`). |
| `Bottom` | `8` | Borda inferior ativa (altera `Height`). |

Combinações diagonais válidas incluem `Left | Top`, `Right | Top`, `Left | Bottom` e `Right | Bottom`.

---

## Construtores

A classe utiliza o construtor padrão implícito sem parâmetros:

```csharp
public InputState()
```

- **Parâmetros:** Nenhum.
- **Como usar:** Em uso normal, acesse a instância gerenciada pelo framework em `api.Application.InputManager.State`.

---

## Propriedades e Eventos

### Ponteiro, Hover, Pressionamento e Foco

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `PointerPosition` | `PointF` | `default` (`get; internal set;`) | Última posição conhecida do ponteiro `(X, Y)` na janela ativa. |
| `IsPrimaryButtonDown` | `bool` | `false` (`get; internal set;`) | Indica se o botão principal do mouse (ou toque) está pressionado no momento. |
| `HoveredView` | `FormigaView?` | `null` (`get; internal set;`) | Componente atualmente sob o ponteiro do mouse. |
| `PressedView` | `FormigaView?` | `null` (`get; internal set;`) | Componente atualmente pressionado aguardando liberação do botão. |
| `FocusedView` | `FormigaView?` | `null` (`get; internal set;`) | Componente que atualmente detém o foco de teclado. |

### Arraste e Redimensionamento de Janelas Internas (MDI)

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `DraggingEmbeddedPage` | `FormigaPage?` | `null` (`get; internal set;`) | Janela interna (`Outside = false`) que está sendo arrastada pela barra de título. |
| `DragOffset` | `PointF` | `default` (`get; internal set;`) | Deslocamento relativo entre o ponto do clique na barra de título e a origem `(X, Y)` da janela interna. |
| `ResizingEmbeddedPage` | `FormigaPage?` | `null` (`get; internal set;`) | Janela interna atualmente em operação de redimensionamento. |
| `ResizeEdges` | `WindowResizeEdges` | `WindowResizeEdges.None` (`get; internal set;`) | Bordas/cantos ativos no redimensionamento em curso. |
| `ResizeStartPointer` | `PointF` | `default` (`get; internal set;`) | Posição inicial do ponteiro no momento em que o redimensionamento começou. |
| `ResizeStartBounds` | `RectF` | `default` (`get; internal set;`) | Retângulo `(X, Y, Width, Height)` inicial da janela interna antes do redimensionamento. |

### Overlays, Seleção de Texto, Scrollbars e Controles em Arraste

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `ActiveMenuBar` | `FormigaMenuBar?` | `null` (`get; internal set;`) | Barra de menu atualmente com dropdown expandido. |
| `ActiveComboBox` | `FormigaComboBox?` | `null` (`get; internal set;`) | `FormigaComboBox` atualmente com a lista suspensa aberta. |
| `ActiveDateTimePicker` | `FormigaDateTimePicker?` | `null` (`get; internal set;`) | `FormigaDateTimePicker` atualmente com o popup de calendário/hora aberto. |
| `DraggingSlider` | `FormigaSlider?` | `null` (`get; internal set;`) | Controle deslizante (`FormigaSlider`) sendo arrastado. |
| `SelectingTextView` | `FormigaView?` | `null` (`get; internal set;`) | Campo de texto (`FormigaInput` ou `FormigaRichBox`) com seleção por arraste em andamento. |
| `DraggingScrollbarPanel` | `FormigaPanel?` | `null` (`get; internal set;`) | `FormigaPanel` cuja barra de rolagem (vertical ou horizontal) está sendo arrastada. |
| `DraggingRichBoxScrollbar` | `FormigaRichBox?` | `null` (`get; internal set;`) | `FormigaRichBox` cuja barra de rolagem vertical está sendo arrastada. |
| `DraggingListScrollbar` | `FormigaList?` | `null` (`get; internal set;`) | `FormigaList` cuja barra de rolagem vertical está sendo arrastada. |
| `DraggingTableScrollbar` | `FormigaTableView?` | `null` (`get; internal set;`) | `FormigaTableView` cuja barra de rolagem (X ou Y) está sendo arrastada. |
| `DraggingTreeScrollbar` | `FormigaTreeView?` | `null` (`get; internal set;`) | `FormigaTreeView` cuja barra de rolagem vertical está sendo arrastada. |
| `DraggingWebBrowserScrollbar` | `FormigaWebBrowser?` | `null` (`get; internal set;`) | `FormigaWebBrowser` cuja barra de rolagem vertical está sendo arrastada. |
| `DraggingSideBar` | `FormigaSideBar?` | `null` (`get; internal set;`) | Barra lateral em modo flutuante sendo arrastada pelo cabeçalho. |
| `SideBarDragOffset` | `PointF` | `default` (`get; internal set;`) | Deslocamento relativo do clique no cabeçalho da `FormigaSideBar` flutuante. |
| `DraggingHorizontalScrollbar` | `bool` | `false` (`get; internal set;`) | Indica se a barra de rolagem atualmente arrastada (em `Panel` ou `TableView`) é a horizontal (`true`) ou vertical (`false`). |
| `ScrollbarDragStartPointer` | `float` | `0f` (`get; internal set;`) | Coordenada de tela inicial (X ou Y) ao iniciar o arraste de uma scrollbar. |
| `ScrollbarDragStartScroll` | `float` | `0f` (`get; internal set;`) | Valor inicial de `ScrollX` ou `ScrollY` no momento em que o arraste da scrollbar começou. |

### Detecção de Duplo Clique

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `LastClickView` | `FormigaView?` | `null` (`get; internal set;`) | Último componente clicado, usado para validar duplo clique consecutivo no mesmo alvo. |
| `LastClickTimeUtc` | `DateTimeOffset` | `default` (`get; internal set;`) | Instante UTC do último clique registrado. |

### Arraste de Componentes no Modo Desenvolvimento (DevMode)

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `DevDragCandidateView` | `FormigaView?` | `null` (`get; internal set;`) | Componente selecionado como candidato a reposicionamento no `DevMode`. |
| `DevDragStartPointer` | `PointF` | `default` (`get; internal set;`) | Posição inicial do ponteiro ao iniciar o clique no `DevMode`. |
| `DevDragStartLayout` | `PointF` | `default` (`get; internal set;`) | Coordenadas `(Layout.X, Layout.Y)` originais do componente antes do arraste no `DevMode`. |
| `IsDevDraggingView` | `bool` | `false` (`get; internal set;`) | `true` quando o movimento ultrapassou o limiar (`4px`) e o componente está sendo efetivamente arrastado no `DevMode`. |

### Drag and Drop Interno (Cards e Componentes Arrastáveis)

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `DragCandidateView` | `FormigaView?` | `null` (`get; internal set;`) | View candidata a iniciar arraste após ultrapassar o limiar (`5px`). |
| `DraggingCardSourceList` | `FormigaCardList?` | `null` (`get; internal set;`) | Lista de cards de origem quando o item arrastado é um `CardItem`. |
| `DraggingCard` | `CardItem?` | `null` (`get; internal set;`) | Card específico sendo arrastado. |
| `DraggingCardIndex` | `int` | `-1` (`get; internal set;`) | Índice original do card na lista de origem (`-1` quando nenhum card está em arraste). |
| `ActiveDragSourceView` | `FormigaView?` | `null` (`get; internal set;`) | Componente de origem do Drag and Drop atualmente ativo. |
| `ActiveDragData` | `object?` | `null` (`get; internal set;`) | Dados carregados pela operação de arraste (o `CardItem` ou `DragCandidateView.DragData`). |
| `DragStartPointer` | `PointF` | `default` (`get; internal set;`) | Ponto inicial onde o botão foi pressionado antes de iniciar o arraste. |
| `DragCurrentPointer` | `PointF` | `default` (`get; internal set;`) | Posição atual do ponteiro durante o arraste ativo (usada pelo renderizador para desenhar o fantasma/preview). |
| `IsDraggingItem` | `bool` | `false` (`get; internal set;`) | `true` enquanto um card ou componente arrastável está em movimento ativo. |
| `CurrentDropTarget` | `FormigaView?` | `null` (`get; internal set;`) | Alvo de soltura válido (`AllowDrop` ou `FormigaCardList`) atualmente sob o ponteiro. |
| `CurrentCardDropTarget` | `FormigaCardList?` | `null` (`get; internal set;`) | Versão tipada de `CurrentDropTarget` quando o alvo atual é uma `FormigaCardList`. |

### Drag and Drop de Arquivos Externos (Sistema Operacional)

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `CurrentFileDropHoverView` | `FormigaView?` | `null` (`get; internal set;`) | View com `AcceptFileDrop = true` atualmente destacada durante o arraste de arquivos do PC. |
| `CurrentFileDropHoverPage` | `FormigaPage?` | `null` (`get; internal set;`) | Página atualmente destacada (`IsFileDragHovering = true`) durante o arraste de arquivos do PC. |

Esta classe não declara eventos.

---

## Métodos

### Sanitize

```csharp
public void Sanitize()
```

- **Para que serve:**
  Inspeciona todas as referências a `FormigaView` e `FormigaPage` armazenadas no `InputState` e limpa automaticamente qualquer referência cujo componente já tenha sido descartado (`IsDisposed == true`) ou cuja página já tenha sido fechada (`IsClosed == true`).
  - Ao limpar `ResizingEmbeddedPage`, também redefine `ResizeEdges = WindowResizeEdges.None`.
  - Ao limpar `DevDragCandidateView`, também redefine `IsDevDraggingView = false`.
  - Ao limpar `DraggingCardSourceList`, também limpa `DraggingCard = null` e `DraggingCardIndex = -1`.
  - Ao limpar `ActiveDragSourceView`, também limpa `ActiveDragData = null` e `IsDraggingItem = false`.

- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

- **Como usar:**

```csharp
// Garante que nenhuma referência a views já excluídas permaneça no estado de entrada
api.Application.InputManager.State.Sanitize();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.InputManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Monitor de InputState", width: 700, height: 340);

    var monitor = api.CreateText(page, "Movimente o mouse ou clique nos controles...", x: 24, y: 24, width: 650);
    var btn = api.CreateButton(page, "Consultar InputState", x: 24, y: 80, width: 220, height: 42);

    void AtualizarMonitor()
    {
        InputState state = api.Application.InputManager.State;
        state.Sanitize();

        string resizeInfo = state.ResizingEmbeddedPage is not null
            ? $"Redimensionando ({state.ResizeEdges})"
            : "Sem resize";

        string dragInfo = state.IsDraggingItem
            ? $"Arrastando de {state.ActiveDragSourceView?.GetType().Name}"
            : "Sem drag";

        monitor.Text = $"Pos: ({state.PointerPosition.X:0}, {state.PointerPosition.Y:0}) | " +
                       $"Hover: {state.HoveredView?.GetType().Name ?? "-"} | " +
                       $"Foco: {state.FocusedView?.GetType().Name ?? "-"} | {resizeInfo} | {dragInfo}";
    }

    api.OnEvent(btn, ViewEventType.OnHover, _ => AtualizarMonitor());
    api.OnEvent(btn, ViewEventType.OnClick, _ => AtualizarMonitor());
});
```
