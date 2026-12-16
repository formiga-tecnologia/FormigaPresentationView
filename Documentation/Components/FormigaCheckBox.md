# FormigaCheckBox

- **Finalidade**: Controle de caixa de seleção booleana (CheckBox) com rótulo, cor de destaque personalizável e evento de mudança de estado.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaCheckBox.cs`
- **Herança / Interfaces**: `public sealed class FormigaCheckBox : FormigaView` (herda `IDisposable`)

---

## Visão Geral

`FormigaCheckBox` permite que o usuário marque ou desmarque uma opção independente (`true` / `false`), sendo ideal para configurações, filtros, aceitação de termos e sinalizadores booleanos.

Ele suporta foco via teclado/mouse (`CanFocus => true`), personalização de cor de destaque (`AccentColor`) e fonte (`FontSize`, `FontColor`), alternância programática por `Toggle()` e notificação imediata via evento `OnChanged`.

---

## Tipos Auxiliares / Opções / Enums

### CheckBoxOptions

Classe de opções passada ao construtor de `FormigaCheckBox` ou a `FormigaAPI.CreateCheckBox(page, options, parentPanel)`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| :--- | :--- | :--- | :--- |
| `Text` | `string` | `"CheckBox"` | Rótulo exibido ao lado da caixa de seleção. |
| `IsChecked` | `bool` | `false` | Estado inicial marcado (`true`) ou desmarcado (`false`). |
| `X` | `float` | `0f` | Posição horizontal (`Layout.X`). |
| `Y` | `float` | `0f` | Posição vertical (`Layout.Y`). |
| `Width` | `float` | `210f` | Largura inicial (`Layout.Width`). |
| `Height` | `float` | `28f` | Altura inicial (`Layout.Height`). |
| `FontSize` | `float?` | `null` | Tamanho da fonte do rótulo (usa o tema quando `null`). |
| `FontColor` | `FormigaColor?` | `null` | Cor do texto do rótulo (usa o tema quando `null`). |
| `AccentColor` | `FormigaColor?` | `null` | Cor de preenchimento/destaque quando marcado (usa o tema quando `null`). |
| `Opacity` | `float` | `1f` | Opacidade do controle (`0f` a `1f`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no contêiner. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no contêiner. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa do controle. |
| `OnChanged` | `Action<bool>?` | `null` | Callback executado quando `IsChecked` muda. |

---

## Construtores

### FormigaCheckBox(CheckBoxOptions? options = null)

```csharp
public FormigaCheckBox(CheckBoxOptions? options = null)
```

- **Parâmetros**:
  - `options` (`CheckBoxOptions?`, opcional): configurações iniciais. Quando `null`, cria a CheckBox desmarcada com `Text = "CheckBox"`.
- **Explicação**: Copia texto, estado inicial (sem disparar `OnChanged` na inicialização), cores, opacidade e layout, e registra `options.OnChanged` caso informado.
- **Como usar**:

```csharp
// Via FormigaAPI
var chkAtivo = api.CreateCheckBox(page, new CheckBoxOptions
{
    Text = "Habilitar notificações",
    IsChecked = true,
    X = 24,
    Y = 24,
    OnChanged = marcado => Console.WriteLine($"Notificações: {marcado}")
});

// Instanciação direta para adicionar a um FormigaPanel
var chkDireto = new FormigaCheckBox(new CheckBoxOptions
{
    Text = "Salvar automaticamente",
    X = 12,
    Y = 12
});
api.AddToPanel(panel, chkDireto);
```

---

## Propriedades e Eventos

### Propriedades

Além das propriedades herdadas de [`FormigaView`](./FormigaView.md):

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `CanFocus` | `bool` | `true` (`override get`) | Permite receber foco de teclado e mouse. |
| `Text` | `string` | `"CheckBox"` (`get; set`) | Texto do rótulo. Converte `null` em `string.Empty` e chama `Invalidate()` se alterado. |
| `IsChecked` | `bool` | `false` (`get; set`) | Estado atual da seleção. Ao mudar, chama `Invalidate()` e dispara `OnChanged`. |
| `FontSize` | `float?` | `null` (`get; set`) | Tamanho da fonte do rótulo. Chama `Invalidate()`. |
| `FontColor` | `FormigaColor?` | `null` (`get; set`) | Cor do texto do rótulo. Chama `Invalidate()`. |
| `AccentColor` | `FormigaColor?` | `null` (`get; set`) | Cor de destaque da caixa marcada. Chama `Invalidate()`. |

### Eventos

| Evento | Tipo | Descrição |
| :--- | :--- | :--- |
| `OnChanged` | `event Action<bool>?` | Disparado sempre que `IsChecked` alterna seu valor, passando o novo estado booleano. |

---

## Métodos

### Toggle

```csharp
public void Toggle()
```

- **Para que serve**: Inverte o valor atual de `IsChecked` (`IsChecked = !IsChecked`), invalidando a renderização e disparando `OnChanged`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
checkBox.Toggle();
```

---

### Dispose

```csharp
public override void Dispose()
```

- **Para que serve**: Limpa as inscrições do evento `OnChanged` e chama `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
checkBox.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaCheckBox", width: 520, height: 300);

    var status = api.CreateText(page, "Modo escuro: Desativado | Som: Ativado", x: 24, y: 150, width: 460);

    FormigaCheckBox? chkSom = null;
    FormigaCheckBox? chkEscuro = null;

    void AtualizarStatus()
    {
        status.Text = $"Modo escuro: {(chkEscuro!.IsChecked ? "Ativado" : "Desativado")} | Som: {(chkSom!.IsChecked ? "Ativado" : "Desativado")}";
    }

    chkEscuro = api.CreateCheckBox(page, new CheckBoxOptions
    {
        Text = "Ativar modo escuro",
        IsChecked = false,
        X = 24,
        Y = 30,
        AccentColor = FormigaColor.FromHex("#8B5CF6"),
        OnChanged = _ => AtualizarStatus()
    });

    chkSom = api.CreateCheckBox(page, new CheckBoxOptions
    {
        Text = "Ativar efeitos sonoros",
        IsChecked = true,
        X = 24,
        Y = 70,
        AccentColor = FormigaColor.FromHex("#22C55E"),
        OnChanged = _ => AtualizarStatus()
    });

    api.CreateButton(page, "Inverter Todas", x: 24, y: 200, width: 160, height: 38, onClick: () =>
    {
        chkEscuro.Toggle();
        chkSom.Toggle();
    });
});
```
