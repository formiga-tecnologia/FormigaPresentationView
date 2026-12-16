# PageOptions

- **Finalidade:** Definir todas as opções de criação de janelas (`FormigaPage`) — dimensões, posicionamento, modo de exibição, redimensionamento, comportamento embarcado ou independente e estilo visual — além do enum `WindowDisplayMode`.
- **Namespace:** `FormigaPresentationView.APIFormiga.WindowManager`
- **Arquivos fonte:** `APIFormiga/WindowManager/PageOptions.cs` e `APIFormiga/WindowManager/WindowDisplayMode.cs`
- **Herança / Interfaces:** `public sealed class PageOptions` (herda de `object`) e `public enum WindowDisplayMode`

---

## Visão Geral

`PageOptions` é o DTO de configuração passado a `FormigaAPI.CreatePage(PageOptions)` ou `WindowManager.CreatePage(PageOptions)` para descrever como uma janela principal ou secundária deve nascer.

Por padrão, a primeira página criada na aplicação torna-se a janela principal (nativa). Páginas subsequentes abrem como **janelas internas embarcadas** dentro da janela pai (`Outside = false`), centralizadas automaticamente quando `X` e `Y` não são fornecidos, e escurecendo levemente o fundo da janela pai (`DimParentBackdrop = true`). Ao definir `Outside = true`, a janela secundária é aberta como uma janela nativa independente do sistema operacional.

---

## Tipos Auxiliares / Opções / Enums

### `WindowDisplayMode`

Enumeração (`public enum WindowDisplayMode`, definida em `WindowDisplayMode.cs`) que indica o estado de exibição inicial ou atual de uma janela.

| Valor | Tipo | Valor Subjacente | Descrição |
| --- | --- | --- | --- |
| `Normal` | `WindowDisplayMode` | `0` | Janela exibida em seu tamanho normal (`Width` x `Height`). |
| `Maximized` | `WindowDisplayMode` | `1` | Janela maximizada ocupando toda a tela (janelas nativas) ou toda a área útil da janela pai (janelas internas). |
| `Minimized` | `WindowDisplayMode` | `2` | Janela minimizada para a barra de tarefas do SO (nativas) ou recolhida apenas à sua barra de título (internas). |

---

## Construtores

`PageOptions` utiliza o construtor padrão sem parâmetros (`new PageOptions()`), destinado a inicialização via *object initializer*.

```csharp
var options = new PageOptions
{
    Title = "Configurações",
    Width = 600,
    Height = 420,
    Outside = false,
    Resize = true,
    DisplayMode = WindowDisplayMode.Normal
};
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `"Formiga Window"` (`get; set;`) | Título exibido na barra de título da janela. |
| `Width` | `int` | `800` (`get; set;`) | Largura inicial da janela em pixels lógicos (o mínimo imposto por `FormigaPage` é `180`). |
| `Height` | `int` | `540` (`get; set;`) | Altura inicial da janela em pixels lógicos (o mínimo imposto por `FormigaPage` é `90`). |
| `X` | `float?` | `null` (`get; set;`) | Posição inicial X opcional. Quando `null`, centraliza automaticamente na janela pai (para janelas internas) ou delega o posicionamento ao SO (para janelas nativas). |
| `Y` | `float?` | `null` (`get; set;`) | Posição inicial Y opcional. Quando `null`, segue o mesmo comportamento de centralização/padrão de `X`. |
| `DisplayMode` | `WindowDisplayMode` | `WindowDisplayMode.Normal` (`get; set;`) | Modo de exibição inicial da janela (`Normal`, `Maximized` ou `Minimized`). |
| `BackgroundColor` | `FormigaColor?` | `null` (`get; set;`) | Cor de fundo opcional que sobrescreve a cor do tema para esta janela. |
| `Outside` | `bool` | `false` (`get; set;`) | Define se uma janela secundária roda como janela nativa independente do SO (`true`) ou embarcada dentro da janela pai (`false`). |
| `Resizable` | `bool` | `true` (`get; set;`) | Indica se a janela (nativa ou interna) pode ser redimensionada pelas bordas/cantos. |
| `Resize` | `bool` | `true` (`get; set;`) | Alias direto para `Resizable` (lê e altera a mesma propriedade). |
| `MinWidth` | `int` | `220` (`get; set;`) | Largura mínima permitida ao redimensionar a janela. |
| `MinHeight` | `int` | `140` (`get; set;`) | Altura mínima permitida ao redimensionar a janela. |
| `DimParentBackdrop` | `bool` | `true` (`get; set;`) | Quando `true`, escurece levemente o fundo da janela pai enquanto esta janela interna estiver aberta. |
| `Parent` | `FormigaPage?` | `null` (`get; set;`) | Janela pai à qual esta página secundária pertence. Se for `null` e já existir uma janela principal, `WindowManager` associa automaticamente à `MainPage`. |
| `HideStandartMenu` | `bool?` | `null` (`get; set;`) | Oculta a barra de título padrão do SO em janelas nativas, integrando os botões Minimizar, Maximizar e Fechar ao `FormigaMenuBar`. Quando `null`, herda `FormigaApplication.HideStandartMenu`. |
| `Style` | `ViewStyle?` | `null` (`get; set;`) | Sobrescrita opcional de estilo da janela (ex.: gradiente de fundo, borda). |
| `IsDevToolWindow` (`internal`) | `bool` | `false` (`internal get; internal set;`) | Uso interno do framework: identifica janelas auxiliares de ferramentas (ex.: inspetor `"DevMode"`). |
| `IsSplashScreen` (`internal`) | `bool` | `false` (`internal get; internal set;`) | Uso interno do framework: identifica telas de inicialização (`FormigaSplashScreen`). |

---

## Métodos

`PageOptions` não declara métodos próprios além dos herdados de `System.Object`.

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

FormigaAPI.Run(api =>
{
    var mainPage = api.CreatePage(new PageOptions
    {
        Title = "Janela Principal",
        Width = 1024,
        Height = 640,
        DisplayMode = WindowDisplayMode.Normal,
        MinWidth = 640,
        MinHeight = 400,
        HideStandartMenu = false
    });

    api.CreateButton(mainPage, "Abrir Janela Interna", x: 24, y: 24, width: 200, onClick: () =>
    {
        var modal = api.CreatePage(new PageOptions
        {
            Title = "Preferências",
            Width = 460,
            Height = 300,
            Parent = mainPage,
            Outside = false,
            DimParentBackdrop = true,
            Resize = false,
            BackgroundColor = FormigaColor.FromHex("#1E293B")
        });

        api.CreateText(modal, "Esta janela fica contida na janela principal.", x: 20, y: 20);
    });

    api.CreateButton(mainPage, "Abrir Janela Externa", x: 240, y: 24, width: 200, onClick: () =>
    {
        var external = api.CreatePage(new PageOptions
        {
            Title = "Ferramenta Independente",
            Width = 420,
            Height = 320,
            Parent = mainPage,
            Outside = true,
            DisplayMode = WindowDisplayMode.Normal
        });

        api.CreateText(external, "Janela nativa independente (Outside = true).", x: 20, y: 20);
    });
});
```
