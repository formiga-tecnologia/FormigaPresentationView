# FormigaImage

- **Finalidade**: Exibição de imagens (`.png`, `.jpg`, `.jpeg`) a partir de arquivo em disco ou bytes em memória, com controle de escala, dimensões, cantos arredondados, rotação, opacidade e borda.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaImage.cs`
- **Herança / Interfaces**: `FormigaView` (`IDisposable`)

---

## Visão Geral

`FormigaImage` encapsula a decodificação (via SkiaSharp `SKImage`) e renderização de imagens rasterizadas em tela. Suporta carregamento tanto por caminho de arquivo (`SourcePath` / `LoadFromFile`) quanto diretamente por array de bytes (`ImageBytes` / `LoadFromBytes`), resolvendo automaticamente caminhos relativos a partir do diretório de trabalho ou de `AppContext.BaseDirectory`.

Oferece quatro modos de ajuste (`ImageScaleMode`), captura mensagens de erro de carregamento em `LoadError` sem lançar exceções não tratadas e gerencia o descarte seguro da memória nativa do `SKImage`.

---

## Tipos Auxiliares, Opções e Enums

### `ImageScaleMode` (enum)

Define como a imagem é ajustada dentro do retângulo (`Width` × `Height`) do componente.

| Valor | Descrição |
| --- | --- |
| `Contain` | Mantém a proporção original exibindo a imagem inteira dentro da área, sem cortes. |
| `Cover` | Mantém a proporção original preenchendo toda a área, recortando o excesso. |
| `Stretch` | Estica a imagem para preencher exatamente a largura e a altura configuradas (pode distorcer). |
| `None` | Centraliza a imagem em seu tamanho natural sem redimensionar. |

### `ImageOptions` (class)

Opções de criação utilizadas via `FormigaAPI.CreateImage` ou construtor de `FormigaImage`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `SourcePath` | `string?` | `null` | Caminho do arquivo de imagem (`.png`, `.jpg`, `.jpeg`). Ignorado na inicialização se `ImageBytes` estiver preenchido. |
| `ImageBytes` | `byte[]?` | `null` | Bytes codificados da imagem em memória. Tem precedência sobre `SourcePath` no construtor. |
| `X` | `float` | `0f` | Coordenada X do componente no layout. |
| `Y` | `float` | `0f` | Coordenada Y do componente no layout. |
| `Width` | `float` | `180f` | Largura inicial do componente. |
| `Height` | `float` | `120f` | Altura inicial do componente. |
| `ScaleMode` | `ImageScaleMode` | `ImageScaleMode.Contain` | Modo de ajuste da imagem dentro do container. |
| `Opacity` | `float` | `1f` | Opacidade da imagem (`0f` a `1f`). |
| `CornerRadius` | `float` | `6f` | Raio de arredondamento dos cantos (mínimo `0f`). |
| `RotationDegrees` | `float` | `0f` | Rotação inicial da imagem em graus. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo visível atrás da imagem (ou em áreas vazias/transparências). |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda ao redor do componente. |
| `BorderWidth` | `float` | `1f` | Espessura da borda em pixels lógicos (mínimo `0f`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no layout. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no layout. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas do componente. |

---

## Construtores

### `FormigaImage(ImageOptions? options = null)`

```csharp
public FormigaImage(ImageOptions? options = null)
```

- **Parâmetros**:
  - `options` (`ImageOptions?`, padrão `null`): Configurações iniciais de layout, aparência e fonte da imagem.
- **Comportamento**: Aplica layout, `ScaleMode`, `Opacity`, `CornerRadius`, `RotationDegrees`, cores e borda. Se `options.ImageBytes` não for nulo nem vazio, chama `LoadFromBytes(options.ImageBytes)`; caso contrário, se `options.SourcePath` não for nulo/espaço em branco, chama `LoadFromFile(options.SourcePath)`.
- **Exemplo**:

```csharp
// Via FormigaAPI
var logo = api.CreateImage(page, new ImageOptions
{
    SourcePath = "Assets/logo.png",
    X = 20,
    Y = 20,
    Width = 200,
    Height = 120,
    ScaleMode = ImageScaleMode.Contain,
    CornerRadius = 10f
});

// Instanciação direta com bytes em memória
byte[] pngBytes = File.ReadAllBytes("Assets/banner.png");
var banner = new FormigaImage(new ImageOptions
{
    ImageBytes = pngBytes,
    Width = 360,
    Height = 160,
    ScaleMode = ImageScaleMode.Cover
});
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `SkiaImage` | `SKImage?` | `null` (`internal get`) | Instância SkiaSharp decodificada em memória, usada pelo motor de renderização. |
| `SourcePath` | `string?` | `null` (`public get/set`) | Caminho do arquivo de imagem. Ao definir um valor não vazio, chama `LoadFromFile`; ao definir `null`/vazio, chama `ClearImage()`. |
| `IsLoaded` | `bool` | `false` (`public get`) | Retorna `true` se há uma `SKImage` válida decodificada em memória. |
| `LoadError` | `string?` | `null` (`public get; private set`) | Mensagem descritiva do erro ocorrido na última tentativa de carregamento, ou `null` se bem-sucedido. |
| `NaturalWidth` | `int` | `0` (`public get`) | Largura original em pixels da imagem carregada (ou `0` se nenhuma imagem estiver carregada). |
| `NaturalHeight` | `int` | `0` (`public get`) | Altura original em pixels da imagem carregada (ou `0` se nenhuma imagem estiver carregada). |
| `ScaleMode` | `ImageScaleMode` | `ImageScaleMode.Contain` (`public get/set`) | Modo de ajuste da imagem dentro dos limites. |
| `CornerRadius` | `float` | `6f` (`public get/set`) | Raio de arredondamento dos cantos (limitado a `>= 0f`). |
| `BackgroundColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo do quadro da imagem. |
| `BorderColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da borda do componente. |
| `BorderWidth` | `float` | `1f` (`public get/set`) | Espessura da borda (limitada a `>= 0f`). |

*(Não define eventos próprios adicionais; herda todos os eventos de `FormigaView`, como `OnClick`, `OnHover`, `OnFileDrop`, etc.)*

---

## Métodos

### `LoadFromFile`

```csharp
public bool LoadFromFile(string path)
```

- **Para que serve**: Carrega e decodifica uma imagem (`.png`, `.jpg`, `.jpeg`) a partir de um arquivo em disco. Tenta resolver o caminho absoluto, relativo ao diretório atual ou relativo a `AppContext.BaseDirectory`. Caso já exista uma imagem carregada, descarta o `SKImage` anterior antes de substituir. Em caso de falha, limpa a imagem atual, registra a causa em `LoadError` e retorna `false`.
- **Parâmetros**:
  - `path` (`string`): Caminho absoluto ou relativo do arquivo de imagem.
- **Retorno**: `bool` — `true` se a imagem foi carregada com sucesso; `false` caso contrário.
- **Como usar**:

```csharp
if (!imageView.LoadFromFile("Assets/foto.jpg"))
{
    Console.WriteLine($"Falha ao carregar: {imageView.LoadError}");
}
else
{
    Console.WriteLine($"Carregada: {imageView.NaturalWidth}x{imageView.NaturalHeight}");
}
```

---

### `LoadFromBytes`

```csharp
public bool LoadFromBytes(byte[] bytes)
```

- **Para que serve**: Decodifica uma imagem a partir de um array de bytes em memória (ex.: download HTTP, recurso embutido ou banco de dados). Substitui e descarta o `SKImage` anterior em caso de sucesso; em caso de falha, preenche `LoadError` e retorna `false`.
- **Parâmetros**:
  - `bytes` (`byte[]`): Array de bytes codificados da imagem (lança `ArgumentNullException` se `null`).
- **Retorno**: `bool` — `true` se os bytes foram decodificados em uma imagem válida; `false` caso contrário.
- **Como usar**:

```csharp
byte[] data = await httpClient.GetByteArrayAsync("https://exemplo.com/avatar.png");
bool ok = imageView.LoadFromBytes(data);
```

---

### `SetSize`

```csharp
public void SetSize(float width, float height)
```

- **Para que serve**: Altera dinamicamente a largura e altura da imagem na tela. Remove quaisquer dimensões percentuais (`Layout.WidthPercent = null`, `Layout.HeightPercent = null`), aplica o mínimo de `16f` em cada eixo, sinaliza `OwnerPage.NeedsLayout = true` e chama `Invalidate()`.
- **Parâmetros**:
  - `width` (`float`): Nova largura em pixels lógicos (mínimo aplicado: `16f`).
  - `height` (`float`): Nova altura em pixels lógicos (mínimo aplicado: `16f`).
- **Retorno**: `void`.
- **Como usar**:

```csharp
// Redimensiona a imagem para 320x240 em tempo de execução
imageView.SetSize(320f, 240f);
```

---

### `ClearImage`

```csharp
public void ClearImage()
```

- **Para que serve**: Remove a imagem atualmente exibida, descarta a instância interna `SKImage`, limpa `SourcePath` e `LoadError`, e solicita redesenho.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
imageView.ClearImage();
```

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve**: Libera o recurso nativo `_skImage` (SkiaSharp) e executa `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
imageView.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Visualizador de Imagem", width: 560, height: 420);

    var preview = api.CreateImage(page, new ImageOptions
    {
        SourcePath = "Assets/sample.png",
        X = 24,
        Y = 24,
        Width = 360,
        Height = 240,
        ScaleMode = ImageScaleMode.Contain,
        CornerRadius = 12f,
        BackgroundColor = FormigaColor.FromHex("#1E293B"),
        BorderColor = FormigaColor.FromHex("#475569"),
        BorderWidth = 1.5f
    });

    api.CreateButton(page, "Cover", x: 24, y: 284, width: 100, height: 36, onClick: () =>
    {
        preview.ScaleMode = ImageScaleMode.Cover;
    });

    api.CreateButton(page, "Contain", x: 134, y: 284, width: 100, height: 36, onClick: () =>
    {
        preview.ScaleMode = ImageScaleMode.Contain;
    });

    api.CreateButton(page, "Girar 90°", x: 244, y: 284, width: 100, height: 36, onClick: () =>
    {
        preview.RotationDegrees = (preview.RotationDegrees + 90f) % 360f;
    });

    api.CreateButton(page, "Ampliar", x: 354, y: 284, width: 100, height: 36, onClick: () =>
    {
        preview.SetSize(480f, 300f);
    });
});
```
