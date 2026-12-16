# FormigaText

- **Finalidade**: Componente de exibição de texto estático ou dinâmico renderizado com alta nitidez via SkiaSharp.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaText.cs`
- **Herança / Interfaces**: `public sealed class FormigaText : FormigaView` (herda `IDisposable`)

---

## Visão Geral

`FormigaText` é o componente responsável por exibir títulos, rótulos, parágrafos curtos, mensagens de status e valores dinâmicos na tela.

Diferente de `FormigaInput`, `FormigaText` não é editável pelo usuário e não recebe foco de teclado (`CanFocus` permanece `false`). Sempre que sua propriedade `Text` ou atributos tipográficos (`FontSize`, `FontColor`, `FontFamily`, `Bold`, `TextAlignment`) são alterados, o componente chama `Invalidate()` automaticamente para atualizar a renderização em tempo real.

---

## Tipos Auxiliares / Opções / Enums

### TextOptions

Classe de configuração utilizada no construtor de `FormigaText` e em `FormigaAPI.CreateText(page, options)`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| :--- | :--- | :--- | :--- |
| `Text` | `string` | `string.Empty` | Conteúdo textual exibido. |
| `X` | `float` | `0f` | Posição horizontal inicial (`Layout.X`). |
| `Y` | `float` | `0f` | Posição vertical inicial (`Layout.Y`). |
| `Width` | `float` | `300f` | Largura inicial (`Layout.Width`). |
| `Height` | `float` | `32f` | Altura inicial (`Layout.Height`). |
| `FontSize` | `float?` | `null` | Tamanho da fonte em pixels lógicos (usa o tema quando `null`). |
| `FontColor` | `FormigaColor?` | `null` | Cor do texto (usa o tema quando `null`). |
| `FontFamily` | `string?` | `null` | Família tipográfica personalizada (usa a fonte do tema quando `null`). |
| `Bold` | `bool` | `false` | Define se o texto é renderizado em negrito. |
| `Opacity` | `float` | `1f` | Opacidade do componente (`0f` a `1f`). |
| `TextAlignment` | `TextAlignment` | `TextAlignment.Left` | Alinhamento interno do texto dentro de `Bounds` (`Left`, `Center`, `Right`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal do componente no contêiner. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical do componente no contêiner. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa do componente. |
| `AutoSize` | `bool` | `false` | Quando `true`, habilita `Layout.AutoSize` para dimensionar automaticamente pelo conteúdo. |

---

## Construtores

### FormigaText(TextOptions? options = null)

```csharp
public FormigaText(TextOptions? options = null)
```

- **Parâmetros**:
  - `options` (`TextOptions?`, opcional): opções iniciais de texto, tipografia e layout. Quando `null`, cria o componente vazio com valores padrão.
- **Explicação**: Aplica todas as propriedades de `options`, configura `Layout.AutoSize = options.AutoSize` e define um preenchimento interno padrão `Layout.Padding = new Thickness(4f, 2f)`.
- **Como usar**:

```csharp
// Via FormigaAPI com TextOptions
var titulo = api.CreateText(page, new TextOptions
{
    Text = "Painel de Controle",
    X = 24,
    Y = 20,
    Width = 400,
    Height = 40,
    FontSize = 24f,
    Bold = true,
    FontColor = FormigaColor.FromHex("#F8FAFC"),
    TextAlignment = TextAlignment.Left
});

// Instanciação direta para inserir em um FormigaPanel
var legenda = new FormigaText(new TextOptions
{
    Text = "Status: Conectado",
    X = 12,
    Y = 12,
    AutoSize = true
});
api.AddToPanel(panel, legenda);
```

---

## Propriedades e Eventos

### Propriedades

Além das propriedades herdadas de [`FormigaView`](./FormigaView.md), `FormigaText` possui:

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `Text` | `string` | `string.Empty` (`get; set`) | Texto exibido no componente. Converte `null` em `string.Empty` e chama `Invalidate()` quando há alteração. |
| `FontSize` | `float?` | `null` (`get; set`) | Tamanho da fonte em pixels lógicos. Chama `Invalidate()`. |
| `FontColor` | `FormigaColor?` | `null` (`get; set`) | Cor do texto. Chama `Invalidate()`. |
| `FontFamily` | `string?` | `null` (`get; set`) | Nome da família de fonte (ex.: `"Segoe UI"`, `"Consolas"`). Chama `Invalidate()`. |
| `Bold` | `bool` | `false` (`get; set`) | Ativa ou desativa o peso negrito na renderização. Chama `Invalidate()`. |
| `TextAlignment` | `TextAlignment` | `TextAlignment.Left` (`get; set`) | Alinhamento horizontal do texto dentro dos limites do componente. Chama `Invalidate()`. |

### Eventos

Utiliza os eventos herdados de `FormigaView` (como `OnClick`, `OnHover`, `OnHoverExit`).

---

## Métodos

### MeasureContent

```csharp
public override SizeF? MeasureContent(FormigaTheme theme)
```

- **Para que serve**: Estima as dimensões naturais do texto quando `Layout.AutoSize` está habilitado. Usa `FontSize` (ou `Style?.FontSize`, ou `theme.Typography.BodyFontSize`), retornando largura `Math.Max(20f, _text.Length * (size * 0.58f))` e altura `size * 1.45f`.
- **Parâmetros**:
  - `theme` (`FormigaTheme`): tema ativo para consulta da tipografia padrão.
- **Retorno**: `SizeF?` com a largura e altura estimadas para o texto atual.
- **Como usar**:

```csharp
var label = api.CreateText(page, new TextOptions
{
    Text = "Carregando módulos...",
    X = 20,
    Y = 20,
    AutoSize = true
});

SizeF? estimado = label.MeasureContent(api.Application.ThemeManager.CurrentTheme);
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaText", width: 640, height: 320);

    // Sobrecarga simplificada da FormigaAPI
    var titulo = api.CreateText(
        page,
        text: "Monitor de Sistema",
        x: 30,
        y: 24,
        fontSize: 22f,
        fontColor: FormigaColor.FromHex("#38BDF8"),
        bold: true);

    // Sobrecarga completa com TextOptions
    var status = api.CreateText(page, new TextOptions
    {
        Text = "Aguardando comando...",
        X = 30,
        Y = 74,
        Width = 420,
        Height = 32,
        FontSize = 15f,
        FontFamily = "Consolas",
        TextAlignment = TextAlignment.Left
    });

    api.CreateButton(page, "Atualizar Status", x: 30, y: 130, width: 170, height: 38, onClick: () =>
    {
        status.Text = $"Atualizado às {DateTime.Now:HH:mm:ss}";
        status.FontColor = FormigaColor.FromHex("#22C55E");
        status.Bold = true;
    });
});
```
