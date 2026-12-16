# FormigaRadioButton

- **Finalidade**: Controle de botão de opção exclusiva (RadioButton) com agrupamento automático por `GroupName` dentro do mesmo contêiner.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaRadioButton.cs`
- **Herança / Interfaces**: `public sealed class FormigaRadioButton : FormigaView` (herda `IDisposable`)

---

## Visão Geral

`FormigaRadioButton` permite escolher uma única opção entre várias alternativas mutuamente exclusivas.

Quando um `FormigaRadioButton` é marcado (`IsChecked = true` ou via `Select()`), ele localiza automaticamente todos os outros `FormigaRadioButton` irmãos no mesmo contêiner (`ParentPanel.Children` se estiver em um painel, ou `OwnerPage.Views` se estiver diretamente na página) que compartilham o mesmo `GroupName` (comparação case-insensitive) e desmarca-os, notificando `OnChanged(false)` em cada um deles antes de notificar `OnChanged(true)` no item selecionado.

---

## Tipos Auxiliares / Opções / Enums

### RadioButtonOptions

Classe de opções passada ao construtor de `FormigaRadioButton` ou a `FormigaAPI.CreateRadioButton(page, options, parentPanel)`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| :--- | :--- | :--- | :--- |
| `Text` | `string` | `"Opção"` | Texto do rótulo da opção. |
| `GroupName` | `string` | `"default"` | Nome do grupo de exclusão mútua (espaços/vazio caem para `"default"`). |
| `IsChecked` | `bool` | `false` | Indica se esta opção inicia selecionada. |
| `X` | `float` | `0f` | Posição horizontal (`Layout.X`). |
| `Y` | `float` | `0f` | Posição vertical (`Layout.Y`). |
| `Width` | `float` | `190f` | Largura inicial (`Layout.Width`). |
| `Height` | `float` | `28f` | Altura inicial (`Layout.Height`). |
| `FontSize` | `float?` | `null` | Tamanho da fonte do rótulo. |
| `FontColor` | `FormigaColor?` | `null` | Cor do texto do rótulo. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque quando selecionado. |
| `Opacity` | `float` | `1f` | Opacidade do controle (`0f` a `1f`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no contêiner. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no contêiner. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa do controle. |
| `OnChanged` | `Action<bool>?` | `null` | Callback disparado quando `IsChecked` muda. |

---

## Construtores

### FormigaRadioButton(RadioButtonOptions? options = null)

```csharp
public FormigaRadioButton(RadioButtonOptions? options = null)
```

- **Parâmetros**:
  - `options` (`RadioButtonOptions?`, opcional): configuração inicial do RadioButton. Quando `null`, cria a opção desmarcada com `Text = "Opção"` e `GroupName = "default"`.
- **Explicação**: Define `Text`, normaliza `GroupName` (usando `"default"` se for nulo/espaços), define o estado inicial `_isChecked` (sem disparar `OnChanged` durante a construção), aplica cores/opacidade/layout e registra `options.OnChanged`.
- **Como usar**:

```csharp
// Via FormigaAPI
var optBasico = api.CreateRadioButton(page, new RadioButtonOptions
{
    Text = "Plano Básico",
    GroupName = "planos",
    IsChecked = true,
    X = 24,
    Y = 24
});

// Instanciação direta dentro de um painel
var optPro = new FormigaRadioButton(new RadioButtonOptions
{
    Text = "Plano Pro",
    GroupName = "planos",
    X = 12,
    Y = 44
});
api.AddToPanel(panel, optPro);
```

---

## Propriedades e Eventos

### Propriedades

Além das propriedades herdadas de [`FormigaView`](./FormigaView.md):

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `CanFocus` | `bool` | `true` (`override get`) | Permite receber foco de teclado e mouse. |
| `Text` | `string` | `"Opção"` (`get; set`) | Texto do rótulo. Converte `null` em `string.Empty` e chama `Invalidate()`. |
| `GroupName` | `string` | `"default"` (`get; set`) | Identificador do grupo de exclusão mútua (case-insensitive). Nulo/vazio é normalizado para `"default"`. |
| `IsChecked` | `bool` | `false` (`get; set`) | Estado selecionado. Ao definir `true`, desmarca automaticamente irmãos do mesmo `GroupName`, chama `Invalidate()` e dispara `OnChanged`. |
| `FontSize` | `float?` | `null` (`get; set`) | Tamanho da fonte do rótulo. Chama `Invalidate()`. |
| `FontColor` | `FormigaColor?` | `null` (`get; set`) | Cor do texto do rótulo. Chama `Invalidate()`. |
| `AccentColor` | `FormigaColor?` | `null` (`get; set`) | Cor de destaque do círculo selecionado. Chama `Invalidate()`. |

### Eventos

| Evento | Tipo | Descrição |
| :--- | :--- | :--- |
| `OnChanged` | `event Action<bool>?` | Disparado sempre que o estado `IsChecked` deste RadioButton muda (`true` ao ser selecionado, `false` ao ser desmarcado). |

---

## Métodos

### Select

```csharp
public void Select()
```

- **Para que serve**: Seleciona este RadioButton caso ainda não esteja selecionado (`IsChecked = true`), desmarcando automaticamente todos os outros RadioButtons do mesmo `GroupName` no mesmo contêiner. Não faz nada se já estiver marcado.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
radioOpcaoB.Select();
```

---

### SetCheckedSilent (`internal`)

```csharp
internal void SetCheckedSilent(bool value)
```

- **Para que serve**: Método interno utilizado por `UncheckSiblings()` para atualizar o estado de um RadioButton irmão sem disparar recursivamente outra varredura de irmãos. Ainda invalida a renderização e invoca `OnChanged` quando o valor muda.
- **Parâmetros**:
  - `value` (`bool`): novo valor booleano de seleção.
- **Retorno**: `void`.
- **Como usar** *(interno ao assembly)*:

```csharp
outroRadio.SetCheckedSilent(false);
```

---

### Dispose

```csharp
public override void Dispose()
```

- **Para que serve**: Remove as inscrições de `OnChanged` e chama `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
radioOpcaoA.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaRadioButton", width: 520, height: 320);

    var selecao = api.CreateText(page, "Qualidade escolhida: Média", x: 24, y: 170, width: 420, bold: true);

    var rBaixa = api.CreateRadioButton(page, new RadioButtonOptions
    {
        Text = "Baixa (720p)",
        GroupName = "qualidade",
        X = 24,
        Y = 30,
        OnChanged = marcado => { if (marcado) selecao.Text = "Qualidade escolhida: Baixa"; }
    });

    var rMedia = api.CreateRadioButton(page, new RadioButtonOptions
    {
        Text = "Média (1080p)",
        GroupName = "qualidade",
        IsChecked = true,
        X = 24,
        Y = 66,
        AccentColor = FormigaColor.FromHex("#38BDF8"),
        OnChanged = marcado => { if (marcado) selecao.Text = "Qualidade escolhida: Média"; }
    });

    var rAlta = api.CreateRadioButton(page, new RadioButtonOptions
    {
        Text = "Alta (4K)",
        GroupName = "qualidade",
        X = 24,
        Y = 102,
        OnChanged = marcado => { if (marcado) selecao.Text = "Qualidade escolhida: Alta"; }
    });

    api.CreateButton(page, "Selecionar 4K", x: 24, y: 220, width: 150, height: 38,
        onClick: () => rAlta.Select());
});
```
