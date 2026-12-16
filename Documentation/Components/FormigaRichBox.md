# FormigaRichBox

- **Finalidade**: Campo de texto prolongado multilinha com quebra automática de linha (word wrap), navegação por linhas, seleção via mouse/teclado e barra de rolagem vertical arrastável.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaRichBox.cs`
- **Herança / Interfaces**: `public sealed class FormigaRichBox : FormigaView` (herda `IDisposable`)

---

## Visão Geral

`FormigaRichBox` é o componente dedicado a entradas de texto longas e de múltiplas linhas (anotações, descrições, logs editáveis, mensagens, etc.).

Ele normaliza automaticamente quebras de linha (`\r\n` e `\r` para `\n`), aplica quebra visual de linhas por palavras/largura (`WrapLines`), permite mover o cursor horizontal e verticalmente (`MoveCaretUp`/`MoveCaretDown`, `MoveCaretHome`/`MoveCaretEnd` por linha), suporta seleção de trechos e gerencia rolagem vertical automática com barra arrastável quando o conteúdo excede a altura visível.

---

## Tipos Auxiliares / Opções / Enums

### RichBoxOptions

Classe de opções passada ao construtor de `FormigaRichBox` ou a `FormigaAPI.CreateRichBox(page, options, parentPanel)`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| :--- | :--- | :--- | :--- |
| `Text` | `string` | `string.Empty` | Conteúdo inicial (normalizado para `\n` e truncado em `MaxLength`). |
| `Placeholder` | `string` | `"Digite um texto prolongado..."` | Texto de dica exibido quando o campo está vazio. |
| `IsReadOnly` | `bool` | `false` | Quando `true`, bloqueia alterações por edição interativa ou métodos de edição. |
| `MaxLength` | `int` | `8192` | Quantidade máxima de caracteres permitida (mínimo efetivo `1`). |
| `X` | `float` | `0f` | Posição horizontal (`Layout.X`). |
| `Y` | `float` | `0f` | Posição vertical (`Layout.Y`). |
| `Width` | `float` | `340f` | Largura inicial (`Layout.Width`). |
| `Height` | `float` | `120f` | Altura inicial (`Layout.Height`). |
| `FontSize` | `float?` | `null` | Tamanho da fonte em pixels lógicos. |
| `CornerRadius` | `float?` | `null` | Raio de arredondamento dos cantos. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo da área de texto. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda. |
| `FontColor` | `FormigaColor?` | `null` | Cor da fonte. |
| `Opacity` | `float` | `1f` | Opacidade do componente (`0f` a `1f`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no contêiner. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no contêiner. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa do campo. |
| `OnTextChanged` | `Action<string>?` | `null` | Callback disparado sempre que o texto do campo muda. |

---

## Construtores

### FormigaRichBox(RichBoxOptions? options = null)

```csharp
public FormigaRichBox(RichBoxOptions? options = null)
```

- **Parâmetros**:
  - `options` (`RichBoxOptions?`, opcional): configuração inicial do campo. Quando `null`, cria um campo vazio com as configurações padrão.
- **Explicação**: Aplica limites (`MaxLength`), normaliza `\r\n` para `\n`, posiciona o cursor no final do texto inicial, configura cores/layout e registra `options.OnTextChanged`.
- **Como usar**:

```csharp
// Via FormigaAPI
var notas = api.CreateRichBox(page, new RichBoxOptions
{
    Placeholder = "Escreva suas observações...",
    X = 24,
    Y = 24,
    Width = 420,
    Height = 160,
    MaxLength = 4000,
    OnTextChanged = txt => Console.WriteLine($"Caracteres: {txt.Length}")
});

// Instanciação direta
var logBox = new FormigaRichBox(new RichBoxOptions
{
    Text = "Linha 1\nLinha 2",
    IsReadOnly = true,
    Width = 360,
    Height = 140
});
api.AddToPanel(panel, logBox);
```

---

## Propriedades e Eventos

### Propriedades

Além das propriedades herdadas de [`FormigaView`](./FormigaView.md):

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `LastTotalTextHeight` | `float` | `0f` (`internal get; internal set`) | Altura total estimada do texto quebrado em linhas no último quadro renderizado. |
| `LastContentHeight` | `float` | `0f` (`internal get; internal set`) | Altura útil visível para texto no último quadro renderizado. |
| `CanFocus` | `bool` | `true` (`override get`) | Permite receber foco de teclado e mouse. |
| `Text` | `string` | `string.Empty` (`get; set`) | Conteúdo textual atual (normaliza `\r\n` -> `\n` e trunca em `MaxLength`). Chama `Invalidate()` e dispara `OnTextChanged` ao mudar. |
| `Placeholder` | `string` | `"Digite um texto prolongado..."` (`get; set`) | Texto exibido quando `Text` está vazio. Chama `Invalidate()`. |
| `IsReadOnly` | `bool` | `false` (`get; set`) | Impede edição quando `true`. |
| `MaxLength` | `int` | `8192` (`get; set`) | Comprimento máximo do texto. |
| `CaretIndex` | `int` | `0` (`get; set`) | Índice atual do cursor (`0..Text.Length`). Redefine a âncora de seleção e chama `Invalidate()`. |
| `SelectionAnchor` | `int` | `0` (`get`) | Índice da âncora de início da seleção. |
| `SelectionStart` | `int` | `0` (`get`) | Menor índice entre `SelectionAnchor` e `CaretIndex`. |
| `SelectionEnd` | `int` | `0` (`get`) | Maior índice entre `SelectionAnchor` e `CaretIndex`. |
| `HasSelection` | `bool` | `false` (`get`) | Indica se há um trecho selecionado (`SelectionEnd > SelectionStart`). |
| `SelectedText` | `string` | `string.Empty` (`get`) | Trecho de texto atualmente selecionado. |
| `MaxScrollY` | `float` | `0f` (`get`) | Limite máximo de rolagem vertical (`Math.Max(0f, LastTotalTextHeight - Math.Max(1f, LastContentHeight))`). |
| `HasVerticalScrollbar` | `bool` | `false` (`get`) | Retorna `true` quando `MaxScrollY > 0.5f`. |
| `ScrollY` | `float` | `0f` (`get; set`) | Deslocamento vertical atual da rolagem. Chama `Invalidate()` ao mudar. |
| `FontSize` | `float?` | `null` (`get; set`) | Tamanho da fonte em pixels lógicos. Chama `Invalidate()`. |
| `CornerRadius` | `float?` | `null` (`get; set`) | Raio dos cantos arredondados. Chama `Invalidate()`. |
| `BackgroundColor` | `FormigaColor?` | `null` (`get; set`) | Cor de fundo. Chama `Invalidate()`. |
| `BorderColor` | `FormigaColor?` | `null` (`get; set`) | Cor da borda. Chama `Invalidate()`. |
| `FontColor` | `FormigaColor?` | `null` (`get; set`) | Cor do texto. Chama `Invalidate()`. |

### Eventos

| Evento | Tipo | Descrição |
| :--- | :--- | :--- |
| `OnTextChanged` | `event Action<string>?` | Disparado sempre que o conteúdo textual do `FormigaRichBox` é modificado. |

---

## Métodos

### SelectAll

```csharp
public void SelectAll()
```

- **Para que serve**: Seleciona todo o texto do campo (âncora em `0`, cursor em `Text.Length`) e invalida a renderização.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
richBox.SelectAll();
```

---

### ClearSelection

```csharp
public void ClearSelection()
```

- **Para que serve**: Remove a seleção ativa mantendo o cursor na posição atual.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
richBox.ClearSelection();
```

---

### SetCaretAndSelection

```csharp
public void SetCaretAndSelection(int index, bool extendSelection)
```

- **Para que serve**: Move o cursor para `index` (limitado a `0..Text.Length`) e opcionalmente estende a seleção a partir da âncora atual.
- **Parâmetros**:
  - `index` (`int`): novo índice do cursor.
  - `extendSelection` (`bool`): se `true`, preserva a âncora atual para formar/estender a seleção.
- **Retorno**: `void`.
- **Como usar**:

```csharp
richBox.SetCaretAndSelection(0, extendSelection: false);
richBox.SetCaretAndSelection(10, extendSelection: true);
```

---

### DeleteSelection

```csharp
public bool DeleteSelection()
```

- **Para que serve**: Apaga o trecho selecionado se `!IsReadOnly` e `HasSelection`, reposiciona o cursor em `SelectionStart`, invalida a renderização e dispara `OnTextChanged`.
- **Parâmetros**: Nenhum.
- **Retorno**: `bool` — `true` se o texto selecionado foi removido; caso contrário, `false`.
- **Como usar**:

```csharp
richBox.DeleteSelection();
```

---

### GetVerticalScrollbarTrackRect

```csharp
public RectF GetVerticalScrollbarTrackRect()
```

- **Para que serve**: Retorna o retângulo da trilha da barra de rolagem vertical à direita do campo (`10f` de largura). Retorna `RectF(0, 0, 0, 0)` se `HasVerticalScrollbar` for `false`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` da trilha vertical.
- **Como usar**:

```csharp
RectF trilha = richBox.GetVerticalScrollbarTrackRect();
```

---

### GetVerticalScrollbarThumbRect

```csharp
public RectF GetVerticalScrollbarThumbRect()
```

- **Para que serve**: Calcula o retângulo do marcador (thumb) arrastável da barra vertical proporcionalmente a `LastContentHeight / LastTotalTextHeight` (altura mínima `20f`) e à posição `ScrollY / MaxScrollY`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` do thumb vertical, ou `RectF(0, 0, 0, 0)` quando não há barra de rolagem.
- **Como usar**:

```csharp
RectF thumb = richBox.GetVerticalScrollbarThumbRect();
```

---

### GetCharIndexAtPoint

```csharp
public int GetCharIndexAtPoint(float localX, float localY, FormigaTheme theme)
```

- **Para que serve**: Converte uma coordenada 2D `(localX, localY)` (em espaço de conteúdo) no índice exato do caractere correspondente dentro de `Text`, levando em conta o `ScrollY`, métricas de fonte do SkiaSharp e a quebra de linhas calculada por `WrapLines`.
- **Parâmetros**:
  - `localX` (`float`): coordenada X do ponto.
  - `localY` (`float`): coordenada Y do ponto.
  - `theme` (`FormigaTheme`): tema ativo para resolver a família de fonte.
- **Retorno**: `int` com o índice do caractere sob o ponto.
- **Como usar**:

```csharp
int charIdx = richBox.GetCharIndexAtPoint(x, y, api.Application.ThemeManager.CurrentTheme);
richBox.SetCaretAndSelection(charIdx, extendSelection: false);
```

---

### WrapLines (`internal static`)

```csharp
internal static List<(string Line, int StartIdx, int EndIdx)> WrapLines(string text, SKFont font, float maxWidth)
```

- **Para que serve**: Utilitário interno compartilhado entre renderização e seleção que divide `text` em linhas visuais respeitando `\n` e quebrando preferencialmente em espaços quando a largura excede `maxWidth`, preservando os índices originais (`StartIdx`, `EndIdx`) de cada linha.
- **Parâmetros**:
  - `text` (`string`): texto completo.
  - `font` (`SKFont`): fonte SkiaSharp usada para medir largura.
  - `maxWidth` (`float`): largura máxima disponível por linha em pixels lógicos.
- **Retorno**: `List<(string Line, int StartIdx, int EndIdx)>`.
- **Como usar** *(interno ao assembly)*:

```csharp
var linhas = FormigaRichBox.WrapLines(richBox.Text, skFont, 300f);
```

---

### InsertText

```csharp
public void InsertText(string? text)
```

- **Para que serve**: Insere `text` na posição atual do cursor (substituindo qualquer seleção ativa), normalizando quebras de linha (`\r\n` e `\r` para `\n`) e respeitando `IsReadOnly` e `MaxLength`. Dispara `OnTextChanged`.
- **Parâmetros**:
  - `text` (`string?`): texto a inserir.
- **Retorno**: `void`.
- **Como usar**:

```csharp
richBox.InsertText("Novo parágrafo adicionado.");
```

---

### InsertNewLine

```csharp
public void InsertNewLine()
```

- **Para que serve**: Atalho para `InsertText("\n")`, inserindo uma quebra de linha na posição atual do cursor.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
richBox.InsertNewLine();
richBox.InsertText("Segunda linha");
```

---

### Backspace / Delete

```csharp
public void Backspace()
public void Delete()
```

- **Para que serve**: `Backspace()` remove a seleção ativa ou o caractere imediatamente anterior ao cursor; `Delete()` remove a seleção ativa ou o caractere imediatamente após o cursor. Ambos respeitam `IsReadOnly` e disparam `OnTextChanged`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
richBox.Backspace();
richBox.Delete();
```

---

### MoveCaretLeft / MoveCaretRight / MoveCaretHome / MoveCaretEnd / MoveCaretUp / MoveCaretDown

```csharp
public void MoveCaretLeft(bool extendSelection = false)
public void MoveCaretRight(bool extendSelection = false)
public void MoveCaretHome(bool extendSelection = false)
public void MoveCaretEnd(bool extendSelection = false)
public void MoveCaretUp(bool extendSelection = false)
public void MoveCaretDown(bool extendSelection = false)
```

- **Para que serve**: Movimenta o cursor caractere a caractere (`Left`/`Right`), para o início/fim do parágrafo atual (`Home`/`End`), ou para a linha lógica anterior/seguinte preservando a coluna atual (`Up`/`Down`).
- **Parâmetros**:
  - `extendSelection` (`bool`, padrão `false`): quando `true`, estende a seleção a partir da âncora.
- **Retorno**: `void`.
- **Como usar**:

```csharp
richBox.MoveCaretHome();
richBox.MoveCaretDown(extendSelection: true);
richBox.MoveCaretEnd(extendSelection: true);
```

---

### ScrollBy

```csharp
public void ScrollBy(float deltaY)
```

- **Para que serve**: Rola o conteúdo verticalmente somando `deltaY` a `ScrollY` (com clamping automático).
- **Parâmetros**:
  - `deltaY` (`float`): deslocamento vertical em pixels lógicos (positivo desce, negativo sobe).
- **Retorno**: `void`.
- **Como usar**:

```csharp
richBox.ScrollBy(48f);
```

---

### Dispose

```csharp
public override void Dispose()
```

- **Para que serve**: Remove todos os handlers de `OnTextChanged` e chama `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
richBox.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaRichBox", width: 640, height: 420);

    var contador = api.CreateText(page, "Caracteres: 0 | Linhas: 1", x: 24, y: 20, width: 420);

    var editor = api.CreateRichBox(page, new RichBoxOptions
    {
        Placeholder = "Digite suas anotações em múltiplas linhas...",
        X = 24,
        Y = 60,
        Width = 580,
        Height = 230,
        MaxLength = 4096,
        OnTextChanged = texto =>
        {
            int linhas = texto.Count(c => c == '\n') + 1;
            contador.Text = $"Caracteres: {texto.Length} | Linhas: {linhas}";
        }
    });

    api.CreateButton(page, "Adicionar Linha", x: 24, y: 310, width: 160, height: 38, onClick: () =>
    {
        editor.CaretIndex = editor.Text.Length;
        if (editor.Text.Length > 0)
            editor.InsertNewLine();
        editor.InsertText($"Registro às {DateTime.Now:HH:mm:ss}");
    });

    api.CreateButton(page, "Limpar", x: 196, y: 310, width: 110, height: 38, onClick: () =>
    {
        editor.Text = string.Empty;
    });
});
```
