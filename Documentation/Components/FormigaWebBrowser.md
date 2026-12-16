# FormigaWebBrowser

- **Finalidade:** Componente navegador Web embarcado e multiplataforma (Windows, Linux e macOS) que carrega e renderiza páginas HTTP/HTTPS, arquivos HTML locais ou conteúdo HTML direto dentro da posição e dimensões exatas configuradas, com barra de navegação, barra de endereço editável, histórico Voltar/Avançar, links clicáveis, carregamento assíncrono de imagens e rolagem vertical.
- **Namespace:** `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte:** `APIFormiga/Components/FormigaWebBrowser.cs`
- **Herança / Interfaces:** `FormigaWebBrowser : FormigaView` (`public sealed partial class`)

---

## Visão Geral

`FormigaWebBrowser` oferece uma visualização Web leve e totalmente integrada ao motor SkiaSharp do FormigaPresentationView, sem depender de WebView nativo por sistema operacional. Ele faz download assíncrono de páginas via `HttpClient` compartilhado (com timeout de 12 segundos), interpreta o HTML em blocos semânticos (`WebDocumentBlock`: títulos `h1`–`h6`, parágrafos, listas, blocos de código, citações, divisores, links e imagens com cache em `SKBitmap`) e respeita exatamente `Layout.X`, `Layout.Y`, `Layout.Width` e `Layout.Height`.

O componente suporta:
- URLs `http://`, `https://`, `file://`, caminhos locais de arquivo existentes (convertidos automaticamente para `file://`), páginas internas `about:blank`, `about:formiga` e `about:html`.
- Navegação por barra de endereço editável, botões **Voltar**, **Avançar**, **Recarregar**, **Ir** e **Abrir no navegador externo**.
- Resolução de URLs relativas para links clicáveis e imagens (baixadas em segundo plano e decodificadas com `SKBitmap`).
- Sincronização segura com a thread principal via `DispatchToMainThread` (vinculada automaticamente por `api.CreateWebBrowser`).

---

## Tipos Auxiliares, Opções e Enums

### Enum `WebBrowserAction`

Ações dos botões da barra de navegação superior do `FormigaWebBrowser`.

| Valor | Descrição |
| --- | --- |
| `None` | Nenhuma ação. |
| `Back` | Voltar para a URL anterior no histórico. |
| `Forward` | Avançar para a próxima URL no histórico. |
| `Reload` | Recarregar a URL ou HTML atual. |
| `Go` | Navegar para o endereço digitado na barra de endereço. |
| `OpenExternal` | Abrir a URL atual no navegador padrão do sistema operacional. |

### Enum `WebBlockKind`

Tipo de bloco semântico extraído do documento HTML para renderização embarcada.

| Valor | Tags HTML correspondentes |
| --- | --- |
| `Heading1` | `<h1>` |
| `Heading2` | `<h2>` |
| `Heading3` | `<h3>`, `<h4>`, `<h5>`, `<h6>` |
| `Paragraph` | `<p>`, `<tr>` ou texto puro (fallback) |
| `ListItem` | `<li>` |
| `CodeBlock` | `<pre>`, `<code>` |
| `Quote` | `<blockquote>` |
| `Link` | `<a href="...">` (blocos diretos ou links extraídos dentro de containers) |
| `Divider` | `<hr>` |
| `Image` | `<img src="..." alt="...">` |

### Classe `WebDocumentBlock`

Bloco estruturado extraído do HTML e renderizado verticalmente na viewport do navegador.

| Propriedade | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Kind` | `WebBlockKind` | `init` | Tipo semântico do bloco. |
| `Text` | `string` | `string.Empty` (`init`) | Texto limpo do bloco (ou texto alternativo `alt` para imagens). |
| `Href` | `string?` | `null` (`init`) | URL resolvida do destino quando `Kind == WebBlockKind.Link`. |
| `ImageUrl` | `string?` | `null` (`init`) | URL resolvida da imagem quando `Kind == WebBlockKind.Image`. |
| `BackgroundColor` | `FormigaColor?` | `null` (`init`) | Cor de fundo extraída de `style="background-color:#..."` ou `background:#...`. |
| `TextColor` | `FormigaColor?` | `null` (`init`) | Cor de texto extraída de `style="color:#..."`. |

### Classe `WebLinkHitRegion`

Área geométrica clicável de um link renderizado na viewport de conteúdo.

| Propriedade | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `Bounds` | `RectF` | `required init` | Retângulo clicável do link. |
| `Href` | `string` | `required init` | Endereço de destino do link. |
| `Text` | `string` | `required init` | Texto visível do link. |

### Classe `WebBrowserOptions`

Opções de criação do navegador via `new FormigaWebBrowser(options)` ou `api.CreateWebBrowser(page, options, parentPanel)`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Url` | `string` | `string.Empty` | URL inicial para carregar (ex.: `"https://example.com"` ou `"file:///..."`). |
| `HtmlContent` | `string?` | `null` | Conteúdo HTML direto opcional para renderização imediata offline/local (tem prioridade sobre `Url` na inicialização). |
| `ShowNavigationBar` | `bool` | `true` | Exibe a barra superior com botões e campo de endereço. |
| `ShowStatusBar` | `bool` | `true` | Exibe a barra inferior de status. |
| `NavigationBarHeight` | `float` | `38f` | Altura da barra de navegação (clamp `[30f, 56f]`). |
| `StatusBarHeight` | `float` | `24f` | Altura da barra de status (clamp `[18f, 40f]`). |
| `X` | `float` | `0f` | Posição X inicial. |
| `Y` | `float` | `0f` | Posição Y inicial. |
| `Width` | `float` | `640f` | Largura inicial. |
| `Height` | `float` | `420f` | Altura inicial. |
| `CornerRadius` | `float?` | `null` | Raio de arredondamento opcional. |
| `Opacity` | `float` | `1f` | Opacidade inicial (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda customizada. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque (links, foco, barra ativa). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `OnNavigated` | `Action<string>?` | `null` | Callback inscrito em `OnNavigated`. |
| `OnTitleChanged` | `Action<string>?` | `null` | Callback inscrito em `OnTitleChanged`. |
| `OnLoadFailed` | `Action<string, string>?` | `null` | Callback inscrito em `OnLoadFailed`. |

---

## Construtores

### `FormigaWebBrowser(WebBrowserOptions? options = null)`

```csharp
public FormigaWebBrowser(WebBrowserOptions? options = null)
```

- **Parâmetros:**
  - `options`: Opções iniciais opcionais. Se `null`, cria a instância vazia com propriedades padrão.
- **Comportamento:** Configura layout, aparência, eventos e decide o conteúdo inicial nesta ordem:
  1. Se `options.HtmlContent` não estiver em branco, chama `LoadHtml(options.HtmlContent, ...)`.
  2. Senão, se `options.Url` não estiver em branco, normaliza a URL e chama `Navigate(...)`.
  3. Senão, carrega a página interna de boas-vindas (`about:formiga`).
- **Exemplo:**
```csharp
var browser = api.CreateWebBrowser(page, new WebBrowserOptions
{
    Url = "https://example.com",
    X = 20f,
    Y = 20f,
    Width = 860f,
    Height = 520f
});
```

---

## Constantes, Propriedades e Eventos

### Constantes

| Nome | Tipo | Valor | Descrição |
| --- | --- | --- | --- |
| `ScrollbarWidth` | `const float` | `10f` | Largura reservada para a barra de rolagem vertical quando visível. |

### Propriedades

| Nome | Tipo | Acesso / Padrão | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `override get` (`true`) | Permite foco para digitação na barra de endereço e rolagem. |
| `DispatchToMainThread` | `Action<Action>?` | `internal get; set;` (`null`) | Despachante da aplicação usado para executar atualizações assíncronas de rede/imagem na thread principal. |
| `Url` | `string` | `get` (`""`) | URL atualmente carregada. |
| `AddressText` | `string` | `get; set;` (`""`) | Texto atualmente exibido/editado na barra de endereço. |
| `PageTitle` | `string` | `get` (`"Nova guia"`) | Título extraído de `<title>` ou derivado da URL. |
| `HtmlContent` | `string` | `get` (`""`) | Código-fonte HTML bruto do documento atual. |
| `StatusMessage` | `string` | `get` (`"Pronto"`) | Mensagem exibida na barra de status inferior. |
| `IsLoading` | `bool` | `get` (`false`) | Indica se há uma requisição HTTP em andamento. |
| `IsAddressFocused` | `bool` | `get; internal set;` (`false`) | Indica se a barra de endereço está em foco de digitação. |
| `ShowNavigationBar` | `bool` | `get; set;` (`true`) | Exibe/oculta a barra de navegação e recalcula limites de rolagem. |
| `ShowStatusBar` | `bool` | `get; set;` (`true`) | Exibe/oculta a barra de status e recalcula limites de rolagem. |
| `NavigationBarHeight` | `float` | `get; set;` (`38f`) | Altura da barra de navegação (clamp `[30f, 56f]`). |
| `StatusBarHeight` | `float` | `get; set;` (`24f`) | Altura da barra de status (clamp `[18f, 40f]`). |
| `CornerRadius` | `float?` | `get; set;` (`null`) | Raio de arredondamento opcional. |
| `BackgroundColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de fundo customizada. |
| `BorderColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de borda customizada. |
| `AccentColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de destaque customizada. |
| `DocumentBackgroundColor` | `FormigaColor?` | `get` (`null`) | Cor de fundo extraída do atributo `bgcolor` ou `background-color` da tag `<body>` do HTML carregado. |
| `CanGoBack` | `bool` | `get` | Indica se há histórico para voltar (`_backStack.Count > 0`). |
| `CanGoForward` | `bool` | `get` | Indica se há histórico para avançar (`_forwardStack.Count > 0`). |
| `DocumentBlocks` | `IReadOnlyList<WebDocumentBlock>` | `get` | Lista somente leitura dos blocos semânticos extraídos do HTML atual. |
| `LinkHitRegions` | `IReadOnlyList<WebLinkHitRegion>` | `get` | Regiões clicáveis dos links calculadas na última renderização. |
| `HoveredAction` | `WebBrowserAction` | `get; internal set;` (`None`) | Botão da barra de navegação sob o cursor. |
| `HoveredLinkHref` | `string?` | `get; internal set;` (`null`) | URL do link atualmente sob o cursor. |
| `IsVerticalScrollbarHovered` | `bool` | `get; internal set;` (`false`) | Indica se o cursor está sobre a barra de rolagem vertical. |
| `ScrollY` | `float` | `get; set;` (`0f`) | Posição atual de rolagem vertical (clamp `[0f, MaxScrollY]`). |
| `MaxScrollY` | `float` | `get; private set;` (`0f`) | Limite máximo de rolagem vertical. |
| `HasVerticalScrollbar` | `bool` | `get` | Retorna `true` quando `MaxScrollY > 0.5f`. |

### Eventos

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `OnNavigated` | `event Action<string>?` | Disparado após concluir o carregamento de HTML ou de uma URL, passando a URL final carregada. |
| `OnTitleChanged` | `event Action<string>?` | Disparado após o parse do documento, passando o novo `PageTitle`. |
| `OnLoadFailed` | `event Action<string, string>?` | Disparado em caso de falha de rede ou arquivo inexistente, passando `(targetUrl, errorMessage)`. |

---

## Métodos

### `GetNavigationBarRect`

```csharp
public RectF GetNavigationBarRect()
```

- **Para que serve:** Retorna o retângulo da barra de navegação no topo do componente (ou altura `0f` se `ShowNavigationBar == false`).
- **Parâmetros:** Nenhum.
- **Retorno:** `RectF`.
- **Como usar:**
```csharp
RectF navBar = browser.GetNavigationBarRect();
```

---

### `GetStatusBarRect`

```csharp
public RectF GetStatusBarRect()
```

- **Para que serve:** Retorna o retângulo da barra de status na parte inferior do componente (ou altura `0f` se `ShowStatusBar == false`).
- **Parâmetros:** Nenhum.
- **Retorno:** `RectF`.
- **Como usar:**
```csharp
RectF statusBar = browser.GetStatusBarRect();
```

---

### `GetContentViewportRect`

```csharp
public RectF GetContentViewportRect()
```

- **Para que serve:** Retorna a área útil onde o documento HTML é renderizado, descontando a barra de navegação, a barra de status e a largura da barra de rolagem vertical (`ScrollbarWidth`) quando `HasVerticalScrollbar` for `true`.
- **Parâmetros:** Nenhum.
- **Retorno:** `RectF`.
- **Como usar:**
```csharp
RectF viewport = browser.GetContentViewportRect();
```

---

### `GetNavigationControlRects`

```csharp
public (RectF BackBtn, RectF ForwardBtn, RectF ReloadBtn, RectF AddressRect, RectF GoBtn, RectF ExternalBtn) GetNavigationControlRects()
```

- **Para que serve:** Calcula os retângulos dos 6 controles internos da barra de navegação: Voltar, Avançar, Recarregar, Campo de Endereço, Botão Ir e Botão Abrir Externo.
- **Parâmetros:** Nenhum.
- **Retorno:** Tupla com os 6 `RectF` (ou `default` se `ShowNavigationBar == false`).
- **Como usar:**
```csharp
var (back, fwd, reload, addr, go, ext) = browser.GetNavigationControlRects();
```

---

### `HitTestNavigationAction`

```csharp
public WebBrowserAction HitTestNavigationAction(float localX, float localY)
```

- **Para que serve:** Identifica qual botão da barra de navegação contém o ponto `(localX, localY)`.
- **Parâmetros:** `localX`, `localY` — Coordenadas do ponto.
- **Retorno:** `WebBrowserAction` correspondente ou `WebBrowserAction.None`.
- **Como usar:**
```csharp
WebBrowserAction action = browser.HitTestNavigationAction(mouseX, mouseY);
```

---

### `IsPointInAddressBar`

```csharp
public bool IsPointInAddressBar(float localX, float localY)
```

- **Para que serve:** Verifica se `(localX, localY)` está dentro do retângulo editável da barra de endereço (`AddressRect`).
- **Parâmetros:** `localX`, `localY` — Coordenadas do ponto.
- **Retorno:** `bool`.
- **Como usar:**
```csharp
bool clickedAddress = browser.IsPointInAddressBar(mouseX, mouseY);
```

---

### `HitTestLink`

```csharp
public string? HitTestLink(float localX, float localY)
```

- **Para que serve:** Verifica se `(localX, localY)` dentro da viewport de conteúdo atinge alguma região clicável de link em `LinkHitRegions`.
- **Parâmetros:** `localX`, `localY` — Coordenadas do ponto.
- **Retorno:** A URL (`Href`) do link atingido ou `null`.
- **Como usar:**
```csharp
string? href = browser.HitTestLink(mouseX, mouseY);
if (href is not null)
    browser.Navigate(href);
```

---

### `GetVerticalScrollbarTrackRect`

```csharp
public RectF GetVerticalScrollbarTrackRect()
```

- **Para que serve:** Retorna o retângulo da trilha da barra de rolagem vertical no lado direito da viewport (ou `RectF(0, 0, 0, 0)` se não houver scrollbar).
- **Parâmetros:** Nenhum.
- **Retorno:** `RectF`.
- **Como usar:**
```csharp
RectF track = browser.GetVerticalScrollbarTrackRect();
```

---

### `GetVerticalScrollbarThumbRect`

```csharp
public RectF GetVerticalScrollbarThumbRect()
```

- **Para que serve:** Calcula o retângulo do indicador (*thumb*) da barra de rolagem vertical proporcional à razão entre a viewport e a altura total do conteúdo, posicionado conforme `ScrollY / MaxScrollY`.
- **Parâmetros:** Nenhum.
- **Retorno:** `RectF`.
- **Como usar:**
```csharp
RectF thumb = browser.GetVerticalScrollbarThumbRect();
```

---

### `LoadHtml`

```csharp
public void LoadHtml(string html, string? baseUrl = null, bool pushHistory = false)
```

- **Para que serve:** Carrega e renderiza imediatamente uma string HTML sem realizar requisições HTTP. Cancela qualquer carregamento em andamento, opcionalmente empilha a URL anterior no histórico de voltar (`pushHistory: true`), faz parse dos blocos semânticos, reseta `ScrollY = 0f`, atualiza `StatusMessage` e dispara `OnTitleChanged` e `OnNavigated`.
- **Parâmetros:**
  - `html`: Conteúdo HTML a renderizar.
  - `baseUrl`: URL base opcional para exibição e resolução de links/imagens relativos (padrão `"about:html"`).
  - `pushHistory`: Quando `true`, registra a URL atual na pilha Voltar e limpa a pilha Avançar.
- **Retorno:** `void`.
- **Como usar:**
```csharp
browser.LoadHtml("""
    <html>
      <head><title>Relatório Local</title></head>
      <body>
        <h1>Relatório Gerado</h1>
        <p>Total de itens processados: 128.</p>
        <a href="about:formiga">Página inicial</a>
      </body>
    </html>
    """, baseUrl: "about:relatorio", pushHistory: true);
```

---

### `Navigate`

```csharp
public void Navigate(string url, bool pushHistory = true)
```

- **Para que serve:** Navega para uma URL normalizada (`https://` adicionado automaticamente se não houver esquema nem arquivo local correspondente). Suporta `about:blank`, `about:formiga`, arquivos locais (`file://` ou caminho de disco existente) e requisições assíncronas HTTP/HTTPS com pré-carregamento automático de imagens `<img>`. Em caso de erro, renderiza uma página HTML de fallback e dispara `OnLoadFailed`.
- **Parâmetros:**
  - `url`: Endereço de destino (ignorado se nulo ou em branco).
  - `pushHistory`: Define se a URL atual deve ser salva na pilha Voltar (padrão `true`).
- **Retorno:** `void`.
- **Como usar:**
```csharp
browser.Navigate("https://learn.microsoft.com");
// ou caminho local:
browser.Navigate(@"C:\docs\manual.html");
```

---

### `GoBack`

```csharp
public void GoBack()
```

- **Para que serve:** Retorna à página anterior na pilha de histórico (`CanGoBack`), movendo a URL atual para a pilha Avançar e chamando `Navigate(prev, pushHistory: false)`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
if (browser.CanGoBack)
    browser.GoBack();
```

---

### `GoForward`

```csharp
public void GoForward()
```

- **Para que serve:** Avança para a próxima página na pilha de histórico (`CanGoForward`), movendo a URL atual para a pilha Voltar e chamando `Navigate(next, pushHistory: false)`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
if (browser.CanGoForward)
    browser.GoForward();
```

---

### `Reload`

```csharp
public void Reload()
```

- **Para que serve:** Recarrega o conteúdo atual sem alterar o histórico. Para páginas `about:html*`, reprocessa `HtmlContent` via `LoadHtml`; para demais URLs, chama `Navigate(Url, pushHistory: false)`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
browser.Reload();
```

---

### `NavigateFromAddressBar`

```csharp
public void NavigateFromAddressBar()
```

- **Para que serve:** Retira o foco da barra de endereço (`IsAddressFocused = false`) e navega para o texto atual de `AddressText` registrando no histórico.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
browser.AddressText = "example.com";
browser.NavigateFromAddressBar();
```

---

### `OpenInExternalBrowser`

```csharp
public void OpenInExternalBrowser()
```

- **Para que serve:** Abre `Url` no navegador padrão do sistema operacional usando `Process.Start` com `UseShellExecute = true`. Ignora URLs vazias ou com esquema `about:`. Em caso de exceção, registra o erro em `StatusMessage`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
browser.OpenInExternalBrowser();
```

---

### `ScrollBy`

```csharp
public void ScrollBy(float deltaY)
```

- **Para que serve:** Desloca `ScrollY` em `deltaY` pixels caso haja conteúdo rolável (`MaxScrollY > 0f`).
- **Parâmetros:** `deltaY` — Incremento vertical (positivo para baixo, negativo para cima).
- **Retorno:** `void`.
- **Como usar:**
```csharp
browser.ScrollBy(60f);
```

---

### `HandleLinkClick` *(internal)*

```csharp
internal void HandleLinkClick(string href)
```

- **Para que serve:** Resolve `href` relativamente à `Url` atual e inicia `Navigate(target, pushHistory: true)`.
- **Parâmetros:** `href` — Destino do link clicado.
- **Retorno:** `void`.

---

### `InsertAddressText` *(internal)*

```csharp
internal void InsertAddressText(string text)
```

- **Para que serve:** Anexa texto digitado (removendo `\r` e `\n`) a `AddressText` quando `IsAddressFocused` for `true` e invalida a view.
- **Parâmetros:** `text` — Caracteres inseridos.
- **Retorno:** `void`.

---

### `BackspaceAddress` *(internal)*

```csharp
internal void BackspaceAddress()
```

- **Para que serve:** Remove o último caractere de `AddressText` quando `IsAddressFocused` for `true` e houver texto, invalidando a view.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

---

### `SetLayoutMetrics` *(internal)*

```csharp
internal void SetLayoutMetrics(float contentHeight, List<WebLinkHitRegion> linkRegions)
```

- **Para que serve:** Recebe do renderizador a altura total medida do documento e as regiões clicáveis de links calculadas no frame, chamando `UpdateScrollBounds()`.
- **Parâmetros:** `contentHeight`, `linkRegions`.
- **Retorno:** `void`.

---

### `GetCachedImage` *(internal)*

```csharp
internal SKBitmap? GetCachedImage(string imageUrl)
```

- **Para que serve:** Retorna o `SKBitmap` já decodificado em cache para `imageUrl`, ou `null` se a imagem ainda estiver carregando ou indisponível.
- **Parâmetros:** `imageUrl` — URL resolvida da imagem.
- **Retorno:** `SKBitmap?`.

---

### `UpdateScrollBounds` *(internal)*

```csharp
internal void UpdateScrollBounds()
```

- **Para que serve:** Recalcula `MaxScrollY` a partir de `_contentHeight` e da altura de `GetContentViewportRect()`, ajustando `ScrollY` ao novo intervalo válido.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve:** Cancela e descarta requisições HTTP pendentes (`_loadCts`), libera todos os `SKBitmap` armazenados no cache de imagens, limpa blocos/regiões de links e assinantes de eventos (`OnNavigated`, `OnTitleChanged`, `OnLoadFailed`), e chama `base.Dispose()`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
browser.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Navegador Embarcado", width: 980, height: 660);
    var titleText = api.CreateText(page, "Título: Carregando...", x: 20, y: 12, width: 700, bold: true);

    var browser = api.CreateWebBrowser(page, new WebBrowserOptions
    {
        HtmlContent = """
            <html>
              <head><title>Portal Interno</title></head>
              <body style="background-color:#FFFFFF">
                <h1>Portal Interno Formiga</h1>
                <p>Conteúdo HTML carregado instantaneamente de forma offline.</p>
                <h2>Acesso rápido</h2>
                <li>Documentação local embarcada</li>
                <li>Suporte a navegação HTTP/HTTPS e arquivos locais</li>
                <blockquote>Use a barra de endereço acima para abrir qualquer site.</blockquote>
                <hr/>
                <a href="https://example.com">Visitar example.com</a>
              </body>
            </html>
            """,
        Url = "about:portal",
        X = 20f,
        Y = 56f,
        Width = 940f,
        Height = 540f,
        ShowNavigationBar = true,
        ShowStatusBar = true,
        OnTitleChanged = title => titleText.Text = $"Título: {title}",
        OnNavigated = url => api.ShowToast(page, $"Carregado: {url}", ToastType.Info, 2.0f),
        OnLoadFailed = (url, err) => api.ShowToast(page, $"Falha ao abrir {url}: {err}", ToastType.Error, 4.0f)
    });

    api.CreateButton(page, "Carregar example.com", x: 20, y: 608, width: 180, height: 34,
        onClick: () => browser.Navigate("https://example.com"));

    api.CreateButton(page, "Página Inicial", x: 212, y: 608, width: 140, height: 34,
        onClick: () => browser.Navigate("about:formiga"));

    api.CreateButton(page, "Abrir no Navegador", x: 364, y: 608, width: 170, height: 34,
        onClick: () => browser.OpenInExternalBrowser());
});
```
