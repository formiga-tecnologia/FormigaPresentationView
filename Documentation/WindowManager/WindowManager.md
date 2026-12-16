# WindowManager

- **Finalidade:** Gerenciador central de janelas do framework Formiga, responsável pelo ciclo de vida da janela principal e de todas as janelas secundárias (embarcadas ou independentes), fechamento em cascata, movimentação/redimensionamento contido no pai e recálculo responsivo de layout.
- **Namespace:** `FormigaPresentationView.APIFormiga.WindowManager`
- **Arquivo fonte:** `APIFormiga/WindowManager/WindowManager.cs`
- **Herança / Interfaces:** `public sealed class WindowManager` (herda de `object`)

---

## Visão Geral

`WindowManager` coordena todas as `FormigaPage` da aplicação. Ele colabora diretamente com `LayoutEngine`, `EventManager` e `ThemeManager` para garantir:

- **Hierarquia pai/filho**: a primeira janela comum criada torna-se automaticamente `MainPage`. Janelas secundárias recebem `MainPage` como `Parent` por padrão caso `options.Parent` não seja informado.
- **Janelas internas embarcadas (`Outside = false`)**: centralização automática em cascata (+22 px por filha) quando `X`/`Y` não são especificados, movimentação e redimensionamento estritamente contidos nos limites úteis da janela pai, além de alternância entre estados Normal, Maximizado e Minimizado.
- **Fechamento seguro em cascata**: `DeletePage` fecha primeiro todas as filhas em pós-ordem, cancela inscrições de eventos e estilos de todos os componentes (inclusive dentro de painéis, sidebars e abas) e, ao fechar `MainPage`, encerra todas as páginas remanescentes e dispara `MainPageClosed`.
- **Recálculo recursivo de layout**: calcula os retângulos de todos os componentes (incluindo `FormigaPanel`, `FormigaSideBar`, `FormigaTabGroup`, listas, tabelas, árvores, cards e navegador web), menus de contexto ativos e páginas filhas embarcadas.

É acessível em tempo de execução via `api.Application.WindowManager`.

---

## Construtores

### `WindowManager(LayoutEngine layoutEngine, EventManager eventManager, ThemeManager themeManager)`

```csharp
public WindowManager(
    LayoutEngine layoutEngine,
    EventManager eventManager,
    ThemeManager.ThemeManager themeManager)
```

- **Parâmetros:**
  - `layoutEngine` (`LayoutEngine`): Motor de cálculo de retângulos e contenção dentro do pai.
  - `eventManager` (`EventManager`): Gerenciador usado para revogar assinaturas ao remover views ou páginas.
  - `themeManager` (`ThemeManager`): Provedor do tema atual (ex.: `TitleBarHeight`) e registro de estilos a limpar ao descartar views.

```csharp
var wm = api.Application.WindowManager; // Instanciado automaticamente pela FormigaApplication
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `MainPage` | `FormigaPage?` | `null` (`get; private set;`) | Referência à janela principal atualmente aberta da aplicação. |
| `DefaultHideStandartMenu` | `bool` | `false` (`get; set;`) | Valor padrão de `FormigaPage.HideStandartMenu` herdado por novas janelas nativas quando `PageOptions.HideStandartMenu` é `null`. |
| `OpenPages` | `IReadOnlyList<FormigaPage>` | Lista vazia (`get;`) | Coleção somente leitura de todas as páginas atualmente abertas. |

### Eventos

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `PageCreated` | `event Action<FormigaPage>?` | Disparado logo após uma nova página ser criada, registrada e ter seu layout inicial calculado. |
| `PageClosed` | `event Action<FormigaPage>?` | Disparado quando uma página é encerrada e descartada em `DeletePage`. |
| `MainPageClosed` | `event Action?` | Disparado quando a janela principal é fechada, sinalizando o encerramento da aplicação. |

---

## Métodos

### `CreatePage`

```csharp
public FormigaPage CreatePage(PageOptions options)
```

- **Para que serve:** Cria, registra e calcula o layout inicial de uma nova `FormigaPage`.
  - Se não for `IsSplashScreen` nem `IsDevToolWindow` e não houver `MainPage` aberta, marca a página como `MainPage`.
  - Para páginas secundárias (não-splash) com `options.Parent == null`, associa automaticamente `MainPage` como pai.
  - Para janelas internas embarcadas sem `X`/`Y` definidos, centraliza na área útil do pai com deslocamento em cascata de `22px` por janela interna existente e aplica contenção (`ClampInsideParent`).
  - Registra a página em `OpenPages`, executa `RecalculateLayout(page)` e dispara `PageCreated`.
- **Parâmetros:** `options` (`PageOptions`) — configurações da janela (não pode ser `null`).
- **Retorno:** `FormigaPage`.
- **Exceções:** `InvalidOperationException` caso tente criar uma janela filha dentro de uma janela pai já encerrada (`Parent.IsClosed`).
- **Como usar:**

```csharp
FormigaPage sub = api.Application.WindowManager.CreatePage(new PageOptions
{
    Title = "Relatório",
    Width = 520,
    Height = 360
});
```

---

### `DeletePage`

```csharp
public void DeletePage(FormigaPage page)
```

- **Para que serve:** Encerra a página informada e, recursivamente em pós-ordem, todas as suas `ChildPages`. Para cada página encerrada: revoga todos os eventos no `EventManager` e estilos no `ThemeManager` de todas as views (via `EnumerateAllViews()`), desregistra do `Parent`, remove de `OpenPages`, chama `page.Dispose()`, enfileira na fila interna de descarte (`_disposedQueue`) e dispara `PageClosed`. Se `page.IsMainWindow` for `true`, fecha também todas as páginas remanescentes, zera `MainPage` e dispara `MainPageClosed`.
- **Parâmetros:** `page` (`FormigaPage`) — página a encerrar (ignora se já estiver fechada).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.DeletePage(sub);
```

---

### `DeleteView`

```csharp
public bool DeleteView(FormigaView view)
```

- **Para que serve:** Remove um componente de seu `ParentPanel` ou de sua `OwnerPage`, revogando imediatamente eventos e estilos no `EventManager` e `ThemeManager` (inclusive recursivamente para todos os descendentes caso `view` seja `FormigaPanel`, `FormigaSideBar` ou `FormigaTabGroup`), chama `view.Dispose()` e marca a página proprietária como suja (`owner?.MarkDirty()`).
- **Parâmetros:** `view` (`FormigaView`) — componente a remover.
- **Retorno:** `bool` — `true` se o componente foi efetivamente removido de seu contêiner (retorna `false` se já estava descartado).
- **Como usar:**

```csharp
bool removed = api.Application.WindowManager.DeleteView(myButton);
```

---

### `MoveEmbeddedPage`

```csharp
public void MoveEmbeddedPage(FormigaPage page, float targetX, float targetY)
```

- **Para que serve:** Move uma janela interna embarcada (`IsEmbeddedChild == true`, não maximizada) para as coordenadas `(targetX, targetY)`, mantendo-a estritamente dentro dos limites da área útil da janela pai (`ClampInsideParent`), e recalcula seu layout.
- **Parâmetros:** `page` (`FormigaPage`), `targetX` (`float`), `targetY` (`float`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.MoveEmbeddedPage(childPage, 40f, 40f);
```

---

### `ResizeEmbeddedPage`

```csharp
public void ResizeEmbeddedPage(FormigaPage page, float targetX, float targetY, float targetWidth, float targetHeight)
```

- **Para que serve:** Redimensiona e reposiciona uma janela interna embarcada (quando `Resizable == true` e `DisplayMode == WindowDisplayMode.Normal`), respeitando `MinWidth`, `MinHeight` e os limites da área útil da janela pai. Recalcula o layout e marca a página como suja.
- **Parâmetros:** `page` (`FormigaPage`), `targetX` (`float`), `targetY` (`float`), `targetWidth` (`float`), `targetHeight` (`float`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.ResizeEmbeddedPage(childPage, 20f, 20f, 500f, 320f);
```

---

### `ToggleMaximizeEmbeddedPage`

```csharp
public void ToggleMaximizeEmbeddedPage(FormigaPage page)
```

- **Para que serve:** Alterna uma janela interna embarcada entre `WindowDisplayMode.Maximized` (ocupando toda a área útil da janela pai e salvando a geometria anterior em `RestoreBounds`) e `WindowDisplayMode.Normal` (restaurando `RestoreBounds`), recalculando o layout em seguida.
- **Parâmetros:** `page` (`FormigaPage`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.ToggleMaximizeEmbeddedPage(childPage);
```

---

### `ToggleMinimizeEmbeddedPage`

```csharp
public void ToggleMinimizeEmbeddedPage(FormigaPage page)
```

- **Para que serve:** Alterna uma janela interna embarcada entre `WindowDisplayMode.Minimized` (recolhida apenas à barra de título) e `WindowDisplayMode.Normal`, recalculando o layout em seguida.
- **Parâmetros:** `page` (`FormigaPage`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.ToggleMinimizeEmbeddedPage(childPage);
```

---

### `MinimizePage`

```csharp
public void MinimizePage(FormigaPage page)
```

- **Para que serve:** Minimiza qualquer página aberta: se for embarcada (`IsEmbeddedChild`), chama `ToggleMinimizeEmbeddedPage(page)`; se for nativa, chama `page.RequestNativeMinimize()`.
- **Parâmetros:** `page` (`FormigaPage`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.MinimizePage(mainPage);
```

---

### `ToggleMaximizePage`

```csharp
public void ToggleMaximizePage(FormigaPage page)
```

- **Para que serve:** Alterna qualquer página aberta entre maximizada e normal. Para páginas embarcadas, delega para `ToggleMaximizeEmbeddedPage`. Para páginas nativas, respeita `page.Resizable` e alterna `page.DisplayMode` entre `Maximized` e `Normal`.
- **Parâmetros:** `page` (`FormigaPage`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.ToggleMaximizePage(mainPage);
```

---

### `RecalculateLayout`

```csharp
public void RecalculateLayout(FormigaPage page)
```

- **Para que serve:** Recalcula o layout completo de `page`:
  1. Se for embarcada, garante maximização ou contenção dentro do pai.
  2. Calcula os `Bounds` de todas as views (incluindo regras especiais para `FormigaSideBar`, `FormigaPanel`, `FormigaTabGroup` e atualização de scroll de `FormigaList`, `FormigaTableView`, `FormigaCardList`, `FormigaTreeView` e `FormigaWebBrowser`).
  3. Reposiciona `ActiveContextMenu` caso esteja aberto.
  4. Marca `page.NeedsLayout = false` e dispara `page.RaiseLayoutRecalculated()`.
  5. Recalcula recursivamente todas as `ChildPages` que sejam embarcadas.
- **Parâmetros:** `page` (`FormigaPage`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.RecalculateLayout(mainPage);
```

---

### `InvalidateAllPages`

```csharp
public void InvalidateAllPages()
```

- **Para que serve:** Marca `NeedsLayout = true`, executa `RecalculateLayout(page)` e chama `page.MarkDirty()` para todas as páginas atualmente em `OpenPages`. Muito útil após trocas globais de tema.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.InvalidateAllPages();
```

---

### `DrainDisposedPages`

```csharp
public int DrainDisposedPages()
```

- **Para que serve:** Esvazia a fila interna de páginas encerradas (`_disposedQueue`) e retorna a quantidade drenada. Invocado periodicamente pelo `LifecycleCleanupService`.
- **Parâmetros:** Nenhum.
- **Retorno:** `int` — número de páginas drenadas.
- **Como usar:**

```csharp
int drained = api.Application.WindowManager.DrainDisposedPages();
```

---

### `CloseAllPages`

```csharp
public void CloseAllPages()
```

- **Para que serve:** Encerra ordenadamente todas as janelas abertas, começando por `MainPage` (se aberta) e depois quaisquer páginas remanescentes (como janelas de ferramentas ou splash screen).
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.WindowManager.CloseAllPages();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.WindowManager;

FormigaAPI.Run(api =>
{
    var wm = api.Application.WindowManager;

    wm.PageCreated += p => Console.WriteLine($"[WindowManager] Criada: {p.Title} (Nativa={p.IsNativeWindow})");
    wm.PageClosed += p => Console.WriteLine($"[WindowManager] Fechada: {p.Title}");

    var main = api.CreatePage("Gerenciador de Janelas", width: 900, height: 560);
    FormigaPage? modal = null;

    api.CreateButton(main, "Abrir Interna", x: 24, y: 24, onClick: () =>
    {
        modal = wm.CreatePage(new PageOptions
        {
            Title = "Janela Filha",
            Width = 400,
            Height = 240,
            Parent = main
        });
        api.CreateText(modal, "Use os botões na janela principal para mover/maximizar.", x: 16, y: 20, width: 360);
    });

    api.CreateButton(main, "Mover para (30, 90)", x: 190, y: 24, width: 170, onClick: () =>
    {
        if (modal is { IsClosed: false })
            wm.MoveEmbeddedPage(modal, 30f, 90f);
    });

    api.CreateButton(main, "Maximizar Interna", x: 376, y: 24, width: 170, onClick: () =>
    {
        if (modal is { IsClosed: false })
            wm.ToggleMaximizePage(modal);
    });

    api.CreateButton(main, "Fechar Interna", x: 562, y: 24, width: 150, onClick: () =>
    {
        if (modal is { IsClosed: false })
            wm.DeletePage(modal);
    });
});
```
