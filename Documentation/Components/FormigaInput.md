# FormigaInput e FormigaTextBox

- **Finalidade**: Campo de entrada de linha única com suporte aos modos Texto, Numérico, Data (`DD/MM/AAAA`) e Senha, seleção por mouse/teclado e especialização direta `FormigaTextBox`.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaInput.cs`
- **Herança / Interfaces**:
  - `public class FormigaInput : FormigaView` (herda `IDisposable`)
  - `public sealed class FormigaTextBox : FormigaInput`

---

## Visão Geral

`FormigaInput` é o componente versátil de entrada de linha única do FormigaPresentationView. Dependendo de `InputType`, ele adapta automaticamente a filtragem de caracteres, o placeholder padrão e os botões auxiliares internos:
- **`InputType.Text`**: texto livre com placeholder padrão `"Digite aqui..."`.
- **`InputType.Numeric`**: aceita apenas dígitos, sinal negativo no início e opcionalmente separador decimal (`.` ou `,`), exibindo botões internos de incremento (`+`) e decremento (`−`) com suporte a `MinValue`, `MaxValue` e `Step`. Placeholder padrão `"0"`.
- **`InputType.Date`**: extrai até 8 dígitos e aplica máscara automática `DD/MM/AAAA`. Placeholder padrão `"DD/MM/AAAA"`.
- **`InputType.Password`**: mascara a exibição com `'•'` e oferece botão opcional de exibir/ocultar senha (`ShowPasswordToggle`). Placeholder padrão `"••••••••"`.

Também inclui suporte completo a navegação de cursor, seleção por mouse/teclado, área de transferência (`Ctrl+A/C/X/V`), e conversão tipada (`TryGetNumericValue`, `TryGetDateValue`).

`FormigaTextBox` é uma especialização selada (`sealed`) de `FormigaInput` que garante sempre `InputType = InputType.Text`, ideal para tornar o código mais explícito quando se deseja apenas uma caixa de texto simples.

---

## Tipos Auxiliares / Opções / Enums

### InputType

Enum que define o comportamento e a validação do `FormigaInput`.

| Valor | Descrição |
| :--- | :--- |
| `Text` | Texto livre de linha única. |
| `Numeric` | Entrada numérica com filtragem, validação de faixa (`MinValue`/`MaxValue`) e botões `+`/`−`. |
| `Date` | Entrada de data no formato `DD/MM/AAAA` com formatação automática. |
| `Password` | Entrada de senha mascarada com opção de alternar visibilidade dos caracteres. |

### InputOptions

Classe de opções utilizada em `FormigaInput`, `FormigaTextBox`, `FormigaAPI.CreateInput` e `FormigaAPI.CreateTextBox`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| :--- | :--- | :--- | :--- |
| `InputType` | `InputType` | `InputType.Text` | Modo de entrada do campo (em `FormigaTextBox` é sempre sobrescrito para `InputType.Text`). |
| `Value` | `string` | `string.Empty` | Valor inicial (sanitizado conforme `InputType` e `MaxLength`). |
| `Placeholder` | `string` | `string.Empty` | Texto de dica exibido quando vazio. Se vazio, aplica um placeholder padrão conforme `InputType`. |
| `MaxLength` | `int` | `256` | Quantidade máxima de caracteres (mínimo efetivo `1`). |
| `MinValue` | `double?` | `null` | Limite mínimo aplicado em `IncrementNumeric()` / `DecrementNumeric()`. |
| `MaxValue` | `double?` | `null` | Limite máximo aplicado em `IncrementNumeric()` / `DecrementNumeric()`. |
| `Step` | `double` | `1d` | Passo de incremento/decremento numérico (valores `<= 0` viram `1d`). |
| `AllowDecimals` | `bool` | `true` | Permite separadores decimais (`.` ou `,`) no modo `Numeric`. |
| `ShowPasswordToggle` | `bool` | `true` | Exibe o botão de revelar/ocultar senha no modo `Password`. |
| `IsReadOnly` | `bool` | `false` | Impede edição pelo usuário e pelos métodos de edição (`InsertText`, `Backspace`, `Delete`, etc.). |
| `X` | `float` | `0f` | Posição horizontal (`Layout.X`). |
| `Y` | `float` | `0f` | Posição vertical (`Layout.Y`). |
| `Width` | `float` | `220f` | Largura inicial (`Layout.Width`). |
| `Height` | `float` | `34f` | Altura inicial (`Layout.Height`). |
| `FontSize` | `float?` | `null` | Tamanho da fonte em pixels lógicos. |
| `CornerRadius` | `float?` | `null` | Raio de arredondamento dos cantos. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo do campo. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda do campo. |
| `FontColor` | `FormigaColor?` | `null` | Cor do texto digitado. |
| `Opacity` | `float` | `1f` | Opacidade do componente (`0f` a `1f`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no contêiner. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no contêiner. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa do campo. |
| `OnValueChanged` | `Action<string>?` | `null` | Callback disparado quando o valor do campo é alterado. |

---

## Construtores

### FormigaInput(InputOptions? options = null)

```csharp
public FormigaInput(InputOptions? options = null)
```

- **Parâmetros**:
  - `options` (`InputOptions?`, opcional): configurações iniciais do campo. Quando `null`, cria um campo de texto vazio padrão.
- **Explicação**: Inicializa tipo, limites, sanitiza `options.Value`, posiciona o cursor no final do valor inicial, define placeholder padrão caso não informado, aplica layout e inscreve `options.OnValueChanged`.

### FormigaTextBox(InputOptions? options = null)

```csharp
public FormigaTextBox(InputOptions? options = null)
```

- **Parâmetros**:
  - `options` (`InputOptions?`, opcional): configurações iniciais da caixa de texto.
- **Explicação**: Invoca `PrepareOptions(options)` (que força `InputType = InputType.Text`, criando um `new InputOptions()` se `options` for `null`) e repassa ao construtor base `FormigaInput`.
- **Como usar**:

```csharp
// Via FormigaAPI: campo de senha
var senha = api.CreateInput(page, new InputOptions
{
    InputType = InputType.Password,
    Placeholder = "Digite sua senha",
    X = 24,
    Y = 24,
    Width = 260
});

// Via FormigaAPI: caixa de texto dedicada (FormigaTextBox)
var nome = api.CreateTextBox(page, new InputOptions
{
    Placeholder = "Nome completo",
    X = 24,
    Y = 72,
    Width = 260
});

// Instanciação direta
var idade = new FormigaInput(new InputOptions
{
    InputType = InputType.Numeric,
    Value = "18",
    MinValue = 0,
    MaxValue = 120,
    AllowDecimals = false
});
```

---

## Propriedades e Eventos

### Propriedades (`FormigaInput` e `FormigaTextBox`)

Além das propriedades herdadas de [`FormigaView`](./FormigaView.md):

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `LastRenderScrollX` | `float` | `0f` (`internal get; internal set`) | Último deslocamento horizontal de rolagem interna usado na renderização do texto (usado em `GetCharIndexAtX`). |
| `CanFocus` | `bool` | `true` (`override get`) | Permite receber foco de teclado e mouse. |
| `InputType` | `InputType` | `InputType.Text` (`get; set`) | Modo de entrada atual. Chama `Invalidate()`. |
| `Value` | `string` | `string.Empty` (`get; set`) | Valor textual atual (sanitizado automaticamente). Atualiza cursor, invalida e dispara `OnValueChanged` se mudar. |
| `Text` | `string` | `string.Empty` (`get; set`) | Alias direto para `Value`. |
| `Placeholder` | `string` | `string.Empty` (`get; set`) | Texto exibido quando `Value` está vazio. Chama `Invalidate()`. |
| `MaxLength` | `int` | `256` (`get; set`) | Comprimento máximo permitido para o valor. |
| `MinValue` | `double?` | `null` (`get; set`) | Valor mínimo para controles numéricos. |
| `MaxValue` | `double?` | `null` (`get; set`) | Valor máximo para controles numéricos. |
| `Step` | `double` | `1d` (`get; set`) | Passo de incremento/decremento no modo `Numeric`. |
| `AllowDecimals` | `bool` | `true` (`get; set`) | Permite ou bloqueia dígitos decimais no modo `Numeric`. |
| `ShowPasswordToggle` | `bool` | `true` (`get; set`) | Controla se o botão de exibir/ocultar senha é exibido no modo `Password`. |
| `IsReadOnly` | `bool` | `false` (`get; set`) | Quando `true`, bloqueia modificações via edição interativa e métodos de edição. |
| `CaretIndex` | `int` | `0` (`get; set`) | Posição atual do cursor (`0..Value.Length`). Ao definir, limpa a seleção e chama `Invalidate()`. |
| `SelectionAnchor` | `int` | `0` (`get`) | Índice da âncora de início da seleção (limitado a `0..Value.Length`). |
| `SelectionStart` | `int` | `0` (`get`) | Menor índice entre `SelectionAnchor` e `CaretIndex`. |
| `SelectionEnd` | `int` | `0` (`get`) | Maior índice entre `SelectionAnchor` e `CaretIndex`. |
| `HasSelection` | `bool` | `false` (`get`) | Retorna `true` se `SelectionEnd > SelectionStart`. |
| `SelectedText` | `string` | `string.Empty` (`get`) | Substring atualmente selecionada, ou `string.Empty` se não houver seleção. |
| `IsPasswordVisible` | `bool` | `false` (`get; set`) | Quando `true` no modo `Password`, exibe o texto real em vez de `'•'`. |
| `FontSize` | `float?` | `null` (`get; set`) | Tamanho da fonte em pixels lógicos. Chama `Invalidate()`. |
| `CornerRadius` | `float?` | `null` (`get; set`) | Raio de arredondamento dos cantos. Chama `Invalidate()`. |
| `BackgroundColor` | `FormigaColor?` | `null` (`get; set`) | Cor de fundo. Chama `Invalidate()`. |
| `BorderColor` | `FormigaColor?` | `null` (`get; set`) | Cor da borda. Chama `Invalidate()`. |
| `FontColor` | `FormigaColor?` | `null` (`get; set`) | Cor do texto. Chama `Invalidate()`. |

### Eventos

| Evento | Tipo | Descrição |
| :--- | :--- | :--- |
| `OnValueChanged` *(oculta `FormigaView.OnValueChanged` via `new`)* | `new event Action<string>?` | Disparado sempre que o valor textual do campo é alterado, recebendo o novo valor `string`. |

---

## Métodos

### GetDisplayText

```csharp
public string GetDisplayText()
```

- **Para que serve**: Retorna o texto efetivamente renderizado na tela. No modo `InputType.Password` com `IsPasswordVisible == false`, retorna uma sequência de `'•'` com o mesmo tamanho de `Value`; nos demais casos retorna `Value`.
- **Parâmetros**: Nenhum.
- **Retorno**: `string` pronta para exibição.
- **Como usar**:

```csharp
string mascarado = inputSenha.GetDisplayText(); // Ex.: "••••••••"
```

---

### SelectAll

```csharp
public void SelectAll()
```

- **Para que serve**: Seleciona todo o conteúdo atual do campo (âncora em `0`, cursor em `Value.Length`) e solicita redesenho.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
input.SelectAll();
Console.WriteLine(input.SelectedText);
```

---

### ClearSelection

```csharp
public void ClearSelection()
```

- **Para que serve**: Remove a seleção ativa alinhando a âncora à posição atual do cursor e invalida a renderização se havia seleção.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
input.ClearSelection();
```

---

### SetCaretAndSelection

```csharp
public void SetCaretAndSelection(int index, bool extendSelection)
```

- **Para que serve**: Move o cursor para `index` (limitado entre `0` e `Value.Length`). Se `extendSelection` for `false`, reposiciona também a âncora de seleção; se `true`, mantém a âncora anterior para estender a seleção.
- **Parâmetros**:
  - `index` (`int`): novo índice do cursor.
  - `extendSelection` (`bool`): indica se a seleção atual deve ser estendida até `index`.
- **Retorno**: `void`.
- **Como usar**:

```csharp
input.SetCaretAndSelection(0, extendSelection: false);
input.SetCaretAndSelection(5, extendSelection: true); // Seleciona os 5 primeiros caracteres
```

---

### DeleteSelection

```csharp
public bool DeleteSelection()
```

- **Para que serve**: Remove o trecho selecionado caso `!IsReadOnly` e `HasSelection`. No modo `InputType.Date`, reextrai os dígitos restantes e reaplica a máscara `DD/MM/AAAA`. Dispara `OnValueChanged`.
- **Parâmetros**: Nenhum.
- **Retorno**: `bool` — `true` se uma seleção foi apagada; `false` se somente leitura ou sem seleção.
- **Como usar**:

```csharp
if (input.HasSelection)
    input.DeleteSelection();
```

---

### GetCharIndexAtX

```csharp
public int GetCharIndexAtX(float localX, FormigaTheme theme)
```

- **Para que serve**: Calcula o índice de caractere mais próximo da coordenada horizontal `localX` (em espaço de conteúdo), medindo o texto visível com `SKFont` e considerando `LastRenderScrollX`. Usado para posicionar o cursor e selecionar texto via mouse.
- **Parâmetros**:
  - `localX` (`float`): coordenada X do ponteiro em coordenadas de conteúdo.
  - `theme` (`FormigaTheme`): tema ativo para resolver a família de fonte padrão.
- **Retorno**: `int` entre `0` e `GetDisplayText().Length`.
- **Como usar**:

```csharp
int idx = input.GetCharIndexAtX(pointerX, api.Application.ThemeManager.CurrentTheme);
input.SetCaretAndSelection(idx, extendSelection: false);
```

---

### TryGetNumericValue

```csharp
public bool TryGetNumericValue(out double numericValue)
```

- **Para que serve**: Tenta converter `Value` para `double` (normalizando vírgula `','` para ponto `'.'` com `CultureInfo.InvariantCulture`). Ideal para `InputType.Numeric`.
- **Parâmetros**:
  - `numericValue` (`out double`): valor numérico convertido quando o retorno é `true`.
- **Retorno**: `bool` indicando sucesso da conversão.
- **Como usar**:

```csharp
if (inputPreco.TryGetNumericValue(out double preco))
    Console.WriteLine($"Preço informado: R$ {preco:F2}");
```

---

### TryGetDateValue

```csharp
public bool TryGetDateValue(out DateTime date)
```

- **Para que serve**: Tenta converter `Value` para `DateTime` usando o formato exato `"dd/MM/yyyy"` com `CultureInfo.InvariantCulture`. Ideal para `InputType.Date`.
- **Parâmetros**:
  - `date` (`out DateTime`): data convertida quando o retorno é `true`.
- **Retorno**: `bool` indicando se a data é válida e completa.
- **Como usar**:

```csharp
if (inputNascimento.TryGetDateValue(out DateTime data))
    Console.WriteLine($"Ano de nascimento: {data.Year}");
```

---

### InsertText

```csharp
public void InsertText(string? text)
```

- **Para que serve**: Insere `text` na posição atual do cursor, substituindo a seleção ativa se houver. Ignora caracteres de controle, respeita `IsReadOnly` e `MaxLength`, filtra caracteres inválidos em `InputType.Numeric` e reformata dígitos em `InputType.Date`. Dispara `OnValueChanged` se o valor mudar.
- **Parâmetros**:
  - `text` (`string?`): texto a inserir.
- **Retorno**: `void`.
- **Como usar**:

```csharp
input.InsertText("Formiga");
```

---

### Backspace

```csharp
public void Backspace()
```

- **Para que serve**: Se houver seleção, apaga a seleção; caso contrário, remove o caractere imediatamente anterior ao cursor (no modo `Date`, remove o último dígito e reformata a data). Respeita `IsReadOnly` e dispara `OnValueChanged`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
input.Backspace();
```

---

### Delete

```csharp
public void Delete()
```

- **Para que serve**: Se houver seleção, apaga a seleção; caso contrário, remove o caractere imediatamente após o cursor. Respeita `IsReadOnly` e dispara `OnValueChanged`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
input.Delete();
```

---

### MoveCaretLeft / MoveCaretRight / MoveCaretHome / MoveCaretEnd

```csharp
public void MoveCaretLeft(bool extendSelection = false)
public void MoveCaretRight(bool extendSelection = false)
public void MoveCaretHome(bool extendSelection = false)
public void MoveCaretEnd(bool extendSelection = false)
```

- **Para que serve**: Movimenta o cursor para a esquerda, direita, início (`0`) ou fim (`Value.Length`) do texto. Quando `extendSelection == false` e existe seleção ativa, `MoveCaretLeft` colapsa para `SelectionStart` e `MoveCaretRight` colapsa para `SelectionEnd`.
- **Parâmetros**:
  - `extendSelection` (`bool`, padrão `false`): se `true`, estende a seleção a partir da âncora atual (equivalente a `Shift + Seta/Home/End`).
- **Retorno**: `void`.
- **Como usar**:

```csharp
input.MoveCaretHome();
input.MoveCaretRight(extendSelection: true);
input.MoveCaretEnd(extendSelection: false);
```

---

### IncrementNumeric

```csharp
public void IncrementNumeric()
```

- **Para que serve**: Soma `Step` ao valor numérico atual quando `InputType == InputType.Numeric` e `!IsReadOnly`, respeitando `MinValue`, `MaxValue` e `AllowDecimals`. Atualiza o texto formatado e dispara `OnValueChanged`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
inputQuantidade.IncrementNumeric();
```

---

### DecrementNumeric

```csharp
public void DecrementNumeric()
```

- **Para que serve**: Subtrai `Step` do valor numérico atual quando `InputType == InputType.Numeric` e `!IsReadOnly`, respeitando `MinValue`, `MaxValue` e `AllowDecimals`. Atualiza o texto formatado e dispara `OnValueChanged`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
inputQuantidade.DecrementNumeric();
```

---

### TogglePasswordVisibility

```csharp
public void TogglePasswordVisibility()
```

- **Para que serve**: Alterna `IsPasswordVisible` entre `true` e `false` quando `InputType == InputType.Password`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
inputSenha.TogglePasswordVisibility();
```

---

### GetPasswordToggleRect

```csharp
public RectF GetPasswordToggleRect()
```

- **Para que serve**: Retorna o retângulo do botão interno de exibir/ocultar senha no canto direito do campo. Retorna `RectF(0, 0, 0, 0)` se não estiver em `InputType.Password` ou se `ShowPasswordToggle` for `false`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` com a área clicável do botão de visibilidade.
- **Como usar**:

```csharp
RectF botaoOlho = inputSenha.GetPasswordToggleRect();
```

---

### GetNumericUpRect / GetNumericDownRect

```csharp
public RectF GetNumericUpRect()
public RectF GetNumericDownRect()
```

- **Para que serve**: Retornam, respectivamente, os retângulos dos botões superior (`+`, incremento) e inferior (`−`, decremento) no canto direito do campo no modo `InputType.Numeric`. Retornam `RectF(0, 0, 0, 0)` nos demais modos.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` com a área de cada botão stepper.
- **Como usar**:

```csharp
RectF btnMais = inputQuantidade.GetNumericUpRect();
RectF btnMenos = inputQuantidade.GetNumericDownRect();
```

---

### Dispose

```csharp
public override void Dispose()
```

- **Para que serve**: Limpa as inscrições do evento `OnValueChanged` específico de `FormigaInput` e invoca `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
input.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaInput & FormigaTextBox", width: 620, height: 420);

    var txtNome = api.CreateTextBox(page, new InputOptions
    {
        Placeholder = "Nome do usuário",
        X = 30,
        Y = 30,
        Width = 280
    });

    var inpIdade = api.CreateInput(page, new InputOptions
    {
        InputType = InputType.Numeric,
        Value = "25",
        MinValue = 0,
        MaxValue = 130,
        Step = 1,
        AllowDecimals = false,
        X = 30,
        Y = 80,
        Width = 140
    });

    var inpData = api.CreateInput(page, new InputOptions
    {
        InputType = InputType.Date,
        X = 185,
        Y = 80,
        Width = 125
    });

    var inpSenha = api.CreateInput(page, new InputOptions
    {
        InputType = InputType.Password,
        Placeholder = "Senha de acesso",
        ShowPasswordToggle = true,
        X = 30,
        Y = 130,
        Width = 280
    });

    var resumo = api.CreateText(page, "Preencha os campos e clique em Validar.", x: 30, y: 240, width: 540);

    api.CreateButton(page, "Validar Dados", x: 30, y: 185, width: 150, height: 38, onClick: () =>
    {
        bool okIdade = inpIdade.TryGetNumericValue(out double idade);
        bool okData = inpData.TryGetDateValue(out DateTime data);
        resumo.Text = $"Nome: {txtNome.Text} | Idade: {(okIdade ? idade : -1)} | Data válida: {okData} | Senha: {inpSenha.GetDisplayText()}";
    });
});
```
