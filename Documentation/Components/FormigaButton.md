# FormigaButton

- **Finalidade**: Componente interativo de botão com suporte a animações suaves de hover/clique, ícone opcional, cores personalizadas, foco e eventos de clique.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaButton.cs`
- **Herança / Interfaces**: `public sealed class FormigaButton : FormigaView` (herda `IDisposable`)

---

## Visão Geral

`FormigaButton` representa um botão clicável pronto para uso em formulários, barras de ação e diálogos no FormigaPresentationView.

Ele suporta:
- Rótulo textual (`Text`) e glifo/ícone opcional exibido à esquerda do texto (`Icon`).
- Customização completa de cores nos estados normal (`BackgroundColor`), hover (`HoverColor`), pressionado (`PressedColor`), fonte (`FontColor`) e borda (`BorderColor`).
- Arredondamento de bordas (`CornerRadius`), tamanho de fonte (`FontSize`) e opacidade (`Opacity`).
- Foco via teclado/mouse (`CanFocus => true`) e medição automática de conteúdo (`MeasureContent`).
- Criação simplificada ou avançada via `FormigaAPI.CreateButton(...)` ou instanciação direta com `ButtonOptions`.

---

## Tipos Auxiliares / Opções / Enums

### ButtonOptions

Classe de configuração passada ao construtor de `FormigaButton` ou ao método `FormigaAPI.CreateButton(page, options)`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| :--- | :--- | :--- | :--- |
| `Text` | `string` | `"Button"` | Texto exibido no botão. |
| `X` | `float` | `0f` | Posição horizontal inicial (`Layout.X`). |
| `Y` | `float` | `0f` | Posição vertical inicial (`Layout.Y`). |
| `Width` | `float` | `140f` | Largura inicial (`Layout.Width`). |
| `Height` | `float` | `38f` | Altura inicial (`Layout.Height`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo no estado normal (usa o tema quando `null`). |
| `HoverColor` | `FormigaColor?` | `null` | Cor de fundo ao passar o mouse (usa o tema quando `null`). |
| `PressedColor` | `FormigaColor?` | `null` | Cor de fundo enquanto pressionado (usa o tema quando `null`). |
| `FontColor` | `FormigaColor?` | `null` | Cor do texto e ícone (usa o tema quando `null`). |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda do botão (usa o tema quando `null`). |
| `FontSize` | `float?` | `null` | Tamanho da fonte em pixels lógicos (usa o tema quando `null`). |
| `CornerRadius` | `float?` | `null` | Raio de arredondamento dos cantos (usa o tema quando `null`). |
| `Opacity` | `float` | `1f` | Opacidade do botão (`0f` a `1f`). |
| `Icon` | `string?` | `null` | Glifo ou texto curto de ícone exibido antes do texto principal. |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no contêiner. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no contêiner. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa ao redor do botão. |
| `OnClick` | `Action?` | `null` | Callback simplificado executado quando o botão é clicado. |

---

## Construtores

### FormigaButton(ButtonOptions? options = null)

```csharp
public FormigaButton(ButtonOptions? options = null)
```

- **Parâmetros**:
  - `options` (`ButtonOptions?`, opcional): objeto de configuração inicial. Quando `null`, cria o botão com os valores padrão dos campos (`Text = "Button"` e `Layout` padrão de `FormigaView`).
- **Explicação**: Copia todas as configurações visuais e de layout de `options` para a instância. Se `options.OnClick` for informado, armazena-o em `PendingOptionsClick` e o vincula ao evento `OnClick` herdado de `FormigaView`. Quando o botão é criado via `FormigaAPI.CreateButton`, a API migra esse callback para o `EventManager` e limpa `PendingOptionsClick` para evitar disparos duplicados.
- **Como usar**:

```csharp
// Via FormigaAPI com ButtonOptions
var btnSalvar = api.CreateButton(page, new ButtonOptions
{
    Text = "Salvar",
    Icon = "💾",
    X = 24,
    Y = 24,
    Width = 150,
    Height = 40,
    CornerRadius = 8f,
    OnClick = () => Console.WriteLine("Salvo!")
});

// Instanciação direta (ex.: para adicionar em um FormigaPanel)
var btnDireto = new FormigaButton(new ButtonOptions
{
    Text = "Cancelar",
    X = 16,
    Y = 16,
    Width = 120,
    Height = 36
});
api.AddToPanel(panel, btnDireto);
```

---

## Propriedades e Eventos

### Propriedades

Além das propriedades herdadas de [`FormigaView`](./FormigaView.md), `FormigaButton` define:

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `PendingOptionsClick` | `Action?` | `null` (`internal get; internal set`) | Armazena temporariamente o callback `options.OnClick` para integração sem duplicidade entre o construtor direto e `FormigaAPI`. |
| `CanFocus` | `bool` | `true` (`override get`) | Permite que o botão receba foco de teclado e mouse. |
| `Text` | `string` | `"Button"` (`get; set`) | Rótulo exibido no botão. Converte `null` em `string.Empty` e chama `Invalidate()` ao mudar. |
| `Icon` | `string?` | `null` (`get; set`) | Glifo ou texto de ícone exibido antes do rótulo. Chama `Invalidate()` ao mudar. |
| `BackgroundColor` | `FormigaColor?` | `null` (`get; set`) | Cor de fundo no estado normal. Chama `Invalidate()`. |
| `HoverColor` | `FormigaColor?` | `null` (`get; set`) | Cor de fundo no estado hover. Chama `Invalidate()`. |
| `PressedColor` | `FormigaColor?` | `null` (`get; set`) | Cor de fundo no estado pressionado. Chama `Invalidate()`. |
| `FontColor` | `FormigaColor?` | `null` (`get; set`) | Cor da fonte do rótulo e ícone. Chama `Invalidate()`. |
| `BorderColor` | `FormigaColor?` | `null` (`get; set`) | Cor da borda do botão. Chama `Invalidate()`. |
| `FontSize` | `float?` | `null` (`get; set`) | Tamanho da fonte em pixels lógicos. Chama `Invalidate()`. |
| `CornerRadius` | `float?` | `null` (`get; set`) | Raio de arredondamento dos cantos. Chama `Invalidate()`. |

### Eventos

Utiliza os eventos herdados de `FormigaView`, com destaque para `OnClick`, `OnRightClick`, `OnHover`, `OnHoverExit`, `OnFocus` e `OnBlur`.

---

## Métodos

### MeasureContent

```csharp
public override SizeF? MeasureContent(FormigaTheme theme)
```

- **Para que serve**: Calcula o tamanho natural estimado do botão quando `Layout.AutoSize` está ativo. Considera `FontSize` (ou `Style?.FontSize`, ou `theme.Typography.BodyFontSize`) e o texto combinado com o ícone (`"{Icon}  {Text}"` quando `Icon` não é vazio). A largura mínima retornada é `64f` (`Math.Max(64f, display.Length * (size * 0.62f))`) e a altura estimada é `size * 1.6f`.
- **Parâmetros**:
  - `theme` (`FormigaTheme`): tema ativo usado como fallback para o tamanho da fonte.
- **Retorno**: `SizeF?` contendo a largura e altura estimadas do conteúdo.
- **Como usar**:

```csharp
var btn = api.CreateButton(page, new ButtonOptions
{
    Text = "Confirmar Operação",
    Icon = "✓",
    X = 20,
    Y = 20
});

btn.Layout.AutoSize = true;
SizeF? tamanho = btn.MeasureContent(api.Application.ThemeManager.CurrentTheme);
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaButton", width: 640, height: 360);
    int cliques = 0;

    var contador = api.CreateText(page, "Cliques: 0", x: 30, y: 30, fontSize: 18f, bold: true);

    // Criação via sobrecarga com ButtonOptions
    var btnIncrementar = api.CreateButton(page, new ButtonOptions
    {
        Text = "Incrementar",
        Icon = "+",
        X = 30,
        Y = 80,
        Width = 170,
        Height = 42,
        BackgroundColor = FormigaColor.FromHex("#2563EB"),
        HoverColor = FormigaColor.FromHex("#1D4ED8"),
        PressedColor = FormigaColor.FromHex("#1E40AF"),
        FontColor = FormigaColor.White,
        CornerRadius = 8f,
        OnClick = () =>
        {
            cliques++;
            contador.Text = $"Cliques: {cliques}";
        }
    });

    // Criação via sobrecarga simplificada da FormigaAPI
    var btnResetar = api.CreateButton(
        page,
        text: "Zerar",
        x: 215,
        y: 80,
        width: 110,
        height: 42,
        onClick: () =>
        {
            cliques = 0;
            contador.Text = "Cliques: 0";
            btnIncrementar.Text = "Incrementar";
        });

    btnResetar.OnHover += _ => btnResetar.BorderColor = FormigaColor.FromHex("#F59E0B");
    btnResetar.OnHoverExit += _ => btnResetar.BorderColor = null;
});
```
