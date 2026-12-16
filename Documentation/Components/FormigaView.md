# FormigaView

- **Finalidade**: Classe base abstrata de todos os componentes visuais do framework FormigaPresentationView (gerenciamento de identidade, layout cartesiano, estilo, transformações visuais, drag and drop, eventos e ciclo de vida).
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaView.cs`
- **Herança / Interfaces**: `public abstract class FormigaView : IDisposable`

---

## Visão Geral

`FormigaView` é a superclasse de todos os elementos renderizáveis da interface gráfica no FormigaPresentationView (como `FormigaButton`, `FormigaText`, `FormigaPanel`, `FormigaInput`, entre outros).

Ela centraliza recursos comuns a qualquer componente visual:
- **Identidade e hierarquia**: `Id`, `Name`, vínculo com a página (`OwnerPage`) e com o painel pai (`ParentPanel`).
- **Layout e geometria**: configuração de posicionamento e responsividade via `Layout` (`LayoutConfig`) e retângulo calculado em `Bounds` (`RectF`).
- **Estilo e transformações**: sobrescrita opcional de estilo (`Style`), visibilidade, habilitação, opacidade, escala, rotação e deslocamento visual para animações (`RenderOffsetX`/`RenderOffsetY`).
- **Interação e estados**: foco (`CanFocus`, `IsFocused`), hover (`IsHovered`, `HoverProgress`), pressão (`IsPressed`, `PressProgress`) e menu de contexto (`ContextMenu`).
- **Drag and Drop**: suporte tanto a arrastar/soltar componentes internos (`IsDraggable`, `DragData`, `AllowDrop`) quanto arquivos do sistema operacional (`AcceptFileDrop`, `AcceptedFileExtensions`).
- **Eventos diretos e ciclo de vida**: eventos de conveniência (`OnClick`, `OnHover`, `OnFileDrop`, etc.), invalidação de renderização (`Invalidate`) e descarte seguro (`Dispose`).

Utilize `FormigaView` como tipo polimórfico ao manipular coleções heterogêneas de componentes ou ao criar novos componentes customizados no framework.

---

## Construtores

`FormigaView` é uma classe `abstract` e possui apenas o construtor padrão implícito (`protected FormigaView()`), invocado automaticamente pelas classes derivadas. Não pode ser instanciada diretamente com `new FormigaView()`.

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `Id` | `Guid` | `Guid.NewGuid()` (`get`) | Identificador único gerado automaticamente para o componente. |
| `Name` | `string` | `string.Empty` (`get; set`) | Nome opcional do componente para depuração, inspeção ou busca na árvore visual. |
| `OwnerPage` | `FormigaPage?` | `null` (`get; internal set`) | Página (janela) proprietária à qual este componente pertence. |
| `ParentPanel` | `FormigaPanel?` | `null` (`get; internal set`) | Painel pai quando o componente está hospedado dentro de um `FormigaPanel`. |
| `ContextMenu` | `FormigaContextMenu?` | `null` (`get; set`) | Menu de contexto opcional exibido ao clicar com o botão direito sobre o componente. |
| `Layout` | `LayoutConfig` | `new()` (`get`) | Configuração de coordenadas cartesianas (`X`, `Y`, `Width`, `Height`), alinhamentos, margens, padding e responsividade. |
| `Bounds` | `RectF` | `default` (`get; internal set`) | Retângulo final calculado pelo motor de layout em coordenadas relativas à área útil da página. |
| `Style` | `ViewStyle?` | `null` (`get; set`) | Sobrescrita de estilo visual aplicada via `ThemeView`. Ao alterar, chama `Invalidate()`. |
| `IsVisible` | `bool` | `true` (`get; set`) | Controla se o componente é renderizado e responde a hit-testing em tempo de execução. Chama `Invalidate()` ao mudar. |
| `IsEnabled` | `bool` | `true` (`get; set`) | Controla se o componente aceita interações do usuário e dispara eventos diretos. Chama `Invalidate()` ao mudar. |
| `CanFocus` | `bool` | `false` (`virtual get`) | Indica se o componente pode receber foco de teclado/mouse. Sobrescrita como `true` por controles interativos. |
| `IsHovered` | `bool` | `false` (`get; internal set`) | Indica se o ponteiro do mouse está atualmente sobre o componente. Chama `Invalidate()` ao mudar. |
| `IsFocused` | `bool` | `false` (`get; internal set`) | Indica se o componente possui foco de entrada no momento. Chama `Invalidate()` ao mudar. |
| `IsPressed` | `bool` | `false` (`get; internal set`) | Indica se o componente está sendo pressionado pelo ponteiro ou teclado. Chama `Invalidate()` ao mudar. |
| `HoverProgress` | `float` | `0f` (`get; internal set`) | Progresso interpolado da animação de hover no intervalo `0..1`. |
| `PressProgress` | `float` | `0f` (`get; internal set`) | Progresso interpolado da animação de clique/pressão no intervalo `0..1`. |
| `Opacity` | `float` | `1f` (`get; set`) | Opacidade do componente limitada entre `0.0` (transparente) e `1.0` (opaco). Chama `Invalidate()` ao mudar. |
| `Scale` | `float` | `1f` (`get; set`) | Fator de escala visual em torno do centro do componente, limitado entre `0.05` e `10.0`. Ideal para animações. |
| `RotationDegrees` | `float` | `0f` (`get; set`) | Ângulo de rotação visual em graus em torno do centro do componente. Chama `Invalidate()` ao mudar. |
| `RenderOffsetX` | `float` | `0f` (`get; set`) | Deslocamento visual horizontal em pixels lógicos para animações (não modifica `Layout.X`). |
| `RenderOffsetY` | `float` | `0f` (`get; set`) | Deslocamento visual vertical em pixels lógicos para animações (não modifica `Layout.Y`). |
| `IsDraggable` | `bool` | `false` (`get; set`) | Permite que este componente seja arrastado em interações internas de Drag and Drop. |
| `DragData` | `object?` | `null` (`get; set`) | Carga de dados arbitrária transportada durante o arraste deste componente. |
| `AllowDrop` | `bool` | `false` (`get; set`) | Indica se este componente aceita soltar (`Drop`) outros componentes ou cards arrastados. |
| `IsDragOver` | `bool` | `false` (`get; internal set`) | Indica se um componente arrastado está sobre os limites deste componente. Chama `Invalidate()` ao mudar. |
| `AcceptFileDrop` | `bool` | `false` (`get; set`) | Indica se este componente aceita arquivos arrastados diretamente do sistema operacional. |
| `AcceptedFileExtensions` | `IReadOnlyList<string>?` | `null` (`get; set`) | Lista de extensões aceitas no arraste de arquivos (ex.: `[".txt", ".md"]`). `null` ou vazia aceita qualquer arquivo. |
| `IsFileDragOver` | `bool` | `false` (`get; internal set`) | Indica se arquivos do sistema operacional estão sendo arrastados sobre este componente. Chama `Invalidate()` ao mudar. |
| `IsDisposed` | `bool` | `false` (`get; private set`) | Indica se `Dispose()` já foi executado para este componente. |

### Eventos

Todos os eventos diretos abaixo são disparados além do `EventManager` global quando o componente não está descartado, está visível e habilitado:

| Evento | Tipo | Descrição |
| :--- | :--- | :--- |
| `OnClick` | `event Action<ViewEventArgs>?` | Disparado ao clicar com o botão principal sobre o componente. |
| `OnRightClick` | `event Action<ViewEventArgs>?` | Disparado ao clicar com o botão direito sobre o componente. |
| `OnHover` | `event Action<ViewEventArgs>?` | Disparado quando o ponteiro entra na área do componente. |
| `OnHoverExit` | `event Action<ViewEventArgs>?` | Disparado quando o ponteiro sai da área do componente. |
| `OnFocus` | `event Action<ViewEventArgs>?` | Disparado quando o componente recebe foco. |
| `OnBlur` | `event Action<ViewEventArgs>?` | Disparado quando o componente perde foco. |
| `OnValueChanged` | `event Action<ViewEventArgs>?` | Disparado quando um valor genérico do componente é alterado via `EventManager`. |
| `OnDragStart` | `event Action<ViewEventArgs>?` | Disparado ao iniciar o arraste do componente (`IsDraggable = true`). |
| `OnDragOver` | `event Action<ViewEventArgs>?` | Disparado enquanto um item arrastado passa sobre o componente (`AllowDrop = true`). |
| `OnDrop` | `event Action<ViewEventArgs>?` | Disparado quando um item arrastado é solto sobre o componente (`AllowDrop = true`). |
| `OnDragEnd` | `event Action<ViewEventArgs>?` | Disparado ao finalizar uma operação de arraste iniciada neste componente. |
| `OnFileDrop` | `event Action<ViewEventArgs>?` | Disparado quando arquivos do sistema operacional são soltos sobre o componente (`AcceptFileDrop = true`). |
| `OnFileDragOver` | `event Action<ViewEventArgs>?` | Disparado enquanto arquivos do sistema operacional são arrastados sobre o componente. |

---

## Métodos

### GetEffectiveOpacity

```csharp
public float GetEffectiveOpacity(ViewStyle? resolvedStyle = null)
```

- **Para que serve**: Calcula a opacidade final aplicada na renderização multiplicando `Opacity` pela opacidade definida no estilo (`resolvedStyle?.Opacity`, ou `Style?.Opacity` como fallback, assumindo `1f` quando ambos são nulos) e limitando o resultado entre `0f` e `1f`.
- **Parâmetros**:
  - `resolvedStyle` (`ViewStyle?`, opcional): estilo já resolvido pelo motor de temas. Quando omitido ou nulo, usa `this.Style`.
- **Retorno**: `float` entre `0f` e `1f` representando a opacidade efetiva.
- **Como usar**:

```csharp
FormigaButton btn = api.CreateButton(page, "Enviar", x: 20, y: 20);
btn.Opacity = 0.8f;

float effective = btn.GetEffectiveOpacity(); // 0.8f (ou multiplicado por Style.Opacity)
```

---

### MeasureContent

```csharp
public virtual SizeF? MeasureContent(FormigaTheme theme)
```

- **Para que serve**: Permite que o componente informe seu tamanho natural de conteúdo ao motor de layout quando `Layout.AutoSize` está habilitado. Na implementação base de `FormigaView`, retorna `null` (indicando que não há medição automática padrão). Subclasses como `FormigaButton` e `FormigaText` sobrescrevem este método.
- **Parâmetros**:
  - `theme` (`FormigaTheme`): tema ativo usado para consultar métricas de tipografia e espaçamento.
- **Retorno**: `SizeF?` com as dimensões naturais sugeridas, ou `null` se o componente não calcula tamanho automático.
- **Como usar**:

```csharp
public sealed class BadgeView : FormigaView
{
    public string Label { get; set; } = "NOVO";

    public override SizeF? MeasureContent(FormigaTheme theme)
    {
        float fontSize = theme.Typography.BodyFontSize;
        return new SizeF(Label.Length * fontSize * 0.65f + 16f, fontSize * 1.5f);
    }
}
```

---

### HitTest

```csharp
public virtual bool HitTest(float x, float y)
```

- **Para que serve**: Testa se um ponto `(x, y)`, em coordenadas da área útil da página, atinge este componente. Retorna `true` somente quando o componente não foi descartado (`!IsDisposed`), está visível (`IsVisible`) e `Bounds.Contains(x, y)` é verdadeiro.
- **Parâmetros**:
  - `x` (`float`): coordenada horizontal do ponto na área útil da página.
  - `y` (`float`): coordenada vertical do ponto na área útil da página.
- **Retorno**: `bool` indicando se o ponto está contido no componente.
- **Como usar**:

```csharp
FormigaView view = api.CreateButton(page, "Testar", x: 40, y: 40, width: 140, height: 40);
if (view.HitTest(100f, 60f))
{
    Console.WriteLine($"O ponto atingiu o componente {view.Name}");
}
```

---

### Invalidate

```csharp
public void Invalidate()
```

- **Para que serve**: Notifica a página proprietária (`OwnerPage?.MarkDirty()`) de que o estado visual ou de layout do componente mudou e precisa ser redesenhado no próximo quadro. Não faz nada caso o componente já esteja descartado (`IsDisposed`).
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
FormigaView card = api.CreatePanel(page, x: 20, y: 20, width: 220, height: 120);
card.Layout.X = 80f;
card.Invalidate(); // Garante solicitação de redesenho na página proprietária
```

---

### RaiseDirectEvent (`internal`)

```csharp
internal void RaiseDirectEvent(ViewEventArgs args)
```

- **Para que serve**: Método interno utilizado pelo motor de eventos do framework (`EventManager` / `FormigaApplication`) para despachar um `ViewEventArgs` ao evento direto correspondente (`OnClick`, `OnRightClick`, `OnHover`, `OnHoverExit`, `OnFocus`, `OnBlur`, `OnValueChanged`, `OnDragStart`, `OnDragOver`, `OnDrop`, `OnDragEnd`, `OnFileDrop`, `OnFileDragOver`). Ignora o disparo caso `IsDisposed`, `!IsEnabled` ou `!IsVisible`.
- **Parâmetros**:
  - `args` (`ViewEventArgs`): dados do evento disparado, incluindo `EventType`.
- **Retorno**: `void`.
- **Como usar** *(interno ao assembly)*:

```csharp
// Chamado internamente pelo sistema de entrada/eventos do FormigaPresentationView:
view.RaiseDirectEvent(new ViewEventArgs(view, ViewEventType.OnClick));
```

---

### Dispose

```csharp
public virtual void Dispose()
```

- **Para que serve**: Libera todas as inscrições dos eventos diretos, limpa referências (`ContextMenu`, `ParentPanel`, `OwnerPage`), marca `IsDisposed = true` e chama `GC.SuppressFinalize(this)`. É idempotente (chamadas subsequentes são ignoradas). Subclasses sobrescrevem este método para limpar seus próprios eventos e filhos antes de chamar `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
FormigaView aviso = api.CreateText(page, "Mensagem temporária", x: 20, y: 20);
page.RemoveView(aviso);
aviso.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaView", width: 700, height: 420);

    // Qualquer componente herda de FormigaView e expõe suas propriedades e eventos comuns
    FormigaView painelDrop = api.CreatePanel(
        page,
        x: 30,
        y: 30,
        width: 300,
        height: 160,
        backgroundColor: FormigaColor.FromHex("#1E293B"),
        borderColor: FormigaColor.FromHex("#38BDF8"),
        cornerRadius: 10f);

    painelDrop.Name = "AreaDropArquivos";
    painelDrop.AcceptFileDrop = true;
    painelDrop.AcceptedFileExtensions = new[] { ".txt", ".md" };
    painelDrop.Opacity = 0.95f;

    var status = api.CreateText(page, "Arraste um .txt/.md sobre o painel", x: 30, y: 210, width: 420);

    painelDrop.OnHover += _ =>
    {
        painelDrop.Scale = 1.02f;
        status.Text = $"Mouse sobre: {painelDrop.Name} (Opacidade efetiva: {painelDrop.GetEffectiveOpacity():0.00})";
    };

    painelDrop.OnHoverExit += _ =>
    {
        painelDrop.Scale = 1.0f;
    };

    painelDrop.OnFileDrop += args =>
    {
        status.Text = "Arquivo solto no painel!";
    };
});
```
