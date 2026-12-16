# FormigaFilePicker

- **Finalidade**: Recebimento de arquivos do computador via navegador nativo do sistema operacional ou arrastar e soltar (Drag and Drop).
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaFilePicker.cs`
- **Herança / Interfaces**: `FormigaView` (`IDisposable`)

---

## Visão Geral

`FormigaFilePicker` é um componente visual projetado para receber um ou vários arquivos do computador do usuário. Ele combina duas formas de entrada integradas:
1. Um botão interno clicável ("Abrir arquivo") que aciona o diálogo nativo de seleção de arquivos do sistema operacional (Windows, Linux ou macOS).
2. Suporte nativo a Drag and Drop de arquivos diretamente do explorador de arquivos do PC para a área do componente.

O componente valida automaticamente extensões permitidas (`AcceptedFileExtensions`), armazena os arquivos aceitos em `SelectedFiles`, registra a origem da seleção (`LastSource`) e atualiza automaticamente sua mensagem de rodapé (`StatusMessage`).

> **Importante**: Ao criar via `FormigaAPI.CreateFilePicker(...)` (ou adicionar a um container via `AddToPanel` / `AddToSideBar` / `AddToTab`), o framework conecta automaticamente o `RequestOpenDialogHandler` para que o diálogo nativo funcione ao clicar.

---

## Tipos Auxiliares, Opções e Enums

### `FilePickerOptions` (class)

Opções de configuração utilizadas em `FormigaAPI.CreateFilePicker` e no construtor de `FormigaFilePicker`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `"Receber arquivo do computador"` | Título exibido no cabeçalho do componente. |
| `Placeholder` | `string` | `"Arraste um arquivo aqui ou clique em \"Abrir arquivo\""` | Texto instrutivo exibido quando nenhum arquivo foi selecionado. |
| `ButtonText` | `string` | `"Abrir arquivo"` | Rótulo do botão interno de abertura do navegador nativo. |
| `AllowMultiple` | `bool` | `false` | Permite selecionar ou receber múltiplos arquivos simultaneamente. |
| `AcceptFileDrop` | `bool` | `true` | Habilita o recebimento de arquivos via Drag and Drop do sistema operacional. |
| `DefaultDirectory` | `string?` | `null` | Diretório inicial sugerido ao abrir o diálogo nativo de arquivos. |
| `Filters` | `List<FileDialogFilter>` | `[("Arquivos de Texto (*.txt)", "txt;md;log;csv"), ("Todos os arquivos", "*")]` | Filtros exibidos no navegador nativo de arquivos. |
| `AcceptedExtensions` | `List<string>?` | `null` | Lista de extensões aceitas (ex.: `[".txt", ".md"]`). Normalizadas automaticamente (com `.` e minúsculas). Quando `null` ou vazia, aceita qualquer extensão. |
| `X` | `float` | `0f` | Coordenada X do componente no layout. |
| `Y` | `float` | `0f` | Coordenada Y do componente no layout. |
| `Width` | `float` | `360f` | Largura inicial do componente. |
| `Height` | `float` | `112f` | Altura inicial do componente. |
| `CornerRadius` | `float?` | `null` | Raio dos cantos arredondados. |
| `Opacity` | `float` | `1f` | Opacidade (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda customizada. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque (botão interno e realce de Drag and Drop). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no layout. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no layout. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas do componente. |
| `OnFileSelected` | `Action<FormigaFileInfo>?` | `null` | Callback disparado com o primeiro arquivo aceito. |
| `OnFilesSelected` | `Action<IReadOnlyList<FormigaFileInfo>>?` | `null` | Callback disparado com a lista completa de arquivos aceitos. |
| `OnFilesRejected` | `Action<IReadOnlyList<FormigaFileInfo>>?` | `null` | Callback disparado quando arquivos recebidos são rejeitados por extensão inválida. |

*(Os tipos `FormigaFileInfo`, `FileDialogFilter` e `OpenFileDialogOptions` pertencem ao namespace `FormigaPresentationView.APIFormiga.Platform`.)*

---

## Construtores

### `FormigaFilePicker(FilePickerOptions? options = null)`

```csharp
public FormigaFilePicker(FilePickerOptions? options = null)
```

- **Parâmetros**:
  - `options` (`FilePickerOptions?`, padrão `null`): Opções de configuração inicial.
- **Comportamento**: Define `AcceptFileDrop = true` por padrão e, quando `options` é fornecido, copia títulos, filtros, normaliza `AcceptedExtensions` para `AcceptedFileExtensions` (herdada de `FormigaView`), aplica layout, estilos e inscreve os callbacks `OnFileSelected`, `OnFilesSelected` e `OnFilesRejected`.
- **Exemplo**:

```csharp
// Via FormigaAPI (conecta automaticamente o diálogo nativo do SO)
var picker = api.CreateFilePicker(page, new FilePickerOptions
{
    X = 24,
    Y = 24,
    Width = 420,
    Height = 120,
    Title = "Importar Planilha",
    AllowMultiple = false,
    AcceptedExtensions = [".csv", ".txt"],
    Filters = [new FileDialogFilter("Arquivos CSV/Texto", "csv;txt")],
    OnFileSelected = file => Console.WriteLine($"Recebido: {file.FullPath}")
});

// Instanciação direta
var directPicker = new FormigaFilePicker(new FilePickerOptions
{
    Title = "Anexos",
    AllowMultiple = true
});
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `true` (`public override get`) | Indica que o componente pode receber foco. |
| `Title` | `string` | `"Receber arquivo do computador"` (`public get/set`) | Título principal exibido no componente. |
| `Placeholder` | `string` | `"Arraste um arquivo aqui ou clique em \"Abrir arquivo\""` (`public get/set`) | Mensagem exibida enquanto não há seleção. |
| `ButtonText` | `string` | `"Abrir arquivo"` (`public get/set`) | Texto do botão interno que dispara o navegador de arquivos. |
| `AllowMultiple` | `bool` | `false` (`public get/set`) | Permite receber múltiplos arquivos de uma vez. |
| `DefaultDirectory` | `string?` | `null` (`public get/set`) | Pasta inicial usada ao abrir o diálogo nativo. |
| `Filters` | `List<FileDialogFilter>` | `new()` (`public get/set`) | Lista de filtros de extensão para o diálogo nativo. |
| `CornerRadius` | `float?` | `null` (`public get/set`) | Raio dos cantos arredondados. |
| `BackgroundColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo customizada. |
| `BorderColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da borda customizada. |
| `AccentColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de destaque customizada. |
| `SelectedFiles` | `IReadOnlyList<FormigaFileInfo>` | Lista vazia (`public get`) | Lista somente leitura dos arquivos atualmente selecionados ou recebidos por Drag and Drop. |
| `SelectedFile` | `FormigaFileInfo?` | `null` (`public get`) | Primeiro arquivo da lista `SelectedFiles`, ou `null` se nenhum. |
| `LastSource` | `string` | `string.Empty` (`public get; private set`) | Origem textual da última seleção (ex.: `"Navegador de arquivos"` ou `"Drag and Drop"`). |
| `StatusMessage` | `string` | `string.Empty` (`public get/set`) | Mensagem informativa exibida no rodapé do componente (atualizada automaticamente ao receber/rejeitar arquivos). |
| `RequestOpenDialogHandler` | `Action<FormigaFilePicker>?` | `null` (`internal get/set`) | Callback interno conectado pela `FormigaApplication` para abrir o diálogo nativo de arquivos. |

*(Herda também `AcceptFileDrop`, `AcceptedFileExtensions` e `IsFileDragOver` de `FormigaView`.)*

### Eventos

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `OnFileSelected` | `Action<FormigaFileInfo>?` | `public event` | Disparado quando pelo menos um arquivo válido é recebido, entregando o primeiro arquivo aceito. |
| `OnFilesSelected` | `Action<IReadOnlyList<FormigaFileInfo>>?` | `public event` | Disparado quando arquivos válidos são recebidos, entregando a lista completa somente leitura. |
| `OnFilesRejected` | `Action<IReadOnlyList<FormigaFileInfo>>?` | `public event` | Disparado quando um ou mais arquivos recebidos não passam na validação de `AcceptsExtension`. |

---

## Métodos

### `GetOpenButtonRect`

```csharp
public RectF GetOpenButtonRect()
```

- **Para que serve**: Calcula o retângulo do botão interno `"Abrir arquivo"` posicionado à direita e centralizado verticalmente dentro de `Bounds`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` com a área clicável do botão interno.
- **Como usar**:

```csharp
RectF btnRect = picker.GetOpenButtonRect();
Console.WriteLine($"Botão Abrir: ({btnRect.X}, {btnRect.Y}, {btnRect.Width}x{btnRect.Height})");
```

---

### `OpenDialog`

```csharp
public void OpenDialog()
```

- **Para que serve**: Solicita a abertura do navegador de arquivos nativo do sistema operacional vinculado a este componente (via `RequestOpenDialogHandler`). Não executa se o componente estiver descartado (`IsDisposed`) ou desabilitado (`!IsEnabled`).
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
// Abre o diálogo nativo programaticamente (por exemplo, a partir de um atalho ou outro botão)
picker.OpenDialog();
```

---

### `BuildOpenDialogOptions`

```csharp
public OpenFileDialogOptions BuildOpenDialogOptions()
```

- **Para que serve**: Constrói um objeto `OpenFileDialogOptions` pronto para ser passado ao serviço nativo de arquivos, preenchido com `DefaultDirectory`, `AllowMultiple` e uma cópia de `Filters` (usando `"Todos os arquivos" (*)` como fallback caso `Filters` esteja vazia).
- **Parâmetros**: Nenhum.
- **Retorno**: `OpenFileDialogOptions` configurado a partir do estado atual do componente.
- **Como usar**:

```csharp
OpenFileDialogOptions dialogOpts = picker.BuildOpenDialogOptions();
api.OpenFileDialog(page, dialogOpts, result =>
{
    if (result.Success)
        picker.ApplyReceivedFiles(result.Files, "Diálogo manual");
});
```

---

### `AcceptsExtension`

```csharp
public bool AcceptsExtension(string? extension)
```

- **Para que serve**: Verifica se a extensão informada (com ou sem ponto inicial, case-insensitive) é permitida pela lista `AcceptedFileExtensions`. Retorna `true` para qualquer extensão se `AcceptedFileExtensions` for `null` ou vazia, ou se contiver `"*"` / `".*"`.
- **Parâmetros**:
  - `extension` (`string?`): Extensão a validar (ex.: `".txt"` ou `"txt"`).
- **Retorno**: `bool` indicando se a extensão é aceita.
- **Como usar**:

```csharp
bool okPng = picker.AcceptsExtension(".png");
bool okTxt = picker.AcceptsExtension("txt");
```

---

### `ApplyReceivedFiles`

```csharp
public IReadOnlyList<FormigaFileInfo> ApplyReceivedFiles(IEnumerable<FormigaFileInfo> files, string source)
```

- **Para que serve**: Processa uma coleção de arquivos recebidos (seja do navegador nativo, de Drag and Drop ou de código externo):
  - Separa os arquivos entre aceitos e rejeitados usando `AcceptsExtension`.
  - Respeita `AllowMultiple` (quando `false`, mantém apenas o primeiro arquivo aceito).
  - Dispara `OnFilesRejected` se houver arquivos rejeitados.
  - Se houver arquivos aceitos, substitui `SelectedFiles`, atualiza `LastSource` e `StatusMessage`, invalida o componente e dispara `OnFileSelected` e `OnFilesSelected`.
  - Caso nenhum arquivo seja aceito mas haja rejeitados, atualiza `StatusMessage` informando a extensão não permitida.
- **Parâmetros**:
  - `files` (`IEnumerable<FormigaFileInfo>`): Arquivos recebidos (lança `ArgumentNullException` se `null`).
  - `source` (`string`): Descrição da origem da seleção (ex.: `"Drag and Drop"`, `"Navegador de arquivos"`).
- **Retorno**: `IReadOnlyList<FormigaFileInfo>` contendo os arquivos que foram aceitos.
- **Como usar**:

```csharp
var arquivo = FormigaFileInfo.FromPath(@"C:\temp\relatorio.txt");
var aceitos = picker.ApplyReceivedFiles([arquivo], "Carregamento automático");
Console.WriteLine($"Aceitos: {aceitos.Count} | Status: {picker.StatusMessage}");
```

---

### `ClearSelection`

```csharp
public void ClearSelection()
```

- **Para que serve**: Limpa `SelectedFiles`, zera `LastSource` e `StatusMessage`, e solicita redesenho do componente.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
picker.ClearSelection();
```

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve**: Desconecta `RequestOpenDialogHandler`, limpa todos os eventos (`OnFileSelected`, `OnFilesSelected`, `OnFilesRejected`), esvazia `_selectedFiles` e chama `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
picker.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Importador de Arquivos", width: 520, height: 300);

    var lblInfo = api.CreateText(page, "Nenhum arquivo carregado.", x: 24, y: 170, width: 460, fontSize: 14);

    var picker = api.CreateFilePicker(page, new FilePickerOptions
    {
        X = 24,
        Y = 24,
        Width = 460,
        Height = 120,
        Title = "Enviar documentos",
        Placeholder = "Arraste arquivos .txt ou .md aqui ou clique no botão",
        ButtonText = "Procurar...",
        AllowMultiple = true,
        AcceptedExtensions = [".txt", ".md", ".csv"],
        Filters =
        [
            new FileDialogFilter("Documentos (*.txt, *.md, *.csv)", "txt;md;csv"),
            new FileDialogFilter("Todos os arquivos", "*")
        ],
        AccentColor = FormigaColor.FromHex("#10B981"),
        OnFilesSelected = files =>
        {
            lblInfo.Text = $"{files.Count} arquivo(s) recebido(s) via {files[0].FileName}...";
        },
        OnFilesRejected = rejected =>
        {
            api.ShowToast(page, $"Arquivo não suportado: {rejected[0].FileName}", ToastType.Warning);
        }
    });

    api.CreateButton(page, "Limpar seleção", x: 24, y: 220, width: 140, height: 36, onClick: () =>
    {
        picker.ClearSelection();
        lblInfo.Text = "Seleção limpa.";
    });
});
```
