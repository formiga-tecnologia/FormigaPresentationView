# FormigaPage

- **Finalidade:** Representar uma janela (principal ou secundária, nativa ou embarcada) no framework Formiga, gerenciando sua árvore de componentes, filhas, notificações toast, menu de contexto, dimensões, estado de exibição e eventos reativos.
- **Namespace:** `FormigaPresentationView.APIFormiga.WindowManager`
- **Arquivo fonte:** `APIFormiga/WindowManager/FormigaPage.cs`
- **Herança / Interfaces:** `public sealed class FormigaPage : IDisposable`

---

## Visão Geral

`FormigaPage` modela cada janela da aplicação. Ela pode operar em dois modos:
- **Janela Nativa (`IsNativeWindow == true`)**: ocorre quando é a janela principal (`IsMainWindow == true`) ou uma janela secundária criada com `Outside = true`. Recebe um `NativeWindowHost` (janela real SDL3).
- **Janela Interna Embarcada (`IsEmbeddedChild == true`)**: ocorre quando `!IsMainWindow && !Outside && Parent is not null`. É desenhada e manipulada dentro da área útil de sua janela pai, com sua própria barra de título, botões de minimizar/maximizar/fechar e animação suave de entrada (`TransitionProgress` inicia em `0f`).

Alterações em propriedades como `Title`, `Width`, `Height`, `Resizable`, `DisplayMode`, `HideStandartMenu`, `BackgroundColor` e `Style` são **reativas em tempo de execução**: disparam eventos internos sincronizados com o `NativeWindowHost` (quando nativa) e chamam `MarkDirty()` para redesenho imediato.

---

## Construtores

### `FormigaPage(PageOptions options, bool isMainWindow, bool defaultHideStandartMenu = false)`

```csharp
public FormigaPage(PageOptions options, bool isMainWindow, bool defaultHideStandartMenu = false)
```

- **Parâmetros:**
  - `options` (`PageOptions`): Configurações iniciais da janela (lança `ArgumentNullException` se nulo).
  - `isMainWindow` (`bool`): Indica se a janela será a janela principal da aplicação (quando `true`, `Parent` é forçado para `null`).
  - `defaultHideStandartMenu` (`bool`, padrão `false`): Valor padrão herdado para `HideStandartMenu` quando `options.HideStandartMenu` é `null` (ignorado quando `options.IsDevToolWindow == true`).
- **Observação:** Em uso normal, páginas devem ser criadas via `FormigaAPI.CreatePage(...)` ou `WindowManager.CreatePage(...)` para garantir registro, cálculo de layout e associação com o host nativo.

```csharp
var page = api.CreatePage(new PageOptions { Title = "Editor", Width = 900, Height = 600 });
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Id` | `Guid` | `Guid.NewGuid()` (`get;`) | Identificador único da página. |
| `IsMainWindow` | `bool` | Definido no construtor (`get; internal set;`) | Indica se esta é a janela principal da aplicação. |
| `IsDevToolWindow` | `bool` | `options.IsDevToolWindow` (`get; internal set;`) | Indica se esta janela pertence às ferramentas de desenvolvimento (`DevMode`). |
| `IsSplashScreen` | `bool` | `options.IsSplashScreen` (`get; internal set;`) | Indica se esta janela é uma tela de inicialização (`SplashScreen`). |
| `Outside` | `bool` | `options.Outside` (`get;`) | Quando `true`, janelas secundárias operam como janela nativa independente fora da janela pai. |
| `Resizable` | `bool` | `options.Resizable` (`get; set;`) | Indica se a janela pode ser redimensionada (atualiza em tempo real via `ResizableChanged` e `MarkDirty()`). |
| `Resize` | `bool` | Alias de `Resizable` (`get; set;`) | Alias conveniente para a propriedade `Resizable`. |
| `HideStandartMenu` | `bool` | `options.HideStandartMenu` ou herdado (`get; set;`) | Oculta a barra de título padrão do SO em janelas nativas e integra controles + arraste no `FormigaMenuBar`. Atualiza em tempo real. |
| `MinWidth` | `int` | `Math.Max(180, options.MinWidth)` (`get; set;`, padrão `220`) | Largura mínima permitida ao redimensionar a janela. |
| `MinHeight` | `int` | `Math.Max(90, options.MinHeight)` (`get; set;`, padrão `140`) | Altura mínima permitida ao redimensionar a janela. |
| `DimParentBackdrop` | `bool` | `options.DimParentBackdrop` (`get; set;`) | Escurece levemente o fundo da janela pai quando aberta como janela interna. |
| `Parent` | `FormigaPage?` | `null` para principal ou `options.Parent` (`get; internal set;`) | Referência à janela pai (nula na janela principal). |
| `IsEmbeddedChild` | `bool` | Calculado (`get;`) | `true` quando `!IsMainWindow && !Outside && Parent is not null`. |
| `IsNativeWindow` | `bool` | Calculado (`get;`) | `true` quando `IsMainWindow || Outside`. |
| `Title` | `string` | `options.Title` (`get; set;`) | Título da janela (atualiza imediatamente o título nativo/interno ao ser alterado). |
| `X` | `float` | `options.X ?? 0f` (`get; set;`) | Posição X (para janelas internas, relativa à janela pai; ignora variações `< 0.01f`). |
| `Y` | `float` | `options.Y ?? 0f` (`get; set;`) | Posição Y (para janelas internas, relativa à janela pai; ignora variações `< 0.01f`). |
| `Width` | `int` | `Math.Max(180, options.Width)` (`get; set;`) | Largura atual em pixels lógicos (mínimo fixo `180`; marca `NeedsLayout = true` e dispara `SizeChanged`). |
| `Height` | `int` | `Math.Max(90, options.Height)` (`get; set;`) | Altura atual em pixels lógicos (mínimo fixo `90`; marca `NeedsLayout = true` e dispara `SizeChanged`). |
| `DisplayMode` | `WindowDisplayMode` | `options.DisplayMode` (`get; set;`) | Estado de exibição atual (`Normal`, `Maximized` ou `Minimized`). Dispara `DisplayModeChanged` e `MarkDirty()`. |
| `BackgroundColor` | `FormigaColor?` | `options.BackgroundColor` (`get; set;`) | Cor de fundo personalizada da janela (`null` usa a cor do tema ativo). |
| `Style` | `ViewStyle?` | `options.Style` (`get; set;`) | Sobrescrita de estilo aplicada à página. |
| `TransitionProgress` | `float` | `0f` se interna, `1f` caso contrário (`get; internal set;`) | Progresso da animação de abertura/transição da janela (`0..1`). |
| `IsClosed` | `bool` | `false` (`get; private set;`) | Indica se a janela já foi encerrada (`Dispose()` chamado). |
| `IsDirty` | `bool` | `true` (`get; internal set;`) | Indica se a janela precisa ser redesenhada no próximo quadro. |
| `NeedsLayout` | `bool` | `true` (`get; internal set;`) | Indica se os componentes da janela precisam ter o layout recalculado. |
| `Views` | `IReadOnlyList<FormigaView>` | Lista interna (`get;`) | Lista somente leitura dos componentes visuais de primeiro nível desta página. |
| `ChildPages` | `IReadOnlyList<FormigaPage>` | Lista interna (`get;`) | Lista somente leitura das janelas filhas (ordenadas por Z-order para janelas internas). |
| `ContextMenu` | `FormigaContextMenu?` | `null` (`get; set;`) | Menu de contexto padrão exibido ao clicar com o botão direito nesta página. |
| `ActiveContextMenu` | `FormigaContextMenu?` | `null` (`get; internal set;`) | Menu de contexto atualmente aberto sobre esta janela raiz, se houver. |
| `ActiveToasts` | `IReadOnlyList<FormigaToast>` | Lista interna (`get;`) | Notificações toast atualmente ativas sobre esta janela. |
| `IsFileDragHovering` | `bool` | `false` (`get; internal set;`) | Indica se arquivos do SO estão sendo arrastados sobre esta janela. |
| `RestoreBounds` (`internal`) | `RectF?` | `null` (`internal get; internal set;`) | Retângulo salvo antes de maximizar uma janela interna, usado ao restaurá-la. |

### Eventos

| Nome | Assinatura / Tipo | Visibilidade | Descrição |
| --- | --- | --- | --- |
| `Closed` | `Action<FormigaPage>?` | `public` | Disparado quando a página é fechada e descartada (`Dispose()`). |
| `LayoutRecalculated` | `Action<FormigaPage>?` | `public` | Disparado após o `WindowManager` concluir o recálculo responsivo de layout da janela. |
| `OnFileDrop` | `Action<FileDropEventArgs>?` | `public` | Disparado quando arquivos do sistema operacional são soltos (Drag and Drop) sobre esta página. |
| `TitleChanged` | `Action<FormigaPage>?` | `internal` | Notifica `NativeWindowHost` quando `Title` é alterado. |
| `SizeChanged` | `Action<FormigaPage>?` | `internal` | Notifica `NativeWindowHost` quando `Width` ou `Height` é alterado programaticamente. |
| `ResizableChanged` | `Action<FormigaPage>?` | `internal` | Notifica `NativeWindowHost` quando `Resizable` é alterado. |
| `DisplayModeChanged` | `Action<FormigaPage>?` | `internal` | Notifica `NativeWindowHost` quando `DisplayMode` é alterado. |
| `HideStandartMenuChanged` | `Action<FormigaPage>?` | `internal` | Notifica `NativeWindowHost` quando `HideStandartMenu` é alterado. |
| `MinimizeRequested` | `Action<FormigaPage>?` | `internal` | Solicita minimização nativa mesmo se `_displayMode` já estiver como `Minimized`. |
| `Invalidated` | `Action<FormigaPage>?` | `internal` | Disparado sempre que `MarkDirty()` é chamado em uma página aberta. |

---

## Métodos

### `GetOuterBounds`

```csharp
public RectF GetOuterBounds(float titleBarHeight)
```

- **Para que serve:** Calcula o retângulo externo da janela interna em coordenadas relativas à janela pai. Quando `DisplayMode == WindowDisplayMode.Minimized`, a altura efetiva é reduzida para `titleBarHeight`.
- **Parâmetros:** `titleBarHeight` (`float`) — altura da barra de título definida pelo tema atual.
- **Retorno:** `RectF` com `(X, Y, Width, effectiveHeight)`.
- **Como usar:**

```csharp
float titleH = api.Application.ThemeManager.CurrentTheme.TitleBarHeight;
RectF bounds = childPage.GetOuterBounds(titleH);
```

---

### `GetTitleBarRect`

```csharp
public RectF GetTitleBarRect(float titleBarHeight)
```

- **Para que serve:** Retorna o retângulo ocupado pela barra de título de uma janela interna nas coordenadas do pai.
- **Parâmetros:** `titleBarHeight` (`float`) — altura da barra de título.
- **Retorno:** `RectF` com `(X, Y, Width, titleBarHeight)`.
- **Como usar:**

```csharp
RectF titleBar = childPage.GetTitleBarRect(34f);
```

---

### `GetClientRect`

```csharp
public RectF GetClientRect(float titleBarHeight)
```

- **Para que serve:** Calcula a área útil interna onde os componentes da janela são posicionados. Em janelas nativas, retorna `(0, 0, Width, Height)`. Em janelas internas embarcadas, desconta `titleBarHeight` no topo (e retorna altura `0` quando `DisplayMode == WindowDisplayMode.Minimized`).
- **Parâmetros:** `titleBarHeight` (`float`) — altura da barra de título.
- **Retorno:** `RectF` representando a área útil de layout.
- **Como usar:**

```csharp
RectF client = mainPage.GetClientRect(api.Application.ThemeManager.CurrentTheme.TitleBarHeight);
```

---

### `AddView`

```csharp
public void AddView(FormigaView view)
```

- **Para que serve:** Adiciona um componente visual à página (ignorando se a página estiver fechada, se a view estiver descartada ou se já estiver na lista). Sincroniza `OwnerPage` recursivamente para contêineres (`FormigaPanel`, `FormigaSideBar`, `FormigaTabGroup`), define `NeedsLayout = true` e chama `MarkDirty()`.
- **Parâmetros:** `view` (`FormigaView`) — componente a adicionar (lança `ArgumentNullException` se nulo).
- **Retorno:** `void`.
- **Como usar:**

```csharp
var label = new FormigaText(new TextOptions { Text = "Adicionado diretamente", X = 20, Y = 20 });
mainPage.AddView(label);
```

---

### `EnumerateAllViews`

```csharp
public IEnumerable<FormigaView> EnumerateAllViews()
```

- **Para que serve:** Enumera recursivamente todos os componentes não descartados da página, percorrendo também filhos de `FormigaPanel`, `FormigaSideBar` e os painéis de conteúdo de cada guia em `FormigaTabGroup`.
- **Parâmetros:** Nenhum.
- **Retorno:** `IEnumerable<FormigaView>`.
- **Como usar:**

```csharp
int totalViews = mainPage.EnumerateAllViews().Count();
```

---

### `RemoveView`

```csharp
public bool RemoveView(FormigaView view)
```

- **Para que serve:** Remove um componente de primeiro nível da lista `_views` da página, marcando `NeedsLayout = true` e `MarkDirty()`. (Para remover e também limpar eventos/estilos e descartar o componente, prefira `FormigaAPI.DeleteView` ou `WindowManager.DeleteView`.)
- **Parâmetros:** `view` (`FormigaView`) — componente a remover.
- **Retorno:** `bool` — `true` se o componente estava presente e foi removido.
- **Como usar:**

```csharp
bool removed = mainPage.RemoveView(label);
```

---

### `MarkDirty`

```csharp
public void MarkDirty()
```

- **Para que serve:** Marca a janela como suja (`IsDirty = true`) para que seja redesenhada no próximo quadro do loop principal e dispara o evento interno `Invalidated`. Se a página for embarcada (`IsEmbeddedChild`), propaga recursivamente `Parent?.MarkDirty()` até a janela nativa raiz. Não faz nada se `IsClosed` for `true`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
mainPage.MarkDirty();
```

---

### `GetRootNativePage`

```csharp
public FormigaPage GetRootNativePage()
```

- **Para que serve:** Sobe na hierarquia de `Parent` enquanto `IsEmbeddedChild` for verdadeiro até encontrar e retornar a janela nativa raiz que hospeda esta página.
- **Parâmetros:** Nenhum.
- **Retorno:** `FormigaPage` — a página nativa raiz (ou a própria instância caso já seja nativa).
- **Como usar:**

```csharp
FormigaPage nativeRoot = modalPage.GetRootNativePage();
```

---

### `AddToast`

```csharp
public void AddToast(FormigaToast toast)
```

- **Para que serve:** Adiciona uma notificação `FormigaToast` à janela nativa raiz (`GetRootNativePage()`) que hospeda esta página (evitando duplicatas) e chama `MarkDirty()` no host.
- **Parâmetros:** `toast` (`FormigaToast`) — notificação a exibir (lança `ArgumentNullException` se nulo).
- **Retorno:** `void`.
- **Como usar:**

```csharp
mainPage.AddToast(new FormigaToast(new ToastOptions { Title = "Info", Message = "Salvo!" }));
```

---

### `RemoveToast`

```csharp
public bool RemoveToast(FormigaToast toast)
```

- **Para que serve:** Remove uma notificação toast da janela nativa raiz e a marca como suja caso a remoção ocorra.
- **Parâmetros:** `toast` (`FormigaToast`).
- **Retorno:** `bool` — `true` se o toast estava ativo e foi removido.
- **Como usar:**

```csharp
mainPage.RemoveToast(toast);
```

---

### `Dispose`

```csharp
public void Dispose()
```

- **Para que serve:** Marca `IsClosed = true` (de forma idempotente), fecha e limpa `ActiveContextMenu` e `ContextMenu`, limpa `_activeToasts`, descarta todos os componentes em `_views`, dispara o evento `Closed` e remove todos os delegados de eventos para evitar vazamentos de memória.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
// Normalmente chamado pelo WindowManager.DeletePage(page)
api.DeletePage(modalPage);
```

---

### Métodos Internos Relevantes (`internal`)

| Assinatura | Para que serve |
| --- | --- |
| `internal void RegisterChild(FormigaPage child)` | Registra uma janela filha em `_childPages` e chama `MarkDirty()`. |
| `internal void UnregisterChild(FormigaPage child)` | Remove uma janela filha de `_childPages` e chama `MarkDirty()`. |
| `internal void BringChildToFront(FormigaPage child)` | Move a janela filha para o final de `_childPages` (topo do Z-order) e marca a página como suja. |
| `internal void SyncNativeSize(int width, int height)` | Atualiza `_width`/`_height` com dimensões vindas do SO sem disparar `SizeChanged` (evitando loops de redimensionamento). |
| `internal void SyncNativeDisplayMode(WindowDisplayMode mode)` | Atualiza `_displayMode` vindo de eventos nativos do SO sem disparar `DisplayModeChanged`. |
| `internal void RequestNativeMinimize()` | Solicita minimização nativa mesmo quando `_displayMode` já estiver marcado como `Minimized` (disparando `MinimizeRequested`). |
| `internal bool AdvanceToasts(float dt)` | Avança o temporizador e o fade-out de todos os toasts ativos, removendo os expirados. |
| `internal void RaiseFileDrop(FileDropEventArgs args)` | Dispara o evento `OnFileDrop` se a página não estiver fechada. |
| `internal void RaiseLayoutRecalculated()` | Dispara o evento `LayoutRecalculated`. |

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

FormigaAPI.Run(api =>
{
    FormigaPage page = api.CreatePage("Demo FormigaPage", width: 760, height: 420);

    var info = api.CreateText(page, $"Tamanho inicial: {page.Width}x{page.Height}", x: 24, y: 24, width: 640);

    page.LayoutRecalculated += p =>
    {
        info.Text = $"Título: {p.Title} | Dimensões: {p.Width}x{p.Height} | Modo: {p.DisplayMode}";
    };

    page.OnFileDrop += args =>
    {
        api.ShowToast(page, $"Soltos {args.Files.Count} arquivo(s) em ({args.X:0}, {args.Y:0})");
    };

    page.Closed += p => Console.WriteLine($"Janela '{p.Title}' encerrada.");

    api.CreateButton(page, "Alterar Título e Cor", x: 24, y: 80, width: 220, onClick: () =>
    {
        page.Title = "Título Atualizado em Tempo Real";
        page.BackgroundColor = FormigaColor.FromHex("#0F172A");
    });

    api.CreateButton(page, "Maximizar / Restaurar", x: 260, y: 80, width: 220, onClick: () =>
    {
        page.DisplayMode = page.DisplayMode == WindowDisplayMode.Maximized
            ? WindowDisplayMode.Normal
            : WindowDisplayMode.Maximized;
    });
});
```
