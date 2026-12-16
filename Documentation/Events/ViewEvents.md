# ViewEvents

- **Finalidade:** Sistema de Eventos de Interface e Drag-and-Drop — define os tipos de eventos suportados pelos componentes (`ViewEventType`), o objeto de contexto de eventos de componentes (`ViewEventArgs`) e os argumentos de soltura de arquivos externos sobre páginas/componentes (`FileDropEventArgs`).
- **Namespace:** `FormigaPresentationView.APIFormiga.Events`
- **Arquivo fonte:** `APIFormiga\Events\ViewEvents.cs`
- **Herança / Interfaces:** `public enum ViewEventType`, `public sealed class ViewEventArgs`, `public sealed class FileDropEventArgs`.

---

## Visão Geral

`ViewEvents.cs` concentra o contrato de dados do sistema de eventos do **FormigaPresentationView**. Ele cobre três categorias de interação:

1. **Interações padrão de UI:** clique (`OnClick`), clique direito com suporte a menu de contexto dinâmico (`OnRightClick`), entrada/saída de ponteiro (`OnHover`, `OnHoverExit`), foco (`OnFocus`, `OnBlur`), teclado (`OnKeyDown`), alteração de valor (`OnValueChanged`), redimensionamento (`OnResize`) e fechamento (`OnClose`).
2. **Drag and Drop interno de cards e componentes:** `OnDragStart`, `OnDragOver`, `OnDrop` e `OnDragEnd`, carregando `DragSourceView` e `DragData`.
3. **Drag and Drop de arquivos vindos do sistema operacional (PC):** `OnFileDragOver`, `OnFileDrop` e o modelo de página `FileDropEventArgs` com arquivos aceitos e rejeitados por extensão.

---

## Tipos Auxiliares / Enums

### `ViewEventType`

Enumeração dos eventos suportados nos componentes e janelas do Formiga.

| Valor | Descrição |
| :--- | :--- |
| `OnClick` | Disparado ao clicar (ou acionar com `Enter`/`Space` quando focado) em um componente. |
| `OnRightClick` | Disparado ao clicar com o botão direito do mouse sobre um componente ou painel ancestral. Permite exibir um menu de contexto exclusivo via `args.ShowContextMenu(...)`. |
| `OnHover` | Disparado quando o ponteiro entra na área de um componente. |
| `OnHoverExit` | Disparado quando o ponteiro sai da área de um componente ou deixa a janela nativa. |
| `OnFocus` | Disparado quando um componente focável (`CanFocus = true`) recebe foco. |
| `OnBlur` | Disparado quando o componente atualmente focado perde o foco. |
| `OnKeyDown` | Disparado ao pressionar uma tecla enquanto o componente está focado (quando não consumida internamente pelo controle). |
| `OnValueChanged` | Disparado quando o valor interno de um componente interativo é alterado. |
| `OnResize` | Evento relacionado a redimensionamento de componente ou janela. |
| `OnClose` | Evento relacionado ao fechamento de janela ou componente. |
| `OnDragStart` | Disparado no componente de origem quando um arraste interno (card ou view arrastável) ultrapassa o limiar de movimento (`5px`). |
| `OnDragOver` | Disparado continuamente no alvo de soltura (`AllowDrop` ou `FormigaCardList`) enquanto um item é arrastado sobre ele. |
| `OnDrop` | Disparado no alvo de soltura quando o usuário solta o botão principal do mouse sobre ele. |
| `OnDragEnd` | Disparado no componente de origem ao encerrar uma operação de arraste interno (independentemente de ter havido soltura em um alvo válido). |
| `OnFileDrop` | Disparado no componente alvo (`AcceptFileDrop = true` ou `FormigaFilePicker`) quando arquivos do computador são soltos sobre ele. |
| `OnFileDragOver` | Disparado no componente alvo enquanto arquivos do computador são arrastados sobre ele. |

---

## `ViewEventArgs`

```csharp
public sealed class ViewEventArgs
```

Objeto de contexto entregue a todos os handlers registrados em componentes (tanto nos eventos diretos da view quanto via `EventManager`).

### Propriedades de `ViewEventArgs`

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `EventType` | `ViewEventType` | Obrigatório (`required get; init;`) | Tipo do evento que está sendo entregue ao handler. |
| `TargetView` | `FormigaView?` | `null` (`get; init;`) | Componente alvo no qual o evento está sendo disparado. |
| `PointerPosition` | `PointF` | `default` (`get; init;`) | Posição do ponteiro `(X, Y)` na janela no momento do evento. |
| `KeyCode` | `uint` | `0` (`get; init;`) | Código da tecla SDL (`SDL.Keycode` convertido para `uint`) em eventos de teclado (`OnKeyDown` / ativação por `Enter`/`Space`). |
| `Timestamp` | `DateTimeOffset` | `DateTimeOffset.UtcNow` (`get; init;`) | Instante UTC em que o objeto de evento foi criado. |
| `DragSourceView` | `FormigaView?` | `null` (`get; init;`) | Componente de origem durante operações de Drag and Drop interno (`OnDragStart`, `OnDragOver`, `OnDrop`, `OnDragEnd`). |
| `DragData` | `object?` | `null` (`get; init;`) | Carga de dados transportada durante uma operação de Drag and Drop interno (ex.: `CardItem` ou objeto customizado definido em `FormigaView.DragData`). |
| `DroppedFiles` | `IReadOnlyList<FormigaFileInfo>` | `Array.Empty<FormigaFileInfo>()` (`get; init;`) | Lista de arquivos aceitos recebidos do computador em eventos `ViewEventType.OnFileDrop`. |
| `Handled` | `bool` | `false` (`get; set;`) | Quando definido como `true`, interrompe a propagação do evento para handlers subsequentes ou ancestrais. |
| `ContextMenu` | `FormigaContextMenu?` | `null` (`get; set;`) | Menu de contexto personalizado retornado por um handler de `OnRightClick` para ser exibido exclusivamente para o componente clicado. |

### Métodos de `ViewEventArgs`

#### ShowContextMenu

```csharp
public FormigaContextMenu ShowContextMenu(ContextMenuOptions options)
public FormigaContextMenu ShowContextMenu(IEnumerable<MenuOption> items)
```

- **Para que serve:**
  Atalho prático para criar e associar um menu de contexto personalizado (`FormigaContextMenu`) diretamente dentro de um handler de `ViewEventType.OnRightClick`.
  - Valida o argumento contra `null` (`ArgumentNullException.ThrowIfNull`).
  - Instancia `new FormigaContextMenu(options)`, atribui a `ContextMenu`, marca `Handled = true` (evitando propagação para painéis ancestrais ou página) e retorna a instância criada.
  - A segunda sobrecarga encapsula `items.ToList()` em `new ContextMenuOptions { Items = ... }` e delega para a primeira sobrecarga.

- **Parâmetros:**
  - Sobrecarga 1: `options` (`ContextMenuOptions`) — configurações completas do menu de contexto (itens, largura, título/estilo).
  - Sobrecarga 2: `items` (`IEnumerable<MenuOption>`) — coleção de opções do menu.

- **Retorno:**
  - `FormigaContextMenu`: Instância do menu de contexto recém-criado e atribuído à propriedade `ContextMenu`.

- **Como usar:**

```csharp
api.OnRightClick(meuPainel, args =>
{
    args.ShowContextMenu(new[]
    {
        new MenuOption("Renomear", () => Console.WriteLine("Renomeando...")),
        MenuOption.Separator(),
        new MenuOption("Excluir", () => api.DeleteView(meuPainel))
    });
});
```

---

## `FileDropEventArgs`

```csharp
public sealed class FileDropEventArgs
```

Objeto de contexto entregue aos handlers de página (`FormigaPage.OnFileDrop`) e retornado por `InputManager.HandleExternalFilesDropped(...)` quando arquivos do computador são soltos sobre uma janela ou componente.

### Propriedades de `FileDropEventArgs`

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `TargetPage` | `FormigaPage` | Obrigatório (`required get; init;`) | Página (janela raiz ou interna) sobre a qual os arquivos foram soltos. |
| `TargetView` | `FormigaView?` | `null` (`get; init;`) | Componente alvo mais próximo com `AcceptFileDrop = true` sob o ponto de soltura, ou `null` se solto diretamente sobre a página. |
| `DropPosition` | `PointF` | `default` (`get; init;`) | Coordenada `(X, Y)` na janela onde os arquivos foram soltos. |
| `Files` | `IReadOnlyList<FormigaFileInfo>` | Obrigatório (`required get; init;`) | Lista de arquivos aceitos (após eventual filtragem por extensão no componente alvo). |
| `RejectedFiles` | `IReadOnlyList<FormigaFileInfo>` | `Array.Empty<FormigaFileInfo>()` (`get; init;`) | Lista de arquivos rejeitados por não corresponderem às extensões permitidas no componente alvo. |
| `Handled` | `bool` | `false` (`get; set;`) | Indica se o evento já foi consumido (por exemplo, por um `FormigaFilePicker`, por um componente alvo ou pela página filha), impedindo propagação adicional para a janela raiz. |
| `Timestamp` | `DateTimeOffset` | `DateTimeOffset.UtcNow` (`get; init;`) | Instante UTC em que a soltura de arquivos foi registrada. |

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Eventos, ContextMenu e FileDrop", width: 760, height: 440);

    var infoText = api.CreateText(
        page,
        "Arraste arquivos .txt/.png para o painel ou clique com o botão direito.",
        x: 24, y: 20, width: 700);

    // Painel que aceita Drag and Drop de arquivos filtrados + Menu de Contexto dinâmico
    var dropZone = api.CreatePanel(page, x: 24, y: 70, width: 420, height: 220);

    api.OnFileDrop(dropZone, args =>
    {
        string nomes = string.Join(", ", args.DroppedFiles.Select(f => f.FileName));
        infoText.Text = $"Arquivos aceitos no painel: {nomes}";
        args.Handled = true;
    }, acceptedExtensions: new[] { ".txt", ".png" });

    api.OnRightClick(dropZone, args =>
    {
        args.ShowContextMenu(new[]
        {
            new MenuOption("Limpar aviso", () => infoText.Text = "Aviso limpo."),
            new MenuOption("Ver posição do clique", () =>
                infoText.Text = $"Botão direito em ({args.PointerPosition.X:0}, {args.PointerPosition.Y:0})")
        });
    });

    // Fallback global na página para arquivos soltos fora do painel ou rejeitados
    api.OnFileDrop(page, fileArgs =>
    {
        infoText.Text = $"Soltos na página '{fileArgs.TargetPage.Title}': " +
                        $"{fileArgs.Files.Count} aceito(s), {fileArgs.RejectedFiles.Count} rejeitado(s).";
        fileArgs.Handled = true;
    });
});
```
