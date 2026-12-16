# FormigaAPI

- **Finalidade:** Fachada pública principal do framework `FormigaPresentationView`, oferecendo uma API unificada e intuitiva para criar janelas, componentes, menus, animações, eventos, temas, diálogos de arquivo e controlar o ciclo de vida da aplicação.
- **Namespace:** `FormigaPresentationView.APIFormiga.Application`
- **Arquivo fonte:** `APIFormiga/Application/FormigaAPI.cs`
- **Herança / Interfaces:** `public sealed class FormigaAPI : IDisposable`

---

## Visão Geral

`FormigaAPI` é o ponto de entrada recomendado para construir aplicações gráficas multiplataforma (Windows, Linux e macOS) com o **FormigaPresentationView**.

Ela encapsula `FormigaApplication` e expõe métodos de alto nível para:
- Inicializar rapidamente a aplicação (`FormigaAPI.Run`, `StartApp`, `StopApp`).
- Criar e gerenciar janelas (`CreatePage`, `DeletePage`, `ShowSplashScreen`).
- Criar e acoplar todos os componentes visuais (botões, textos, painéis, barras de menu/ferramentas, inputs, listas, tabelas, gráficos, árvore, navegador web, seletor de data/hora, seletor de arquivos, abas, barra lateral, progresso e toasts) com recálculo automático de layout e notificação ao `DevModeManager`.
- Registrar eventos, cliques com botão direito, menus de contexto e Drag and Drop de arquivos.
- Controlar animações (`Animate`, `AnimateOnEvent`, `StopAnimation`, `StopAnimations`) e opacidade.
- Abrir diálogos nativos de arquivos e exportar textos ou bytes.
- Aplicar temas globais (`ThemeApp`) e estilos individuais (`ThemeView`).

---

## Construtores

### `FormigaAPI(FormigaApplication? application = null)`

```csharp
public FormigaAPI(FormigaApplication? application = null)
```

- **Parâmetros:**
  - `application` (`FormigaApplication?`, padrão `null`): Instância existente de `FormigaApplication` para envolver. Quando `null`, cria automaticamente `new FormigaApplication()`.

```csharp
using var api = new FormigaAPI();
```

---

### `FormigaAPI(FormigaAppConfig config)`

```csharp
public FormigaAPI(FormigaAppConfig config)
```

- **Parâmetros:**
  - `config` (`FormigaAppConfig`): Configurações iniciais da aplicação (ex.: `DevMode`, `HideStandartMenu`, `HideConsoleOnStart`, `InitialTheme`). Lança `ArgumentNullException` se for `null`.

```csharp
using var api = new FormigaAPI(new FormigaAppConfig
{
    DevMode = true,
    InitialTheme = ThemePreset.Dark
});
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Application` | `FormigaApplication` | Instância criada no construtor (`get;`) | Instância interna da aplicação que coordena todos os subsistemas do framework. |
| `IsStandaloneBundle` | `bool` (`static`) | `FormigaRuntimeResolver.HasEmbeddedDependencies` (`get;`) | Indica se a DLL atual de `FormigaPresentationView` foi empacotada no modo *standalone* (com dependências gerenciadas e nativas embutidas). |
| `DevMode` | `bool` | `false` (`get; set;`) | Ativa ou desativa o Modo Desenvolvimento: realce azul no hover, reposicionamento de componentes por arraste e janela externa `"DevMode"` com coordenadas ao vivo. |
| `HideStandartMenu` | `bool` | `false` (`get; set;`) | Oculta a barra de título padrão do SO nas janelas nativas, integrando os botões Minimizar, Maximizar/Restaurar e Fechar ao final do `FormigaMenuBar` com arraste da janela pela barra. |
| `HideConsoleOnStart` | `bool` | `true` (`get; set;`) | Define se a janela do console será ocultada automaticamente ao chamar `StartApp()`. |

---

## Métodos

### `Run` (`static`)

```csharp
public static void Run(Action<FormigaAPI> configure, FormigaAppConfig? config = null)
```

- **Para que serve:** Atalho de inicialização rápida: instancia `FormigaAPI` (com ou sem `FormigaAppConfig`), executa o callback `configure` para montar janelas e componentes, chama `StartApp()` e garante `Dispose()` automático ao encerrar.
- **Parâmetros:**
  - `configure` (`Action<FormigaAPI>`): Callback de montagem da interface (não pode ser `null`).
  - `config` (`FormigaAppConfig?`, padrão `null`): Configuração inicial opcional.
- **Retorno:** `void`.
- **Como usar:**

```csharp
FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Olá Formiga");
    api.CreateText(page, "Aplicação executada via FormigaAPI.Run!", x: 24, y: 24);
});
```

---

### `CreatePage`

```csharp
public FormigaPage CreatePage(PageOptions options)

public FormigaPage CreatePage(
    string title,
    int width = 800,
    int height = 540,
    WindowDisplayMode displayMode = WindowDisplayMode.Normal,
    FormigaColor? backgroundColor = null,
    bool outside = false,
    FormigaPage? parent = null,
    bool resize = true)
```

- **Para que serve:** Cria uma nova janela principal ou secundária via `WindowManager.CreatePage`. A primeira página criada torna-se automaticamente a janela principal; páginas subsequentes abrem embarcadas dentro do pai por padrão (`outside = false`) ou como janela nativa independente (`outside = true`).
- **Parâmetros:**
  - Sobrecarga 1: `options` (`PageOptions`) com todas as opções da janela.
  - Sobrecarga 2: `title` (`string`), `width` (`int`, padrão `800`), `height` (`int`, padrão `540`), `displayMode` (`WindowDisplayMode`, padrão `Normal`), `backgroundColor` (`FormigaColor?`, padrão `null`), `outside` (`bool`, padrão `false`), `parent` (`FormigaPage?`, padrão `null`), `resize` (`bool`, padrão `true`).
- **Retorno:** `FormigaPage`.
- **Como usar:**

```csharp
var main = api.CreatePage("Sistema Principal", width: 1024, height: 680);
var modal = api.CreatePage(new PageOptions
{
    Title = "Detalhes",
    Width = 480,
    Height = 320,
    Parent = main,
    Outside = false
});
```

---

### `CreateButton`

```csharp
public FormigaButton CreateButton(FormigaPage page, ButtonOptions options)

public FormigaButton CreateButton(
    FormigaPage page,
    string text,
    float x = 0,
    float y = 0,
    float width = 150,
    float height = 40,
    Action? onClick = null,
    FormigaColor? backgroundColor = null,
    FormigaColor? fontColor = null,
    HorizontalAlignment horizontalAlignment = HorizontalAlignment.Left,
    VerticalAlignment verticalAlignment = VerticalAlignment.Top)
```

- **Para que serve:** Cria e adiciona um `FormigaButton` à página, vincula automaticamente `options.OnClick` ao `EventManager` (quando informado), recalcula o layout da página e notifica o `DevModeManager`.
- **Parâmetros:**
  - Sobrecarga 1: `page` (`FormigaPage`), `options` (`ButtonOptions`).
  - Sobrecarga 2: `page` (`FormigaPage`), `text` (`string`), `x` (`0`), `y` (`0`), `width` (`150`), `height` (`40`), `onClick` (`null`), `backgroundColor` (`null`), `fontColor` (`null`), `horizontalAlignment` (`Left`), `verticalAlignment` (`Top`).
- **Retorno:** `FormigaButton`.
- **Como usar:**

```csharp
var btn = api.CreateButton(main, "Salvar", x: 24, y: 60, onClick: () =>
{
    api.ShowToast(main, "Registro salvo!", ToastType.Success);
});
```

---

### `CreateText`

```csharp
public FormigaText CreateText(FormigaPage page, TextOptions options)

public FormigaText CreateText(
    FormigaPage page,
    string text,
    float x = 0,
    float y = 0,
    float fontSize = 18f,
    FormigaColor? fontColor = null,
    TextAlignment textAlignment = TextAlignment.Left,
    HorizontalAlignment horizontalAlignment = HorizontalAlignment.Left,
    VerticalAlignment verticalAlignment = VerticalAlignment.Top,
    float width = 340f,
    float height = 36f,
    bool bold = false)
```

- **Para que serve:** Cria e adiciona um componente de texto (`FormigaText`) estático ou dinâmico à página, recalculando o layout imediatamente.
- **Parâmetros:**
  - Sobrecarga 1: `page` (`FormigaPage`), `options` (`TextOptions`).
  - Sobrecarga 2: `page`, `text`, `x` (`0`), `y` (`0`), `fontSize` (`18f`), `fontColor` (`null`), `textAlignment` (`Left`), `horizontalAlignment` (`Left`), `verticalAlignment` (`Top`), `width` (`340f`), `height` (`36f`), `bold` (`false`).
- **Retorno:** `FormigaText`.
- **Como usar:**

```csharp
var titulo = api.CreateText(main, "Painel de Controle", x: 24, y: 16, fontSize: 22f, bold: true);
```

---

### `CreatePanel`

```csharp
public FormigaPanel CreatePanel(
    FormigaPage page,
    float x = 0,
    float y = 0,
    float width = 320,
    float height = 180,
    HorizontalAlignment horizontalAlignment = HorizontalAlignment.Left,
    VerticalAlignment verticalAlignment = VerticalAlignment.Top,
    FormigaColor? backgroundColor = null,
    FormigaColor? borderColor = null,
    float? cornerRadius = null)

public FormigaPanel CreatePanel(FormigaPage page, PanelOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um contêiner `FormigaPanel` (cartão decorativo ou painel rolável com suporte a Overflow X/Y). A sobrecarga com `PanelOptions` permite aninhar o painel dentro de um `parentPanel`.
- **Parâmetros:**
  - Sobrecarga 1: `page`, `x` (`0`), `y` (`0`), `width` (`320`), `height` (`180`), `horizontalAlignment` (`Left`), `verticalAlignment` (`Top`), `backgroundColor` (`null`), `borderColor` (`null`), `cornerRadius` (`null`).
  - Sobrecarga 2: `page`, `options` (`PanelOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaPanel`.
- **Como usar:**

```csharp
var card = api.CreatePanel(main, new PanelOptions
{
    X = 24,
    Y = 64,
    Width = 420,
    Height = 260,
    CornerRadius = 12f
});
```

---

### `AddToPanel<T>`

```csharp
public T AddToPanel<T>(FormigaPanel panel, T child) where T : FormigaView
```

- **Para que serve:** Insere (ou move) um componente existente para dentro de um `FormigaPanel`. Também realiza vínculos pendentes caso o componente tenha sido instanciado diretamente (`FormigaButton.PendingOptionsClick`, `FormigaWebBrowser` ou `FormigaFilePicker`), recalcula o layout da página proprietária e notifica o `DevModeManager`.
- **Parâmetros:**
  - `panel` (`FormigaPanel`): Painel de destino.
  - `child` (`T : FormigaView`): Componente filho a ser inserido.
- **Retorno:** `T` — o próprio componente `child` (facilitando encadeamento).
- **Como usar:**

```csharp
var label = new FormigaText(new TextOptions { Text = "Dentro do painel", X = 12, Y = 12 });
api.AddToPanel(card, label);
```

---

### `CreateMenuBar`

```csharp
public FormigaMenuBar CreateMenuBar(FormigaPage page, MenuBarOptions options)
```

- **Para que serve:** Cria e adiciona uma barra de menu superior (`FormigaMenuBar`) diretamente à página (sem painel pai), recalculando o layout.
- **Parâmetros:** `page` (`FormigaPage`), `options` (`MenuBarOptions`).
- **Retorno:** `FormigaMenuBar`.
- **Como usar:**

```csharp
var menu = api.CreateMenuBar(main, new MenuBarOptions
{
    Items =
    {
        new MenuBarTopItem { Label = "Arquivo" }
    }
});
```

---

### `CreateToolBar`

```csharp
public FormigaToolBar CreateToolBar(FormigaPage page, ToolBarOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma barra de ferramentas com botões/ícones clicáveis (`FormigaToolBar`) na página ou dentro de `parentPanel`.
- **Parâmetros:** `page`, `options` (`ToolBarOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaToolBar`.
- **Como usar:**

```csharp
var toolbar = api.CreateToolBar(main, new ToolBarOptions { X = 0, Y = 36, Width = 800, Height = 40 });
```

---

### `CreateRadioButton`

```csharp
public FormigaRadioButton CreateRadioButton(FormigaPage page, RadioButtonOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um botão de seleção exclusiva (`FormigaRadioButton`) agrupado por `RadioButtonOptions.GroupName`.
- **Parâmetros:** `page`, `options` (`RadioButtonOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaRadioButton`.
- **Como usar:**

```csharp
var radio = api.CreateRadioButton(main, new RadioButtonOptions
{
    Label = "Plano Pro",
    GroupName = "planos",
    X = 24,
    Y = 120
});
```

---

### `CreateCheckBox`

```csharp
public FormigaCheckBox CreateCheckBox(FormigaPage page, CheckBoxOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma caixa de marcação booleana (`FormigaCheckBox`).
- **Parâmetros:** `page`, `options` (`CheckBoxOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaCheckBox`.
- **Como usar:**

```csharp
var chk = api.CreateCheckBox(main, new CheckBoxOptions { Label = "Lembrar login", X = 24, Y = 160, IsChecked = true });
```

---

### `CreateComboBox`

```csharp
public FormigaComboBox CreateComboBox(FormigaPage page, ComboBoxOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma caixa de combinação (`FormigaComboBox`) com lista suspensa selecionável.
- **Parâmetros:** `page`, `options` (`ComboBoxOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaComboBox`.
- **Como usar:**

```csharp
var combo = api.CreateComboBox(main, new ComboBoxOptions
{
    X = 24,
    Y = 200,
    Width = 220,
    Items = { "Opção A", "Opção B", "Opção C" }
});
```

---

### `CreateTextBox`

```csharp
public FormigaTextBox CreateTextBox(FormigaPage page, InputOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma caixa de texto simples de linha única (`FormigaTextBox`).
- **Parâmetros:** `page`, `options` (`InputOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaTextBox`.
- **Como usar:**

```csharp
var txt = api.CreateTextBox(main, new InputOptions { X = 24, Y = 250, Width = 260, Placeholder = "Digite seu nome..." });
```

---

### `CreateInput`

```csharp
public FormigaInput CreateInput(FormigaPage page, InputOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um campo de entrada tipado (`FormigaInput`) com suporte aos modos Texto, Numérico, Data ou Senha.
- **Parâmetros:** `page`, `options` (`InputOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaInput`.
- **Como usar:**

```csharp
var senha = api.CreateInput(main, new InputOptions { X = 24, Y = 300, Width = 260, Mode = InputMode.Password });
```

---

### `CreateSlider`

```csharp
public FormigaSlider CreateSlider(FormigaPage page, SliderOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um controle deslizante numérico (`FormigaSlider`, padrão de 1 a 10).
- **Parâmetros:** `page`, `options` (`SliderOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaSlider`.
- **Como usar:**

```csharp
var slider = api.CreateSlider(main, new SliderOptions { X = 24, Y = 350, Width = 240, Min = 0, Max = 100, Value = 50 });
```

---

### `CreateRichBox`

```csharp
public FormigaRichBox CreateRichBox(FormigaPage page, RichBoxOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um editor/campo de texto multilinha prolongado (`FormigaRichBox`).
- **Parâmetros:** `page`, `options` (`RichBoxOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaRichBox`.
- **Como usar:**

```csharp
var rich = api.CreateRichBox(main, new RichBoxOptions { X = 24, Y = 400, Width = 400, Height = 120 });
```

---

### `CreateImage`

```csharp
public FormigaImage CreateImage(FormigaPage page, ImageOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um componente de imagem (`FormigaImage`) com suporte a `.png` e `.jpg`/`.jpeg`, controlando escala, dimensões e cantos arredondados.
- **Parâmetros:** `page`, `options` (`ImageOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaImage`.
- **Como usar:**

```csharp
var img = api.CreateImage(main, new ImageOptions { SourcePath = "logo.png", X = 24, Y = 24, Width = 120, Height = 120 });
```

---

### `CreateCardList`

```csharp
public FormigaCardList CreateCardList(FormigaPage page, CardListOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma lista interativa de cards (`FormigaCardList`) com suporte a reordenação e transferência de cards por Drag and Drop.
- **Parâmetros:** `page`, `options` (`CardListOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaCardList`.
- **Como usar:**

```csharp
var kanbanCol = api.CreateCardList(main, new CardListOptions { Title = "A Fazer", X = 24, Y = 64, Width = 260, Height = 360 });
```

---

### `CreateFilePicker`

```csharp
public FormigaFilePicker CreateFilePicker(FormigaPage page, FilePickerOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um componente `FormigaFilePicker` que abre o diálogo nativo do sistema operacional ao clicar e também aceita Drag and Drop de arquivos. Vincula automaticamente o componente via `Application.BindFilePicker(picker)`.
- **Parâmetros:** `page`, `options` (`FilePickerOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaFilePicker`.
- **Como usar:**

```csharp
var picker = api.CreateFilePicker(main, new FilePickerOptions { X = 24, Y = 64, Width = 360, Height = 120 });
```

---

### `CreateList`

```csharp
public FormigaList CreateList(FormigaPage page, ListOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma lista vertical rolável (`FormigaList`) com suporte a seleção simples ou múltipla, ícones, subtítulos, badges e divisores.
- **Parâmetros:** `page`, `options` (`ListOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaList`.
- **Como usar:**

```csharp
var list = api.CreateList(main, new ListOptions { X = 24, Y = 64, Width = 280, Height = 320 });
```

---

### `CreateSideBar`

```csharp
public FormigaSideBar CreateSideBar(FormigaPage page, SideBarOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma barra lateral (`FormigaSideBar`) fixável à esquerda, à direita ou em modo flutuante arrastável.
- **Parâmetros:** `page`, `options` (`SideBarOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaSideBar`.
- **Como usar:**

```csharp
var sidebar = api.CreateSideBar(main, new SideBarOptions { Title = "Navegação", Width = 240 });
```

---

### `AddToSideBar<T>`

```csharp
public T AddToSideBar<T>(FormigaSideBar sideBar, T child) where T : FormigaView
```

- **Para que serve:** Insere um componente filho dentro de uma `FormigaSideBar`, resolvendo vínculos pendentes (clique de botão, web browser ou file picker), recalculando o layout da página proprietária e notificando o `DevModeManager`.
- **Parâmetros:** `sideBar` (`FormigaSideBar`), `child` (`T : FormigaView`).
- **Retorno:** `T` — o próprio componente inserido.
- **Como usar:**

```csharp
api.AddToSideBar(sidebar, new FormigaButton(new ButtonOptions { Text = "Dashboard", X = 12, Y = 12, Width = 200 }));
```

---

### `CreateTabGroup`

```csharp
public FormigaTabGroup CreateTabGroup(FormigaPage page, TabGroupOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um contêiner de guias (`FormigaTabGroup`) com orientação horizontal ou vertical.
- **Parâmetros:** `page`, `options` (`TabGroupOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaTabGroup`.
- **Como usar:**

```csharp
var tabs = api.CreateTabGroup(main, new TabGroupOptions { X = 24, Y = 64, Width = 640, Height = 400 });
```

---

### `AddToTab<T>`

```csharp
public T AddToTab<T>(FormigaTabGroup tabGroup, int tabIndex, T child) where T : FormigaView

public T AddToTab<T>(FormigaTabGroup tabGroup, TabPageItem tab, T child) where T : FormigaView
```

- **Para que serve:** Insere um componente filho dentro de uma guia específica de um `FormigaTabGroup`, identificada pelo índice (`tabIndex`) ou diretamente pela instância `TabPageItem`. Resolve vínculos pendentes, recalcula o layout e notifica o `DevModeManager`.
- **Parâmetros:**
  - Sobrecarga 1: `tabGroup` (`FormigaTabGroup`), `tabIndex` (`int`), `child` (`T : FormigaView`).
  - Sobrecarga 2: `tabGroup` (`FormigaTabGroup`), `tab` (`TabPageItem`), `child` (`T : FormigaView`).
- **Retorno:** `T` — o próprio componente inserido.
- **Como usar:**

```csharp
api.AddToTab(tabs, 0, new FormigaText(new TextOptions { Text = "Conteúdo da Aba 1", X = 16, Y = 16 }));
```

---

### `CreateTableView`

```csharp
public FormigaTableView CreateTableView(FormigaPage page, TableViewOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma grade tabular (`FormigaTableView`) com ordenação por coluna, barras de rolagem e customização de cores de grade e preenchimento.
- **Parâmetros:** `page`, `options` (`TableViewOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaTableView`.
- **Como usar:**

```csharp
var table = api.CreateTableView(main, new TableViewOptions { X = 24, Y = 64, Width = 600, Height = 300 });
```

---

### `CreateProgressBar`

```csharp
public FormigaProgressBar CreateProgressBar(FormigaPage page, ProgressBarOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma barra de progresso (`FormigaProgressBar`) em modo automático ou determinístico (percentual de referência).
- **Parâmetros:** `page`, `options` (`ProgressBarOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaProgressBar`.
- **Como usar:**

```csharp
var progress = api.CreateProgressBar(main, new ProgressBarOptions { X = 24, Y = 400, Width = 320, Value = 45f });
```

---

### `ShowSplashScreen` e `CreateSplashScreen`

```csharp
public FormigaSplashScreen ShowSplashScreen(SplashScreenOptions options)

public FormigaSplashScreen CreateSplashScreen(SplashScreenOptions options)
```

- **Para que serve:** Cria e registra a tela de inicialização (`FormigaSplashScreen`) via `Application.CreateSplashScreen(options)`. `CreateSplashScreen` é um alias direto para `ShowSplashScreen`.
- **Parâmetros:** `options` (`SplashScreenOptions`).
- **Retorno:** `FormigaSplashScreen`.
- **Como usar:**

```csharp
api.ShowSplashScreen(new SplashScreenOptions
{
    Title = "Meu App",
    DurationSeconds = 2f,
    MainPageFactory = () => api.CreatePage("Principal")
});
```

---

### `CreateDateTimePicker`

```csharp
public FormigaDateTimePicker CreateDateTimePicker(FormigaPage page, DateTimePickerOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um seletor de data e hora (`FormigaDateTimePicker`) com calendário popup e seleção de hora/minuto.
- **Parâmetros:** `page`, `options` (`DateTimePickerOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaDateTimePicker`.
- **Como usar:**

```csharp
var datePicker = api.CreateDateTimePicker(main, new DateTimePickerOptions { X = 24, Y = 64, Width = 240 });
```

---

### `ShowToast`

```csharp
public FormigaToast ShowToast(FormigaPage page, ToastOptions options)

public FormigaToast ShowToast(
    FormigaPage page,
    string message,
    ToastType type = ToastType.Info,
    float durationSeconds = 3.5f,
    string? title = null,
    ToastPosition position = ToastPosition.TopRight)
```

- **Para que serve:** Exibe uma notificação flutuante (`FormigaToast`) temporizada sobre a janela raiz de `page`, que desaparece suavemente ao término da duração. Na sobrecarga simplificada, se `title` for `null`, define automaticamente `"Sucesso"`, `"Aviso"`, `"Erro"` ou `"Notificação"` conforme o `type`.
- **Parâmetros:**
  - Sobrecarga 1: `page` (`FormigaPage`), `options` (`ToastOptions`).
  - Sobrecarga 2: `page`, `message` (`string`), `type` (`ToastType.Info`), `durationSeconds` (`3.5f`), `title` (`null`), `position` (`ToastPosition.TopRight`).
- **Retorno:** `FormigaToast`.
- **Como usar:**

```csharp
api.ShowToast(main, "Arquivo exportado com sucesso!", ToastType.Success, durationSeconds: 4f);
```

---

### `CreateWebBrowser`

```csharp
public FormigaWebBrowser CreateWebBrowser(FormigaPage page, WebBrowserOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um navegador Web embarcado (`FormigaWebBrowser`), vinculando o despacho para a thread principal via `Application.BindWebBrowser(browser)`.
- **Parâmetros:** `page`, `options` (`WebBrowserOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaWebBrowser`.
- **Como usar:**

```csharp
var browser = api.CreateWebBrowser(main, new WebBrowserOptions { X = 24, Y = 64, Width = 720, Height = 440, InitialUrl = "https://example.com" });
```

---

### `CreateTreeView`

```csharp
public FormigaTreeView CreateTreeView(FormigaPage page, TreeViewOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona uma visualização hierárquica em árvore (`FormigaTreeView`) com nós expansíveis/recolhíveis.
- **Parâmetros:** `page`, `options` (`TreeViewOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaTreeView`.
- **Como usar:**

```csharp
var tree = api.CreateTreeView(main, new TreeViewOptions { X = 24, Y = 64, Width = 280, Height = 360 });
```

---

### `CreateChart`

```csharp
public FormigaChart CreateChart(FormigaPage page, ChartOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um gráfico interativo (`FormigaChart`) nos modos Barras, Pizza, Linhas ou Dispersão.
- **Parâmetros:** `page`, `options` (`ChartOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaChart`.
- **Como usar:**

```csharp
var chart = api.CreateChart(main, new ChartOptions { Title = "Vendas Mensais", X = 24, Y = 64, Width = 500, Height = 300 });
```

---

### `CreateChartFilter`

```csharp
public FormigaChartFilter CreateChartFilter(FormigaPage page, ChartFilterOptions options, FormigaPanel? parentPanel = null)
```

- **Para que serve:** Cria e adiciona um componente de filtro interativo (`FormigaChartFilter`) vinculado a um ou mais `FormigaChart` para filtragem em tempo real.
- **Parâmetros:** `page`, `options` (`ChartFilterOptions`), `parentPanel` (`FormigaPanel?`, padrão `null`).
- **Retorno:** `FormigaChartFilter`.
- **Como usar:**

```csharp
var filter = api.CreateChartFilter(main, new ChartFilterOptions { X = 24, Y = 380, Width = 500 });
```

---

### `SetOpacity`

```csharp
public void SetOpacity(FormigaView view, float opacity)
```

- **Para que serve:** Altera dinamicamente a propriedade `Opacity` de qualquer componente (`0.0f` = transparente, `1.0f` = opaco).
- **Parâmetros:** `view` (`FormigaView`), `opacity` (`float`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.SetOpacity(card, 0.75f);
```

---

### `Animate`

```csharp
public FormigaAnimation Animate(FormigaView target, FromToAnimationOptions options)

public FormigaAnimation Animate(FromToAnimationOptions options)
```

- **Para que serve:** Inicia uma animação `"from -> to"` no `AnimationEngine`, vinculada a um componente alvo (`target`) ou executando de forma customizada sem alvo obrigatório (segunda sobrecarga).
- **Parâmetros:**
  - Sobrecarga 1: `target` (`FormigaView`), `options` (`FromToAnimationOptions`).
  - Sobrecarga 2: `options` (`FromToAnimationOptions`).
- **Retorno:** `FormigaAnimation`.
- **Como usar:**

```csharp
var anim = api.Animate(card, new FromToAnimationOptions
{
    Property = AnimationProperty.Opacity,
    From = 0f,
    To = 1f,
    DurationSeconds = 0.4f
});
```

---

### `AnimateOnEvent`

```csharp
public Guid AnimateOnEvent(
    FormigaView target,
    ViewEventType triggerEvent,
    FromToAnimationOptions options,
    FormigaView? eventSource = null)
```

- **Para que serve:** Associa o disparo de uma animação `"from -> to"` sobre `target` sempre que o evento `triggerEvent` ocorrer em `eventSource` (ou no próprio `target`, quando `eventSource` for `null`). Protege contra disparo caso `target.IsDisposed` seja `true`.
- **Parâmetros:** `target` (`FormigaView`), `triggerEvent` (`ViewEventType`), `options` (`FromToAnimationOptions`), `eventSource` (`FormigaView?`, padrão `null`).
- **Retorno:** `Guid` — identificador da assinatura de evento criada no `EventManager`.
- **Como usar:**

```csharp
Guid subId = api.AnimateOnEvent(btn, ViewEventType.OnHover, new FromToAnimationOptions
{
    Property = AnimationProperty.Opacity,
    From = 1f,
    To = 0.8f,
    DurationSeconds = 0.15f
});
```

---

### `StopAnimation`

```csharp
public bool StopAnimation(FormigaAnimation animation)
```

- **Para que serve:** Interrompe uma animação específica em andamento no `AnimationEngine`.
- **Parâmetros:** `animation` (`FormigaAnimation`).
- **Retorno:** `bool` — `true` se a animação estava ativa e foi removida.
- **Como usar:**

```csharp
api.StopAnimation(anim);
```

---

### `StopAnimations`

```csharp
public int StopAnimations(FormigaView view, AnimationProperty? property = null)
```

- **Para que serve:** Interrompe todas as animações ativas associadas a uma `FormigaView`, podendo filtrar por uma propriedade específica (`property`).
- **Parâmetros:** `view` (`FormigaView`), `property` (`AnimationProperty?`, padrão `null`).
- **Retorno:** `int` — quantidade de animações interrompidas.
- **Como usar:**

```csharp
int stopped = api.StopAnimations(card, AnimationProperty.Opacity);
```

---

### `OnFileDrop`

```csharp
public void OnFileDrop(FormigaPage page, Action<FileDropEventArgs> handler)

public Guid OnFileDrop(FormigaView view, Action<ViewEventArgs> handler, IEnumerable<string>? acceptedExtensions = null)
```

- **Para que serve:** Registra o recebimento de arquivos arrastados do computador (Drag and Drop):
  - Na sobrecarga de página, assina diretamente `page.OnFileDrop`.
  - Na sobrecarga de view, habilita `view.AcceptFileDrop = true`, opcionalmente configura `view.AcceptedFileExtensions` e assina `ViewEventType.OnFileDrop` no `EventManager`.
- **Parâmetros:**
  - Sobrecarga 1: `page` (`FormigaPage`), `handler` (`Action<FileDropEventArgs>`).
  - Sobrecarga 2: `view` (`FormigaView`), `handler` (`Action<ViewEventArgs>`), `acceptedExtensions` (`IEnumerable<string>?`, padrão `null`).
- **Retorno:** `void` (sobrecarga 1) ou `Guid` (sobrecarga 2 — ID da assinatura de evento).
- **Como usar:**

```csharp
api.OnFileDrop(main, args =>
{
    api.ShowToast(main, $"Recebidos {args.Files.Count} arquivo(s)!");
});

api.OnFileDrop(card, args =>
{
    Console.WriteLine("Arquivos soltos sobre o painel.");
}, acceptedExtensions: new[] { ".png", ".jpg" });
```

---

### `OpenFileDialog`

```csharp
public void OpenFileDialog(FormigaPage? ownerPage, OpenFileDialogOptions? options, Action<FileDialogResult> onResult)
```

- **Para que serve:** Abre o navegador nativo de arquivos do sistema operacional (Abrir arquivo), delegando para `Application.OpenFileDialog`.
- **Parâmetros:** `ownerPage` (`FormigaPage?`), `options` (`OpenFileDialogOptions?`), `onResult` (`Action<FileDialogResult>`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.OpenFileDialog(main, new OpenFileDialogOptions { AllowMultiple = false }, result =>
{
    if (result.Success)
        api.ShowToast(main, $"Selecionado: {result.FirstPath}");
});
```

---

### `SaveFileDialog`

```csharp
public void SaveFileDialog(FormigaPage? ownerPage, SaveFileDialogOptions? options, Action<FileDialogResult> onResult)
```

- **Para que serve:** Abre o navegador nativo de arquivos para escolher um destino de salvamento, delegando para `Application.SaveFileDialog`.
- **Parâmetros:** `ownerPage` (`FormigaPage?`), `options` (`SaveFileDialogOptions?`), `onResult` (`Action<FileDialogResult>`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.SaveFileDialog(main, new SaveFileDialogOptions { DefaultExtension = ".csv" }, result =>
{
    if (result.Success)
        Console.WriteLine(result.FirstPath);
});
```

---

### `ExportTextFile`

```csharp
public void ExportTextFile(
    FormigaPage? ownerPage,
    string content,
    SaveFileDialogOptions? options = null,
    Action<FileExportResult>? onCompleted = null,
    Encoding? encoding = null)
```

- **Para que serve:** Abre o diálogo nativo "Salvar arquivo" e grava o texto `content` no caminho escolhido (extensão padrão `.txt`), delegando para `Application.ExportTextFile`.
- **Parâmetros:** `ownerPage`, `content`, `options` (`null`), `onCompleted` (`null`), `encoding` (`null`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.ExportTextFile(main, "Conteúdo do log", onCompleted: r =>
{
    if (r.Success) api.ShowToast(main, $"Salvo em {r.FilePath}", ToastType.Success);
});
```

---

### `ExportBytesFile`

```csharp
public void ExportBytesFile(
    FormigaPage? ownerPage,
    byte[] data,
    SaveFileDialogOptions? options = null,
    Action<FileExportResult>? onCompleted = null)
```

- **Para que serve:** Abre o diálogo nativo "Salvar arquivo" e grava os bytes `data` em disco, delegando para `Application.ExportBytesFile`.
- **Parâmetros:** `ownerPage`, `data` (`byte[]`), `options` (`null`), `onCompleted` (`null`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.ExportBytesFile(main, new byte[] { 1, 2, 3, 4 }, new SaveFileDialogOptions { DefaultExtension = ".bin" });
```

---

### `WriteTextFile`

```csharp
public FileExportResult WriteTextFile(
    string filePath,
    string content,
    string? defaultExtension = ".txt",
    Encoding? encoding = null)
```

- **Para que serve:** Grava diretamente um texto em um caminho específico em disco sem abrir diálogo, garantindo a extensão padrão (`defaultExtension`, padrão `".txt"`) via `SdlFileDialogService.WriteTextToFile`.
- **Parâmetros:** `filePath` (`string`), `content` (`string`), `defaultExtension` (`string?`, padrão `".txt"`), `encoding` (`Encoding?`, padrão `null`).
- **Retorno:** `FileExportResult`.
- **Como usar:**

```csharp
FileExportResult res = api.WriteTextFile("saida", "Olá mundo!");
```

---

### `CreateContextMenu`

```csharp
public FormigaContextMenu CreateContextMenu(FormigaPage page, ContextMenuOptions options)

public FormigaContextMenu CreateContextMenu(FormigaView view, ContextMenuOptions options)
```

- **Para que serve:** Cria um `FormigaContextMenu` e o vincula como menu de contexto padrão (botão direito do mouse) da página (`page.ContextMenu`) ou de um componente específico (`view.ContextMenu`).
- **Parâmetros:**
  - Sobrecarga 1: `page` (`FormigaPage`), `options` (`ContextMenuOptions`).
  - Sobrecarga 2: `view` (`FormigaView`), `options` (`ContextMenuOptions`).
- **Retorno:** `FormigaContextMenu`.
- **Como usar:**

```csharp
api.CreateContextMenu(card, new ContextMenuOptions
{
    Items = { new ContextMenuItem { Label = "Ocultar", OnClick = () => card.IsVisible = false } }
});
```

---

### `OnEvent`

```csharp
public Guid OnEvent(FormigaView view, ViewEventType eventType, Action<ViewEventArgs> handler)
```

- **Para que serve:** Assina um evento (`OnClick`, `OnRightClick`, `OnHover`, `OnHoverExit`, `OnFocus`, `OnFileDrop`, etc.) em um componente via `Application.EventManager.Subscribe`.
- **Parâmetros:** `view` (`FormigaView`), `eventType` (`ViewEventType`), `handler` (`Action<ViewEventArgs>`).
- **Retorno:** `Guid` — ID da assinatura (útil para cancelamento posterior no `EventManager`).
- **Como usar:**

```csharp
Guid id = api.OnEvent(btn, ViewEventType.OnHover, _ => Console.WriteLine("Mouse sobre o botão"));
```

---

### `OnRightClick`

```csharp
public Guid OnRightClick(FormigaView view, Action<ViewEventArgs> handler)
```

- **Para que serve:** Atalho para `OnEvent(view, ViewEventType.OnRightClick, handler)`. Dentro do handler é possível chamar `args.ShowContextMenu(...)` para abrir menus dinâmicos.
- **Parâmetros:** `view` (`FormigaView`), `handler` (`Action<ViewEventArgs>`).
- **Retorno:** `Guid`.
- **Como usar:**

```csharp
api.OnRightClick(btn, args => Console.WriteLine($"Clique direito em ({args.PointerX}, {args.PointerY})"));
```

---

### `OnRightClickMenu`

```csharp
public Guid OnRightClickMenu(FormigaView view, Func<ViewEventArgs, ContextMenuOptions> menuFactory)
```

- **Para que serve:** Registra um menu de contexto construído dinamicamente toda vez que o usuário clica com o botão direito sobre `view`. Se `menuFactory(args)` retornar um `ContextMenuOptions` não nulo, abre-o automaticamente via `args.ShowContextMenu(opts)`.
- **Parâmetros:** `view` (`FormigaView`), `menuFactory` (`Func<ViewEventArgs, ContextMenuOptions>`).
- **Retorno:** `Guid`.
- **Como usar:**

```csharp
api.OnRightClickMenu(btn, args => new ContextMenuOptions
{
    Items =
    {
        new ContextMenuItem { Label = $"Botão em ({args.PointerX:0}, {args.PointerY:0})" }
    }
});
```

---

### `DeletePage`

```csharp
public void DeletePage(FormigaPage page)
```

- **Para que serve:** Encerra a janela informada e, recursivamente, todas as janelas filhas criadas a partir dela (`WindowManager.DeletePage`). Se for a janela principal, encerra toda a aplicação.
- **Parâmetros:** `page` (`FormigaPage`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.DeletePage(modal);
```

---

### `DeleteView`

```csharp
public bool DeleteView(FormigaView view)
```

- **Para que serve:** Remove o componente da página ou painel pai, libera seus eventos e estilos via `WindowManager.DeleteView` e, caso removido com sucesso, notifica o `DevModeManager`.
- **Parâmetros:** `view` (`FormigaView`).
- **Retorno:** `bool` — `true` se o componente foi encontrado e removido.
- **Como usar:**

```csharp
bool removed = api.DeleteView(btn);
```

---

### `UpdateView`

```csharp
public void UpdateView()
```

- **Para que serve:** Força o recálculo de layout e a renderização imediata em todas as janelas abertas (delega para `Application.UpdateView()`).
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.UpdateView();
```

---

### `ThemeApp`

```csharp
public void ThemeApp(FormigaTheme theme)

public void ThemeApp(ThemePreset preset)
```

- **Para que serve:** Aplica um tema global personalizado (`FormigaTheme`) ou um preset pronto (`ThemePreset`, utilizando `Application.Platform.DefaultFontFamily`) a toda a aplicação.
- **Parâmetros:**
  - Sobrecarga 1: `theme` (`FormigaTheme`).
  - Sobrecarga 2: `preset` (`ThemePreset`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.ThemeApp(ThemePreset.Glass);
```

---

### `ThemeView`

```csharp
public void ThemeView(FormigaView view, ViewStyle style)

public void ThemeView(FormigaPage page, ViewStyle style)
```

- **Para que serve:** Aplica um estilo personalizado (`ViewStyle`) a um componente específico (via `ThemeManager.ApplyViewStyle`) ou diretamente a uma `FormigaPage` (definindo `page.Style = style` e chamando `page.MarkDirty()`).
- **Parâmetros:**
  - Sobrecarga 1: `view` (`FormigaView`), `style` (`ViewStyle`).
  - Sobrecarga 2: `page` (`FormigaPage`), `style` (`ViewStyle`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.ThemeView(btn, new ViewStyle { BackgroundColor = FormigaColor.FromHex("#2563EB"), CornerRadius = 10f });
```

---

### `StartApp`

```csharp
public void StartApp()
```

- **Para que serve:** Inicia a aplicação, abre a janela principal (ou SplashScreen) e entra no loop de eventos e renderização (delega para `Application.StartApp()`).
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.StartApp();
```

---

### `StopApp`

```csharp
public void StopApp()
```

- **Para que serve:** Encerra a aplicação, fecha todas as janelas abertas e finaliza o loop principal (delega para `Application.StopApp()`).
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.StopApp();
```

---

### `HideConsole`

```csharp
public void HideConsole()
```

- **Para que serve:** Oculta a janela do console (delega para `Application.HideConsole()`).
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.HideConsole();
```

---

### `ShowConsole`

```csharp
public void ShowConsole()
```

- **Para que serve:** Exibe novamente a janela do console e desativa o ocultamento automático ao iniciar (delega para `Application.ShowConsole()`).
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.ShowConsole();
```

---

### `Dispose`

```csharp
public void Dispose()
```

- **Para que serve:** Libera todos os recursos da aplicação chamando `Application.Dispose()`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
using var api = new FormigaAPI();
// Dispose() chamado automaticamente ao sair do escopo
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    api.ThemeApp(ThemePreset.Dark);

    var main = api.CreatePage("Demo FormigaAPI", width: 820, height: 480);

    var title = api.CreateText(main, "Bem-vindo ao FormigaPresentationView", x: 24, y: 20, fontSize: 22f, bold: true);
    var panel = api.CreatePanel(main, new PanelOptions { X = 24, Y = 70, Width = 380, Height = 240, CornerRadius = 12f });

    var input = api.CreateTextBox(main, new InputOptions
    {
        X = 16,
        Y = 20,
        Width = 340,
        Placeholder = "Digite uma mensagem..."
    }, parentPanel: panel);

    var btnEnviar = api.CreateButton(main, "Mostrar Toast", x: 40, y: 150, onClick: () =>
    {
        string msg = string.IsNullOrWhiteSpace(input.Text) ? "Mensagem padrão!" : input.Text;
        api.ShowToast(main, msg, ToastType.Info);
    });

    api.AnimateOnEvent(btnEnviar, ViewEventType.OnClick, new FromToAnimationOptions
    {
        Property = AnimationProperty.Opacity,
        From = 0.6f,
        To = 1f,
        DurationSeconds = 0.25f
    });

    api.CreateButton(main, "Alternar Tema", x: 210, y: 150, onClick: () =>
    {
        bool isDark = api.Application.ThemeManager.CurrentTheme.IsDark;
        api.ThemeApp(isDark ? ThemePreset.Light : ThemePreset.Dark);
    });
});
```
