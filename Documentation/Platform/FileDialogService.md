# FileDialogService

- **Finalidade:** Abstração multiplataforma e implementação baseada em SDL3 para diálogos nativos de seleção (**Abrir arquivo**) e salvamento (**Salvar arquivo**) do sistema operacional (Windows, Linux e macOS), acompanhada dos modelos de metadados de arquivo, filtros, opções, resultados e utilitários seguros de gravação em disco.
- **Namespace:** `FormigaPresentationView.APIFormiga.Platform`
- **Arquivo fonte:** `APIFormiga\Platform\FileDialogService.cs`
- **Tipos definidos neste arquivo:**
  - `public interface IFileDialogService`
  - `public sealed class SdlFileDialogService : IFileDialogService`
  - `public sealed class FormigaFileInfo`
  - `public sealed class FileDialogFilter`
  - `public sealed class OpenFileDialogOptions`
  - `public sealed class SaveFileDialogOptions`
  - `public sealed class FileDialogResult`
  - `public sealed class FileExportResult`

---

## Visão Geral

`FileDialogService.cs` reúne toda a infraestrutura do **FormigaPresentationView** para interação com arquivos do sistema operacional:

- **`IFileDialogService`**: contrato assíncrono por callback para abrir diálogos nativos de abertura e salvamento de arquivos (facilmente substituível por mocks em testes via `new FormigaApplication(fileDialogService: ...)`).
- **`SdlFileDialogService`**: implementação multiplataforma que invoca `SDL.ShowOpenFileDialog` e `SDL.ShowSaveFileDialog`, mantendo o estado e os filtros nativos vivos até o retorno do callback do SO, liberando recursos nativos ao concluir e despachando o callback para a thread principal de UI via `dispatchToMainThread`.
- **Modelos de dados e utilitários**: `FormigaFileInfo`, `FileDialogFilter`, `OpenFileDialogOptions`, `SaveFileDialogOptions`, `FileDialogResult` e `FileExportResult`, além dos métodos estáticos `WriteTextToFile` e `WriteBytesToFile`.

Na prática, a maioria dos desenvolvedores consome esses tipos diretamente através dos métodos de fachada em `FormigaAPI` (`OpenFileDialog`, `SaveFileDialog`, `ExportTextFile`, `ExportBytesFile`, `WriteTextFile`) ou no componente `FormigaFilePicker`.

---

## Tipos Auxiliares, Opções e Modelos

### Classe `FormigaFileInfo`

Representa os metadados e utilitários de leitura de um arquivo selecionado em diálogo nativo ou recebido via Drag and Drop do computador.

#### Construtor

```csharp
public FormigaFileInfo(string fullPath)
```

- **Para que serve:** Constrói os metadados a partir do caminho completo (`ArgumentException.ThrowIfNullOrWhiteSpace`), extraindo `FileName`, `Extension` (em minúsculas), `Directory`, `Exists` e `SizeBytes` de forma segura (capturando exceções de E/S caso o arquivo não esteja acessível).

#### Propriedades

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `FullPath` | `string` | `get;` | Caminho completo do arquivo. |
| `FileName` | `string` | `get;` | Nome do arquivo com extensão (`Path.GetFileName`). |
| `Extension` | `string` | `get;` | Extensão normalizada em minúsculas (ex.: `".txt"`, `".png"`). |
| `Directory` | `string` | `get;` | Diretório pai do arquivo (`string.Empty` se ausente). |
| `Exists` | `bool` | `get;` | Indica se o arquivo existia em disco no momento da instanciação. |
| `SizeBytes` | `long` | `get;` | Tamanho do arquivo em bytes (`0` caso não exista ou falhe a leitura). |
| `FormattedSize` | `string` | `get;` | Tamanho formatado de forma legível via `FormatBytes(SizeBytes)` (ex.: `"2.4 KB"`). |

#### Métodos de `FormigaFileInfo`

##### `ReadAllText`

```csharp
public string ReadAllText(Encoding? encoding = null)
```

- **Para que serve:** Lê todo o conteúdo textual do arquivo em `FullPath` usando `encoding` (padrão: `Encoding.UTF8`).
- **Parâmetros:** `encoding` (`Encoding?`, padrão `null` → UTF-8).
- **Retorno:** `string` com o conteúdo do arquivo.

##### `ReadAllBytes`

```csharp
public byte[] ReadAllBytes()
```

- **Para que serve:** Lê todos os bytes brutos do arquivo em `FullPath`.
- **Parâmetros:** Nenhum.
- **Retorno:** `byte[]` com o conteúdo binário do arquivo.

##### `FormatBytes`

```csharp
public static string FormatBytes(long bytes)
```

- **Para que serve:** Formata uma contagem de bytes em formato legível (`"X B"` abaixo de 1 KB, `"X.# KB"` abaixo de 1 MB, `"X.## MB"` a partir de 1 MB).
- **Parâmetros:** `bytes` (`long`): quantidade de bytes.
- **Retorno:** `string` formatada.

---

### Classe `FileDialogFilter`

Define um filtro de extensões exibido nos diálogos nativos de Abrir/Salvar arquivo.

#### Construtores

```csharp
public FileDialogFilter()
public FileDialogFilter(string name, string pattern)
```

- **Para que serve:** Cria um filtro vazio (padrão `"Todos os arquivos"`, `"*"`) ou com rótulo e padrão normalizados (`NormalizePattern` remove `*.`/`.` iniciais e converte separadores `,` ou `;` para `;`, ex.: `"*.txt, .md"` → `"txt;md"`).

#### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Name` | `string` | `"Todos os arquivos"` (`get; set;`) | Rótulo exibido ao usuário no seletor de tipos do diálogo (ex.: `"Imagens (*.png;*.jpg)"`). |
| `Pattern` | `string` | `"*"` (`get; set;`) | Extensões separadas por ponto e vírgula sem ponto (ex.: `"png;jpg"` ou `"*"`). |

#### Método Interno Relevante

| Método | Visibilidade | Assinatura | Descrição |
| --- | --- | --- | --- |
| `NormalizePattern` | `internal static` | `internal static string NormalizePattern(string? pattern)` | Normaliza padrões como `"*.*"`, `"*.txt, .md"` para o formato esperado pelo SDL3 (`"*"` ou `"txt;md"`). |

---

### Classe `OpenFileDialogOptions`

Opções de configuração para o diálogo nativo de **Abrir arquivo**.

| Propriedade | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `DefaultDirectory` | `string?` | `null` (`get; set;`) | Pasta inicial opcional aberta pelo diálogo. |
| `AllowMultiple` | `bool` | `false` (`get; set;`) | Permite selecionar múltiplos arquivos simultaneamente. |
| `Filters` | `List<FileDialogFilter>` | Texto (`txt;md;log;csv`) e Todos (`*`) (`get; set;`) | Lista de filtros de extensões exibidos no diálogo. |

---

### Classe `SaveFileDialogOptions`

Opções de configuração para o diálogo nativo de **Salvar arquivo**.

| Propriedade | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `DefaultDirectory` | `string?` | `null` (`get; set;`) | Pasta inicial opcional aberta pelo diálogo. |
| `DefaultFileName` | `string` | `"documento.txt"` (`get; set;`) | Nome de arquivo sugerido inicialmente. |
| `DefaultExtension` | `string?` | `".txt"` (`get; set;`) | Extensão aplicada automaticamente caso o usuário salve sem informar extensão. |
| `Filters` | `List<FileDialogFilter>` | Texto (`txt`) e Todos (`*`) (`get; set;`) | Filtros de extensão exibidos no diálogo de salvamento. |

#### Métodos de `SaveFileDialogOptions`

##### `ResolveDefaultLocation`

```csharp
public string? ResolveDefaultLocation()
```

- **Para que serve:** Combina `DefaultDirectory` e `DefaultFileName` (`Path.Combine`) para fornecer o caminho inicial sugerido ao diálogo nativo, retornando `DefaultDirectory`, `DefaultFileName` ou `null` conforme o que estiver preenchido.
- **Retorno:** `string?`.

##### `EnsureExtension`

```csharp
public string EnsureExtension(string path)
```

- **Para que serve:** Acrescenta `DefaultExtension` (garantindo o ponto inicial `.`) ao `path` informado caso `path` ainda não tenha extensão (`!Path.HasExtension(path)`).
- **Parâmetros:** `path` (`string`): caminho retornado pelo diálogo.
- **Retorno:** `string` com a extensão garantida.

---

### Classe `FileDialogResult`

Encapsula o resultado retornado após o usuário concluir ou cancelar um diálogo nativo de arquivo.

#### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Cancelled` | `bool` | `false` (`get; init;`) | Indica se o usuário cancelou o diálogo sem selecionar arquivo. |
| `ErrorMessage` | `string?` | `null` (`get; init;`) | Mensagem de erro caso tenha ocorrido falha ao abrir ou ler o resultado do diálogo. |
| `SelectedFilterIndex` | `int` | `-1` (`get; init;`) | Índice do filtro selecionado pelo usuário no diálogo (`-1` quando não informado). |
| `Files` | `IReadOnlyList<FormigaFileInfo>` | `Array.Empty<FormigaFileInfo>()` (`get; init;`) | Lista de arquivos escolhidos pelo usuário. |
| `FirstFile` | `FormigaFileInfo?` | calculado (`get;`) | Primeiro arquivo de `Files`, ou `null` se vazio. |
| `FirstPath` | `string?` | calculado (`get;`) | `FirstFile?.FullPath`. |
| `Success` | `bool` | calculado (`get;`) | `true` somente quando `!Cancelled && string.IsNullOrEmpty(ErrorMessage) && Files.Count > 0`. |

#### Métodos de Fábrica de `FileDialogResult`

##### `FromPaths`

```csharp
public static FileDialogResult FromPaths(IEnumerable<string> paths, int filterIndex = -1)
```

- **Para que serve:** Cria um `FileDialogResult` convertendo cada caminho não vazio em `FormigaFileInfo`. Se a lista resultante estiver vazia, marca `Cancelled = true`.
- **Parâmetros:** `paths` (`IEnumerable<string>`), `filterIndex` (`int`, padrão `-1`).
- **Retorno:** `FileDialogResult`.

##### `CreateCancelled`

```csharp
public static FileDialogResult CreateCancelled()
```

- **Para que serve:** Cria um resultado indicando cancelamento pelo usuário (`Cancelled = true`).
- **Retorno:** `FileDialogResult`.

##### `CreateError`

```csharp
public static FileDialogResult CreateError(string message)
```

- **Para que serve:** Cria um resultado de erro (`Cancelled = false`, `ErrorMessage = message`).
- **Parâmetros:** `message` (`string`): descrição do erro.
- **Retorno:** `FileDialogResult`.

---

### Classe `FileExportResult`

Representa o resultado de uma operação de exportação/gravação de arquivo em disco.

| Propriedade | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Success` | `bool` | `false` (`get; init;`) | Indica se o arquivo foi gravado com sucesso. |
| `Cancelled` | `bool` | `false` (`get; init;`) | Indica se o usuário cancelou o diálogo antes da gravação. |
| `FilePath` | `string?` | `null` (`get; init;`) | Caminho final em disco onde o arquivo foi salvo. |
| `BytesWritten` | `long` | `0` (`get; init;`) | Quantidade de bytes gravados no arquivo. |
| `ErrorMessage` | `string?` | `null` (`get; init;`) | Mensagem de erro em caso de falha na gravação. |

---

## Interface `IFileDialogService`

### Métodos de `IFileDialogService`

#### ShowOpenFileDialog

```csharp
void ShowOpenFileDialog(
    IntPtr nativeWindowHandle,
    OpenFileDialogOptions options,
    Action<FileDialogResult> onCompleted)
```

- **Para que serve:** Abre o diálogo nativo de **Abrir arquivo** associado à janela nativa informada e invoca `onCompleted` com o `FileDialogResult` quando o usuário finalizar ou cancelar.

#### ShowSaveFileDialog

```csharp
void ShowSaveFileDialog(
    IntPtr nativeWindowHandle,
    SaveFileDialogOptions options,
    Action<FileDialogResult> onCompleted)
```

- **Para que serve:** Abre o diálogo nativo de **Salvar arquivo** associado à janela nativa informada e invoca `onCompleted` com o `FileDialogResult`.

---

## Classe `SdlFileDialogService`

### Construtores

```csharp
public SdlFileDialogService(Action<Action>? dispatchToMainThread = null)
```

- **Para que serve:** Cria o serviço de diálogos nativos SDL3. Como o SDL3 pode invocar o callback do diálogo em uma thread de sistema operacional diferente da thread principal, o parâmetro `dispatchToMainThread` permite redirecionar a execução de `onCompleted` para a thread da UI (em `FormigaApplication`, é passado `EnqueueMainThreadAction`).
- **Parâmetros:**
  - `dispatchToMainThread` (`Action<Action>?`): despachante opcional para a thread principal; quando `null`, executa `onCompleted` diretamente na thread do callback.
- **Como usar:**

```csharp
IFileDialogService service = new SdlFileDialogService(app.EnqueueMainThreadAction);
```

---

### Propriedades e Eventos

`SdlFileDialogService` não expõe propriedades ou eventos públicos. Internamente mantém um `HashSet<PendingDialogState>` sincronizado para manter os delegates de callback e filtros nativos protegidos contra coleta de lixo (GC) enquanto o diálogo nativo estiver aberto.

---

### Métodos de `SdlFileDialogService`

#### ShowOpenFileDialog

```csharp
public void ShowOpenFileDialog(
    IntPtr nativeWindowHandle,
    OpenFileDialogOptions options,
    Action<FileDialogResult> onCompleted)
```

- **Para que serve:** Converte `options.Filters` em `SDL.DialogFileFilter[]`, registra o estado pendente contra coleta prematura do GC e invoca `SDL.ShowOpenFileDialog`. Ao concluir, converte a lista de strings UTF-8 retornada pelo SDL3 (`ParseFileList`), libera os filtros nativos e despacha `onCompleted(result)` na thread principal. Se ocorrer exceção, entrega `FileDialogResult.CreateError(ex.Message)`.
- **Parâmetros:**
  - `nativeWindowHandle` (`IntPtr`): handle nativo `SDL_Window*` da janela proprietária (pode ser `IntPtr.Zero`).
  - `options` (`OpenFileDialogOptions`): opções de abertura (não pode ser `null`).
  - `onCompleted` (`Action<FileDialogResult>`): callback de conclusão (não pode ser `null`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.OpenFileDialog(page, new OpenFileDialogOptions
{
    AllowMultiple = true,
    Filters =
    [
        new FileDialogFilter("Planilhas CSV", "csv"),
        new FileDialogFilter("Todos os arquivos", "*")
    ]
}, result =>
{
    if (result.Success)
    {
        foreach (FormigaFileInfo file in result.Files)
            Console.WriteLine($"{file.FileName} ({file.FormattedSize})");
    }
});
```

---

#### ShowSaveFileDialog

```csharp
public void ShowSaveFileDialog(
    IntPtr nativeWindowHandle,
    SaveFileDialogOptions options,
    Action<FileDialogResult> onCompleted)
```

- **Para que serve:** Abre o diálogo nativo de salvamento via `SDL.ShowSaveFileDialog` usando `options.ResolveDefaultLocation()`. Quando o usuário confirma um caminho, aplica automaticamente `options.EnsureExtension(path)` antes de despachar o `FileDialogResult` para `onCompleted`.
- **Parâmetros:**
  - `nativeWindowHandle` (`IntPtr`): handle nativo da janela proprietária.
  - `options` (`SaveFileDialogOptions`): opções de salvamento (não pode ser `null`).
  - `onCompleted` (`Action<FileDialogResult>`): callback de conclusão (não pode ser `null`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.SaveFileDialog(page, new SaveFileDialogOptions
{
    DefaultFileName = "relatorio.json",
    DefaultExtension = ".json",
    Filters = [new FileDialogFilter("JSON (*.json)", "json")]
}, result =>
{
    if (result.Success && result.FirstPath is not null)
        Console.WriteLine($"Salvar em: {result.FirstPath}");
});
```

---

#### WriteTextToFile

```csharp
public static FileExportResult WriteTextToFile(
    string path,
    string content,
    string? defaultExtension = ".txt",
    Encoding? encoding = null)
```

- **Para que serve:** Grava texto em disco de forma segura: valida o caminho, aplica `defaultExtension` se o arquivo não possuir extensão, cria automaticamente diretórios pai inexistentes (`Directory.CreateDirectory`) e escreve os bytes (padrão UTF-8 sem BOM). Qualquer exceção de E/S é capturada e retornada em `FileExportResult.ErrorMessage`.
- **Parâmetros:**
  - `path` (`string`): caminho de destino.
  - `content` (`string`): texto a ser gravado (`null` é tratado como `string.Empty`).
  - `defaultExtension` (`string?`): extensão padrão (padrão `".txt"`).
  - `encoding` (`Encoding?`): codificação desejada (padrão: `new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)`).
- **Retorno:** `FileExportResult` com `Success`, `FilePath`, `BytesWritten` ou `ErrorMessage`.
- **Como usar:**

```csharp
FileExportResult res = SdlFileDialogService.WriteTextToFile("export/notas", "Conteúdo salvo", ".txt");
if (res.Success)
    Console.WriteLine($"Salvo em {res.FilePath} ({res.BytesWritten} bytes)");
```

---

#### WriteBytesToFile

```csharp
public static FileExportResult WriteBytesToFile(
    string path,
    byte[] data,
    string? defaultExtension = null)
```

- **Para que serve:** Grava um array de bytes em disco de forma segura, garantindo opcionalmente uma extensão padrão e criando diretórios intermediários caso não existam. Captura exceções de E/S em `FileExportResult`.
- **Parâmetros:**
  - `path` (`string`): caminho de destino.
  - `data` (`byte[]`): dados binários a gravar (`null` é tratado como array vazio).
  - `defaultExtension` (`string?`): extensão padrão opcional (padrão `null`).
- **Retorno:** `FileExportResult`.
- **Como usar:**

```csharp
byte[] pngBytes = File.ReadAllBytes("origem.png");
FileExportResult res = SdlFileDialogService.WriteBytesToFile("saida/copia", pngBytes, ".png");
```

---

## Exemplo Completo

Exemplo prático usando `FormigaAPI` com diálogos nativos de abertura e exportação de texto baseados em `SdlFileDialogService`:

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.WindowManager;

FormigaAPI.Run(api =>
{
    FormigaPage page = api.CreatePage("Editor Rápido de Notas", 720, 440);
    var status = api.CreateText(page, "Nenhum arquivo carregado.", x: 24, y: 20, fontSize: 13);

    var editor = api.CreateRichBox(page, new RichBoxOptions
    {
        X = 24,
        Y = 60,
        Width = 672,
        Height = 290,
        Placeholder = "Digite suas anotações ou abra um arquivo..."
    });

    api.CreateButton(page, "Abrir Arquivo...", x: 24, y: 370, width: 160, height: 40, onClick: () =>
    {
        api.OpenFileDialog(page, new OpenFileDialogOptions
        {
            AllowMultiple = false,
            Filters =
            [
                new FileDialogFilter("Textos (*.txt;*.md)", "txt;md"),
                new FileDialogFilter("Todos os arquivos", "*")
            ]
        }, result =>
        {
            if (result.Success && result.FirstFile is { } file)
            {
                editor.Text = file.ReadAllText();
                status.Text = $"Aberto: {file.FileName} ({file.FormattedSize})";
            }
        });
    });

    api.CreateButton(page, "Exportar .txt...", x: 200, y: 370, width: 160, height: 40, onClick: () =>
    {
        api.ExportTextFile(page, editor.Text, new SaveFileDialogOptions
        {
            DefaultFileName = "anotacoes.txt",
            DefaultExtension = ".txt"
        }, export =>
        {
            if (export.Success)
                api.ShowToast(page, $"Salvo em {export.FilePath} ({export.BytesWritten} bytes)", ToastType.Success);
            else if (!export.Cancelled)
                api.ShowToast(page, $"Erro: {export.ErrorMessage}", ToastType.Error);
        });
    });
});
```
