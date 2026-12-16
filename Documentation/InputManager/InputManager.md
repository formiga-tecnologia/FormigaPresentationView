# InputManager

- **Finalidade:** Captura e Despacho de Mouse, Teclado, Foco e Redimensionamento — traduz eventos de entrada recebidos da camada SDL3 (mouse, roda do mouse, teclado, entrada UTF-8, toque e drag-and-drop de arquivos do sistema operacional) em interações de alto nível sobre páginas, janelas internas MDI e todos os componentes do **FormigaPresentationView**.
- **Namespace:** `FormigaPresentationView.APIFormiga.InputManager`
- **Arquivo fonte:** `APIFormiga\InputManager\InputManager.cs`
- **Herança / Interfaces:** `public sealed class InputManager` (herda de `object`)

---

## Visão Geral

`InputManager` é o despachante central de interações do **FormigaPresentationView**. No loop principal da aplicação (`FormigaApplication.ProcessSdlEvents`), cada evento SDL3 (`MouseMotion`, `MouseButtonDown`, `MouseButtonUp`, `MouseWheel`, `KeyDown`, `TextInput`, `WindowMouseLeave`, `FingerDown`, `FingerMotion`, `FingerUp`, `DropPosition`, `DropFile`, `DropComplete`, etc.) é convertido em chamadas aos métodos públicos desta classe.

A classe coordena de forma integrada:

- **Hierarquia de janelas nativas e internas (MDI):** *z-order* (`BringChildToFront`), arraste pela barra de título, botões minimizar/maximizar/fechar e redimensionamento pelas bordas e cantos (`Resize = true`).
- **Overlays e menus transientes:** `FormigaToast`, `FormigaContextMenu`, `FormigaComboBox`, `FormigaDateTimePicker` e `FormigaMenuBar` (interceptam eventos antes dos controles subjacentes).
- **Seleção e edição de texto:** `FormigaInput` (incluindo tipos `Numeric` e `Password`), `FormigaRichBox` e barra de endereço do `FormigaWebBrowser`, com suporte a acentuação UTF-8, duplo clique, arraste de seleção e área de transferência (`Ctrl+A`, `Ctrl+C`, `Ctrl+X`, `Ctrl+V`).
- **Controles interativos e scrollbars arrastáveis:** `FormigaPanel` (X/Y), `FormigaRichBox`, `FormigaList`, `FormigaTableView` (X/Y), `FormigaTreeView`, `FormigaWebBrowser`, `FormigaCardList`, `FormigaSideBar` (incluindo modo flutuante), `FormigaTabGroup`, `FormigaSlider`, `FormigaToolBar`, `FormigaCheckBox`, `FormigaRadioButton`, `FormigaFilePicker`, `FormigaChart` e `FormigaChartFilter`.
- **Ciclo de foco e teclado:** `Tab` para alternar entre controles focáveis da janela ativa, `Esc` para fechar overlays ou janela interna no topo, `Enter`/`Space` para acionar controles focados e navegação direcional em listas, tabelas, árvores, abas, sliders e seletores de data.
- **Drag and Drop interno e externo:** arraste de cards em `FormigaCardList` e views com `IsDraggable = true` (limiar de `5px`), além de arraste de arquivos do sistema operacional sobre views (`AcceptFileDrop`) ou páginas (`FormigaPage.OnFileDrop`).
- **Modo Desenvolvimento (`DevMode`):** arraste livre de componentes para reposicionamento visual (limiar de `4px`), rolagem da janela inspetora e supressão de cliques normais durante o reposicionamento.

### Constantes Internas de Interação

| Constante | Valor | Uso |
| :--- | :--- | :--- |
| `DevDragThresholdPx` | `4f` | Deslocamento mínimo em pixels para iniciar arraste de componente no `DevMode`. |
| `ItemDragThresholdPx` | `5f` | Deslocamento mínimo em pixels para iniciar Drag and Drop de cards ou componentes arrastáveis. |
| `ResizeBorderThickness` | `7f` | Espessura sensível das bordas laterais/superior/inferior para redimensionar janelas internas. |
| `ResizeCornerThickness` | `15f` | Tamanho ampliado da alça no canto inferior direito para redimensionamento diagonal. |
| `DoubleClickThreshold` | `420 ms` | Intervalo máximo entre dois cliques consecutivos na mesma view para detecção de duplo clique. |

---

## Construtores

```csharp
public InputManager(
    WindowManager.WindowManager windowManager,
    EventManager eventManager,
    ThemeManager.ThemeManager themeManager,
    DevModeManager? devModeManager = null,
    IClipboardService? clipboard = null)
```

- **Parâmetros:**
  - `windowManager` (`WindowManager.WindowManager`): Gerenciador de janelas usado para mover, redimensionar, minimizar, maximizar, fechar páginas e recalcular layout.
  - `eventManager` (`EventManager`): Barramento central para despacho de `ViewEventArgs` após os eventos diretos da view.
  - `themeManager` (`ThemeManager.ThemeManager`): Fornece `CurrentTheme` (como `TitleBarHeight` e métricas tipográficas para posicionamento de caret).
  - `devModeManager` (`DevModeManager?`, padrão `null`): Gerenciador opcional do Modo Desenvolvimento para arraste de componentes e rolagem do inspetor.
  - `clipboard` (`IClipboardService?`, padrão `null`): Serviço de área de transferência para `Ctrl+C`/`Ctrl+X`/`Ctrl+V`. Quando `null`, instancia automaticamente `new SdlClipboardService()`.
- **Como usar:**

```csharp
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.InputManager;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

var layout = new LayoutEngine();
var events = new EventManager();
var theme = new ThemeManager();
var windows = new WindowManager(layout, events, theme);

var inputManager = new InputManager(windows, events, theme);
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `State` | `InputState` | `new InputState()` (`get;`) | Estado vivo da entrada (posição do ponteiro, botão pressionado, views em hover/pressed/focused, overlays abertos, barras de rolagem/sliders em arraste, redimensionamento de janela interna, DevMode e drag-and-drop). |

A classe não expõe eventos C# próprios (`event`); todos os eventos de interface são entregues primeiro via `view.RaiseDirectEvent(args)` e, se `!args.Handled && !view.IsDisposed`, via `EventManager.Dispatch(view, args)` (e `FormigaPage.RaiseFileDrop` para soltura de arquivos em página).

---

## Métodos

### HandlePointerMove

```csharp
public void HandlePointerMove(FormigaPage rootPage, float x, float y)
```

- **Para que serve:**
  Processa qualquer movimentação do ponteiro (mouse ou toque) sobre a janela nativa raiz. Sanitiza o estado (`State.Sanitize()`), atualiza `State.PointerPosition` e executa a cadeia de prioridade abaixo (retornando assim que um estado modal/ativo consumir o movimento):
  1. **Menu de contexto aberto** (`rootPage.ActiveContextMenu`): atualiza `HoveredItemIndex` e marca a página como suja.
  2. **Redimensionamento de janela interna** (`State.ResizingEmbeddedPage`): recalcula `X`, `Y`, `Width`, `Height` respeitando `MinWidth`/`MinHeight` e chama `WindowManager.ResizeEmbeddedPage`.
  3. **Arraste de janela interna pela barra de título** (`State.DraggingEmbeddedPage`): chama `WindowManager.MoveEmbeddedPage`.
  4. **Arraste de scrollbars e barra lateral flutuante:** atualiza posição de rolagem em `FormigaPanel`, `FormigaRichBox`, `FormigaSideBar` (com `MoveFloating` + `RecalculateLayout`), `FormigaList`, `FormigaTableView`, `FormigaTreeView` e `FormigaWebBrowser`.
  5. **Seleção de texto por clique e arraste** (`State.SelectingTextView`): estende a seleção até o caractere sob o ponteiro em `FormigaInput` ou `FormigaRichBox`.
  6. **Arraste de Slider** (`State.DraggingSlider`): atualiza o valor via `SetValueFromPointerX`.
  7. **Arraste no DevMode** (`DevModeManager.IsEnabled` fora da janela de ferramenta): após ultrapassar `4px`, entra em `IsDevDraggingView`, abre o inspetor se necessário e aplica a nova posição de layout ao vivo.
  8. **Drag and Drop de cards ou views arrastáveis** (`State.DragCandidateView`): após ultrapassar `5px`, dispara `OnDragStart` na origem, atualiza o alvo de soltura mais próximo (`FormigaCardList` ou view com `AllowDrop`), calcula `DropPreviewIndex` em listas de cards e dispara `OnDragOver`.
  9. **Overlays abertos:** atualiza hover em `ActiveComboBox`, `ActiveDateTimePicker` e `ActiveMenuBar` (alternando automaticamente entre menus de topo ao mover o ponteiro).
  10. **Hover normal:** atualiza destaque de scrollbars em painéis, faz *hit-test* recursivo (`HitTestView`), dispara `OnHoverExit` / `OnHover` (`UpdateHover`) e atualiza sub-hovers específicos de `FormigaMenuBar`, `FormigaToolBar`, `FormigaCardList`, `FormigaList`, `FormigaSideBar`, `FormigaTabGroup`, `FormigaTableView`, `FormigaTreeView`, `FormigaWebBrowser`, `FormigaChart` e `FormigaChartFilter`.

- **Parâmetros:**
  - `rootPage` (`FormigaPage`): Página nativa raiz que recebeu o evento de movimento.
  - `x` (`float`): Coordenada horizontal do ponteiro na janela (pixels lógicos).
  - `y` (`float`): Coordenada vertical do ponteiro na janela (pixels lógicos).

- **Retorno:** `void`.

- **Como usar:**

```csharp
// Simulando movimento do mouse em testes ou integração customizada
api.Application.InputManager.HandlePointerMove(mainPage, 240f, 120f);
```

---

### HandlePointerDown

```csharp
public void HandlePointerDown(FormigaPage rootPage, float x, float y, int clickCount = 1)
```

- **Para que serve:**
  Processa o pressionamento do botão principal do mouse (botão esquerdo) ou início de toque. Sanitiza o estado, atualiza `PointerPosition`, marca `IsPrimaryButtonDown = true` e avalia a seguinte ordem de prioridade:
  1. **Toasts ativos** (`rootPage.ActiveToasts`, do topo para a base): fecha o toast se clicado no botão de fechar ou se `DismissOnClick = true`.
  2. **Menu de contexto aberto:** executa `MenuOption.OnClick` se clicado em item habilitado (e não separador) e fecha o menu; clicar fora apenas fecha o menu.
  3. **ComboBox aberta:** seleciona o item clicado e fecha o dropdown; clicar fora fecha o dropdown.
  4. **DateTimePicker aberto:** processa navegação de mês (`PrevMonth`/`NextMonth`), ajustes de hora/minuto, botão `Today`, `Confirm` ou clique em um dia permitido do calendário (fechando automaticamente no modo `Date`).
  5. **MenuBar expandida:** executa a opção suspensa clicada, alterna/abre outro item de topo ou fecha o menu ao clicar fora.
  6. **Janelas internas (MDI)** (`TryHandleEmbeddedWindowPointerDown`, do topo para o fundo): traz a janela filha clicada para frente (`BringChildToFront`), trata botões de chrome (Fechar, Minimizar, Maximizar), inicia redimensionamento se clicado em borda/canto (`HitTestEmbeddedResizeEdges`), inicia arraste se clicado na barra de título, ou encaminha o clique para sub-janelas, scrollbars e views da janela interna.
  7. **Scrollbars de painéis da janela raiz:** inicia arraste vertical ou horizontal (saltando o thumb para o ponto clicado caso o clique seja na trilha).
  8. **Views da janela raiz** (`ActivatePointerDownOnView`): atualiza foco (`UpdateFocus`), detecta duplo clique (`clickCount >= 2` ou intervalo ≤ `420ms` na mesma view) e trata interações específicas de `FormigaMenuBar` (botões de janela, menus e duplo clique na área arrastável), `FormigaToolBar`, `FormigaInput`, `FormigaRichBox`, `FormigaSlider`, `FormigaList`, `FormigaSideBar`, `FormigaTabGroup`, `FormigaTableView`, `FormigaTreeView`, `FormigaWebBrowser`, `FormigaChart`, `FormigaChartFilter`, preparo de arraste no `DevMode`, ou preparo de Drag and Drop em `FormigaCardList` / views com `IsDraggable = true`.

- **Parâmetros:**
  - `rootPage` (`FormigaPage`): Página nativa raiz onde o clique ocorreu.
  - `x` (`float`): Coordenada horizontal do clique.
  - `y` (`float`): Coordenada vertical do clique.
  - `clickCount` (`int`, padrão `1`): Contagem de cliques reportada pelo SDL3 (`1` = clique simples, `2` = duplo clique, etc.).

- **Retorno:** `void`.

- **Como usar:**

```csharp
// Simula um duplo clique em um ponto específico da janela
api.Application.InputManager.HandlePointerDown(mainPage, 150f, 90f, clickCount: 2);
```

---

### HandlePointerUp

```csharp
public void HandlePointerUp(FormigaPage rootPage, float x, float y)
```

- **Para que serve:**
  Processa a liberação do botão principal do mouse ou término de toque. Atualiza `PointerPosition`, define `IsPrimaryButtonDown = false` e finaliza qualquer interação em andamento:
  - Encerra redimensionamento ou arraste de janela interna (`ResizingEmbeddedPage`, `DraggingEmbeddedPage`).
  - Encerra arraste de barras de rolagem (`Panel`, `RichBox`, `List`, `Table`, `Tree`, `WebBrowser`), de `SideBar` flutuante ou de `Slider`.
  - Encerra seleção de texto (`SelectingTextView`) e dispara `OnClick` na view de texto se habilitada e visível.
  - Finaliza eventual arraste do `DevMode` (impedindo que o clique de soltura acione botões acidentalmente).
  - Se houver Drag and Drop ativo (`State.IsDraggingItem`), executa `CompleteActiveItemDrag`: limpa indicadores visuais, entrega o card ou view externa para `FormigaCardList` (se aplicável), dispara `OnDrop` no alvo e `OnDragEnd` na origem.
  - Para `State.PressedView`:
    - Se for `FormigaMenuBar` com botão de janela pressionado e solto sobre o mesmo botão, aciona `MinimizePage`, `ToggleMaximizePage` ou `DeletePage`.
    - Se for `FormigaToolBar` com item pressionado e solto sobre o mesmo item habilitado, executa `OnClick`.
    - Para os demais componentes (quando não houve arraste em `DevMode`), se o ponteiro ainda estiver sobre a mesma view pressionada, executa `HandleComponentClick` (alternar `CheckBox`, selecionar `RadioButton`, abrir/fechar `ComboBox`/`DateTimePicker`, botões auxiliares de `FormigaInput`, abrir diálogo em `FormigaFilePicker`) e dispara `ViewEventType.OnClick`.
  - Ao final, sanitiza o estado e reavalia o hover atual.

- **Parâmetros:**
  - `rootPage` (`FormigaPage`): Página nativa raiz.
  - `x` (`float`): Coordenada horizontal ao soltar o botão.
  - `y` (`float`): Coordenada vertical ao soltar o botão.

- **Retorno:** `void`.

- **Como usar:**

```csharp
var input = api.Application.InputManager;
input.HandlePointerDown(mainPage, 100f, 60f);
input.HandlePointerUp(mainPage, 100f, 60f);
```

---

### HandleRightClick

```csharp
public void HandleRightClick(FormigaPage rootPage, float x, float y)
```

- **Para que serve:**
  Processa clique com o botão direito do mouse com resolução hierárquica de menu de contexto:
  1. Fecha menus transientes abertos (`CloseAllTransientMenus`).
  2. Identifica a página alvo sob `(x, y)` (`FindTargetPageAt`) e o componente clicado (`HitTestOwnViews`).
  3. **Componente clicado:** se habilitado e visível, dispara `ViewEventType.OnRightClick`. Se o handler definiu `args.ContextMenu` (ex.: via `args.ShowContextMenu(...)`), exibe esse menu e retorna; se `args.Handled` for `true`, retorna sem exibir fallback; caso contrário, se `hitView.ContextMenu` existir, exibe-o e retorna.
  4. **Painéis ancestrais (`ParentPanel`):** sobe a árvore de painéis repetindo o mesmo fluxo (`OnRightClick` → `args.ContextMenu` / `args.Handled` → `parentPanel.ContextMenu`).
  5. **Fallback da página:** se nenhum componente/painel tratou o clique, exibe `targetPage.ContextMenu ?? rootPage.ContextMenu`, se houver.

- **Parâmetros:**
  - `rootPage` (`FormigaPage`): Página nativa raiz.
  - `x` (`float`): Coordenada horizontal do clique direito.
  - `y` (`float`): Coordenada vertical do clique direito.

- **Retorno:** `void`.

- **Como usar:**

```csharp
api.Application.InputManager.HandleRightClick(mainPage, 300f, 200f);
```

---

### HandleMouseWheel

```csharp
public void HandleMouseWheel(FormigaPage rootPage, float deltaY)
public void HandleMouseWheel(FormigaPage rootPage, float deltaX, float deltaY)
```

- **Para que serve:**
  Processa rolagem da roda do mouse (vertical e/ou horizontal). A sobrecarga de 2 parâmetros delega para `HandleMouseWheel(rootPage, 0f, deltaY)`.
  Ordem de despacho:
  1. Se `rootPage.IsDevToolWindow` e `DevMode` estiver ativo, rola o inspetor via `DevModeManager.HandleInspectorScroll(deltaY)`.
  2. Se houver uma `ActiveComboBox` aberta e o ponteiro estiver sobre o dropdown, rola os itens da lista suspensa.
  3. Faz *hit-test* sob `State.PointerPosition` e rola o componente rolável diretamente sob o ponteiro:
     - `FormigaRichBox` (`-deltaY * 26f`)
     - `FormigaCardList`, `FormigaList`, `FormigaSideBar`, `FormigaTreeView` (`-deltaY * 32f`)
     - `FormigaTableView` (`-deltaX * 36f`, `-deltaY * 36f`, convertendo rolagem vertical em horizontal quando `MaxScrollY <= 0` e `MaxScrollX > 0`)
     - `FormigaWebBrowser` (`-deltaY * 42f`)
  4. Caso o componente sob o ponteiro não seja diretamente rolável, busca o `FormigaPanel` rolável mais interno naquela posição (inclusive dentro de abas ativas de `FormigaTabGroup`) e aplica `ScrollBy(-deltaX * 36f, -deltaY * 36f)` (também mapeando `deltaY` para horizontal se houver apenas overflow horizontal).

  > **Nota SDL3:** Em `FormigaApplication.ProcessSdlEvents`, segurar `Shift` enquanto gira a roda vertical já converte `Wheel.Y` em `deltaX` antes de chamar este método.

- **Parâmetros:**
  - `rootPage` (`FormigaPage`): Página nativa raiz.
  - `deltaX` (`float`): Deslocamento horizontal da roda do mouse.
  - `deltaY` (`float`): Deslocamento vertical da roda do mouse (valores positivos rolam para cima; negativos para baixo).

- **Retorno:** `void`.

- **Como usar:**

```csharp
// Rola para baixo em 3 unidades
api.Application.InputManager.HandleMouseWheel(mainPage, deltaY: -3f);

// Rola horizontalmente
api.Application.InputManager.HandleMouseWheel(mainPage, deltaX: 2f, deltaY: 0f);
```

---

### HandleTextInput

```csharp
public void HandleTextInput(FormigaPage rootPage, string? text)
```

- **Para que serve:**
  Processa entrada de texto UTF-8 vinda do evento `SDL.EventType.TextInput` (com suporte completo a teclado regional, acentuação e letras maiúsculas/minúsculas). Se `text` for nulo/vazio ou não houver view focada válida, não faz nada.
  Insere o texto conforme o tipo de `State.FocusedView`:
  - `FormigaInput` → `input.InsertText(text)`
  - `FormigaRichBox` → `richBox.InsertText(text)`
  - `FormigaWebBrowser` (quando `IsAddressFocused == true`) → `browser.InsertAddressText(text)`

- **Parâmetros:**
  - `rootPage` (`FormigaPage`): Página nativa raiz.
  - `text` (`string?`): Cadeia UTF-8 digitada pelo usuário.

- **Retorno:** `void`.

- **Como usar:**

```csharp
api.Application.InputManager.HandleTextInput(mainPage, "Olá, Formiga!");
```

---

### HandleKeyDown

```csharp
public void HandleKeyDown(FormigaPage rootPage, uint keyCode, bool ctrlHeld = false, bool shiftHeld = false)
```

- **Para que serve:**
  Processa teclas de navegação, edição de texto, atalhos de teclado e ações contextuais sobre a janela ou o componente atualmente focado (`State.FocusedView`):
  - **`Escape`:** fecha na ordem `ActiveContextMenu` → `ActiveComboBox` → `ActiveDateTimePicker` → `ActiveMenuBar`; se nenhum menu estiver aberto, fecha a janela interna mais ao topo (`GetTopMostEmbeddedPage`) via `WindowManager.DeletePage`.
  - **`Tab`:** fecha menus transientes e avança o foco ciclicamente entre todos os componentes focáveis (`!IsDisposed && IsVisible && IsEnabled && CanFocus`) da página ativa (`CycleFocus`).
  - **`FormigaInput` focado:** `Ctrl+A` (selecionar tudo), `Ctrl+V` (colar), `Ctrl+C`/`Ctrl+X` (copiar/recortar, bloqueados se for `Password` oculto), `Backspace`, `Delete`, `Left`/`Right`/`Home`/`End` (com extensão de seleção quando `shiftHeld`), `Up`/`Down` (incrementa/decrementa em `InputType.Numeric`), e `Space`/`Return` (dispara `OnKeyDown`).
  - **`FormigaRichBox` focado:** `Ctrl+A`/`C`/`X`/`V`, `Backspace`, `Delete`, `Return`/`KpEnter` (`InsertNewLine`), `Left`/`Right`/`Up`/`Down`/`Home`/`End` (com seleção via `shiftHeld`) e `Space`.
  - **`FormigaSlider` focado:** `Left`/`Down` (`Decrement`) e `Right`/`Up` (`Increment`).
  - **`FormigaComboBox` focado:** `Down`/`Up` (`SelectNext`/`SelectPrevious`) e `Return`/`Space` (abre/fecha dropdown).
  - **`FormigaList` focado:** `Down`/`Up`, `Home` (primeiro item) e `End` (último item).
  - **`FormigaTabGroup` focado:** `Right`/`Left` (orientação horizontal) ou `Down`/`Up` (orientação vertical) para alternar abas.
  - **`FormigaTableView` focado:** `Down`/`Up` (`SelectNextRow`/`SelectPreviousRow`).
  - **`FormigaWebBrowser` com `IsAddressFocused`:** `Backspace` (`BackspaceAddress`), `Return`/`KpEnter` (`NavigateFromAddressBar`), `Escape` (retira foco da barra de endereço).
  - **`FormigaDateTimePicker` focado:** `Right`/`Up` e `Left`/`Down` ajustam `±1 minuto` (modo `Time`) ou `±1 dia` (demais modos); `Return`/`Space` abre/fecha o popup.
  - **`FormigaTreeView` focado:** `Down`/`Up` (seleção visível), `Right` (expande nó), `Left` (encolhe nó ou sobe ao pai), `Return`/`Space` (alterna expansão).
  - **`Return` ou `Space` em qualquer outra view focada:** alterna `FormigaCheckBox`, seleciona `FormigaRadioButton` e dispara `ViewEventType.OnClick`.
  - **Qualquer outra tecla em view focada:** dispara `ViewEventType.OnKeyDown` levando `keyCode`.

- **Parâmetros:**
  - `rootPage` (`FormigaPage`): Página nativa raiz.
  - `keyCode` (`uint`): Código da tecla SDL3 (`(uint)SDL.Keycode.*`).
  - `ctrlHeld` (`bool`, padrão `false`): Indica se a tecla `Ctrl` está pressionada.
  - `shiftHeld` (`bool`, padrão `false`): Indica se a tecla `Shift` está pressionada.

- **Retorno:** `void`.

- **Como usar:**

```csharp
using SDL3;

// Pressiona Tab para mover o foco ao próximo controle
api.Application.InputManager.HandleKeyDown(mainPage, (uint)SDL.Keycode.Tab);

// Envia Ctrl+A para o campo de texto focado
api.Application.InputManager.HandleKeyDown(mainPage, (uint)SDL.Keycode.A, ctrlHeld: true);
```

---

### HandleWindowMouseLeave

```csharp
public void HandleWindowMouseLeave()
```

- **Para que serve:**
  Sanitiza o estado de entrada e limpa o estado de hover atual (`UpdateHover(null, State.PointerPosition)`), disparando `ViewEventType.OnHoverExit` no componente que estava destacado. Invocado quando o SDL3 emite `SDL.EventType.WindowMouseLeave`.

- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

- **Como usar:**

```csharp
api.Application.InputManager.HandleWindowMouseLeave();
```

---

### HandleExternalFileDragOver

```csharp
public void HandleExternalFileDragOver(FormigaPage rootPage, float x, float y)
```

- **Para que serve:**
  Atualiza o feedback visual enquanto o usuário arrasta arquivos do sistema operacional sobre a janela. Localiza a página alvo (`FindTargetPageAt`) e o componente ancestral mais próximo com `AcceptFileDrop = true` (`FindNearestFileDropView`), atualiza as flags `FormigaView.IsFileDragOver` e `FormigaPage.IsFileDragHovering`, marca páginas afetadas como sujas e dispara `ViewEventType.OnFileDragOver` na view alvo, se houver.

- **Parâmetros:**
  - `rootPage` (`FormigaPage`): Página nativa raiz sob o cursor.
  - `x` (`float`): Coordenada horizontal do cursor durante o arraste externo.
  - `y` (`float`): Coordenada vertical do cursor durante o arraste externo.

- **Retorno:** `void`.

- **Como usar:**

```csharp
api.Application.InputManager.HandleExternalFileDragOver(mainPage, 220f, 180f);
```

---

### HandleExternalFileDragLeave

```csharp
public void HandleExternalFileDragLeave()
```

- **Para que serve:**
  Limpa completamente o estado visual de arraste de arquivos externos: redefine `IsFileDragOver = false` em `State.CurrentFileDropHoverView` e `IsFileDragHovering = false` (com `MarkDirty()`) em `State.CurrentFileDropHoverPage`, zerando ambas as referências no `InputState`.

- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

- **Como usar:**

```csharp
api.Application.InputManager.HandleExternalFileDragLeave();
```

---

### HandleExternalFilesDropped

```csharp
public FileDropEventArgs HandleExternalFilesDropped(FormigaPage rootPage, IEnumerable<string> filePaths, float x, float y)
```

- **Para que serve:**
  Processa arquivos soltos do sistema operacional (Drag and Drop) sobre a janela:
  1. Valida `rootPage` e `filePaths` contra `null`, sanitiza o estado e limpa destaques visuais (`HandleExternalFileDragLeave`).
  2. Converte os caminhos válidos em `FormigaFileInfo`.
  3. Identifica `targetPage` e a view alvo mais próxima com `AcceptFileDrop = true` (`dropView`).
  4. Se houver `dropView` e arquivos:
     - Se `dropView` for `FormigaFilePicker`, aplica os arquivos via `picker.ApplyReceivedFiles(files, "Drag and Drop")` separando aceitos e rejeitados.
     - Caso contrário, se `dropView.AcceptedFileExtensions` possuir extensões configuradas, filtra os arquivos (suportando `*`, `.*`, com ou sem ponto inicial, sem diferenciar maiúsculas/minúsculas).
     - Se houver arquivos aceitos, dispara `ViewEventType.OnFileDrop` diretamente na view e no `EventManager`. Marca `handled = true` se `viewArgs.Handled` ou se o alvo for um `FormigaFilePicker`.
  5. Monta `FileDropEventArgs` com `TargetPage`, `TargetView`, `DropPosition`, `Files`, `RejectedFiles` e `Handled`.
  6. Se `!pageArgs.Handled && files.Count > 0`, propaga para `targetPage.RaiseFileDrop(pageArgs)` e, se ainda não tratado e `targetPage != rootPage`, para `rootPage.RaiseFileDrop(pageArgs)`.
  7. Marca `rootPage.MarkDirty()` e retorna o `FileDropEventArgs`.

- **Parâmetros:**
  - `rootPage` (`FormigaPage`): Página nativa raiz onde os arquivos foram soltos.
  - `filePaths` (`IEnumerable<string>`): Caminhos absolutos dos arquivos enviados pelo sistema operacional.
  - `x` (`float`): Coordenada horizontal da soltura.
  - `y` (`float`): Coordenada vertical da soltura.

- **Retorno:**
  - `FileDropEventArgs`: Resultado consolidado contendo os arquivos aceitos, os rejeitados, a página/view alvo e se o evento foi tratado.

- **Como usar:**

```csharp
FileDropEventArgs dropResult = api.Application.InputManager.HandleExternalFilesDropped(
    mainPage,
    new[] { @"C:\temp\relatorio.pdf", @"C:\temp\foto.png" },
    x: 200f,
    y: 160f);

Console.WriteLine($"Aceitos: {dropResult.Files.Count}, Rejeitados: {dropResult.RejectedFiles.Count}");
```

---

### SanitizeState

```csharp
public void SanitizeState()
```

- **Para que serve:**
  Atalho que delega diretamente para `State.Sanitize()`, removendo referências pendentes a componentes descartados (`IsDisposed`) ou páginas já fechadas (`IsClosed`). É invocado periodicamente pelo `LifecycleCleanupService` e no início dos principais manipuladores de entrada.

- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

- **Como usar:**

```csharp
api.Application.InputManager.SanitizeState();
```

---

### HitTestEmbeddedResizeEdges

```csharp
public static WindowResizeEdges HitTestEmbeddedResizeEdges(FormigaPage embeddedPage, float x, float y, float titleBarHeight)
```

- **Para que serve:**
  Testa se o ponto `(x, y)` encontra-se sobre alguma borda ou canto redimensionável de uma janela interna (`embeddedPage`).
  - Retorna `WindowResizeEdges.None` imediatamente se `!embeddedPage.IsEmbeddedChild || !embeddedPage.Resizable || embeddedPage.DisplayMode != WindowDisplayMode.Normal`.
  - Expande a caixa externa (`GetOuterBounds(titleBarHeight)`) em `3px` para cada lado para facilitar a captura da borda pelo cursor.
  - Prioriza uma área ampliada de `15x15px` no canto inferior direito retornando `WindowResizeEdges.Right | WindowResizeEdges.Bottom`.
  - Caso contrário, combina as flags `Left`, `Right`, `Top` e `Bottom` dentro de uma faixa de `7px` a partir de cada borda.

- **Parâmetros:**
  - `embeddedPage` (`FormigaPage`): Janela interna filha a testar.
  - `x` (`float`): Coordenada horizontal do ponteiro.
  - `y` (`float`): Coordenada vertical do ponteiro.
  - `titleBarHeight` (`float`): Altura atual da barra de título (normalmente `ThemeManager.CurrentTheme.TitleBarHeight`).

- **Retorno:**
  - `WindowResizeEdges`: Combinação bitwise das bordas atingidas, ou `WindowResizeEdges.None`.

- **Como usar:**

```csharp
float titleH = api.Application.ThemeManager.CurrentTheme.TitleBarHeight;
WindowResizeEdges edges = InputManager.HitTestEmbeddedResizeEdges(childPage, mouseX, mouseY, titleH);

if ((edges & WindowResizeEdges.Right) != 0 && (edges & WindowResizeEdges.Bottom) != 0)
{
    Console.WriteLine("Cursor sobre o canto inferior direito de redimensionamento.");
}
```

---

## Exemplo Completo

O exemplo abaixo mostra uma aplicação interativa exercitando mouse, teclado, foco, clique direito, arraste de janelas internas e inspeção do `InputManager` / `InputState`:

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.InputManager;
using SDL3;

FormigaAPI.Run(api =>
{
    var mainPage = api.CreatePage("Demonstração InputManager", width: 860, height: 540);

    var status = api.CreateText(mainPage, "Interaja com o campo, botões ou janela interna.", x: 24, y: 20, width: 800);

    var inputNome = api.CreateTextBox(mainPage, new InputOptions
    {
        X = 24,
        Y = 64,
        Width = 300,
        Height = 40,
        Placeholder = "Digite algo e pressione Enter..."
    });

    api.OnEvent(inputNome, ViewEventType.OnKeyDown, args =>
    {
        if (args.KeyCode == (uint)SDL.Keycode.Return)
        {
            status.Text = $"Enter pressionado em '{inputNome.Value}' | Focado: {api.Application.InputManager.State.FocusedView?.GetType().Name}";
        }
    });

    // Janela interna redimensionável e arrastável gerenciada pelo InputManager
    var childPage = api.CreatePage(
        "Janela Interna MDI",
        width: 360,
        height: 220,
        outside: false,
        parent: mainPage,
        resize: true);

    api.CreateText(childPage, "Arraste minha barra de título ou redimensione pelas bordas!", x: 16, y: 16, width: 320);

    api.CreateButton(mainPage, "Inspecionar Estado de Entrada", x: 344, y: 64, width: 230, height: 40, onClick: () =>
    {
        InputState st = api.Application.InputManager.State;
        status.Text = $"Ponteiro: ({st.PointerPosition.X:0}, {st.PointerPosition.Y:0}) | " +
                      $"Hover: {st.HoveredView?.GetType().Name ?? "Nenhum"} | " +
                      $"Foco: {st.FocusedView?.GetType().Name ?? "Nenhum"}";
    });
});
```
