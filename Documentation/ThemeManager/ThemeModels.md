# ThemeModels

- **Finalidade:** Temas Globais, Cores e Estilização de Componentes — reúne os modelos fundamentais de cor, estilo de barra de título, presets de tema, sombras, tipografia e sobrescrita de estilo por componente (`FormigaColor`, `WindowChromeStyle`, `ThemePreset`, `ShadowStyle`, `TypographyStyle`, `ViewStyle`).
- **Namespace:** `FormigaPresentationView.APIFormiga.ThemeManager`
- **Arquivo fonte:** `APIFormiga\ThemeManager\ThemeModels.cs`
- **Herança / Interfaces:** `public readonly record struct FormigaColor`, `public enum WindowChromeStyle`, `public enum ThemePreset`, `public sealed class ShadowStyle`, `public sealed class TypographyStyle`, `public sealed class ViewStyle`.

---

## Visão Geral

`ThemeModels.cs` contém todos os blocos de construção usados pelo `FormigaTheme`, pelo `ThemeManager` e pelos componentes visuais do **FormigaPresentationView** para definir cores multiplataforma (com conversão direta para SkiaSharp), sombras projetadas, tipografia e estilos individuais (`ViewStyle`).

---

## Tipos Auxiliares / Estruturas / Enums

### `FormigaColor`

```csharp
public readonly record struct FormigaColor(byte R, byte G, byte B, byte A = 255)
```

Estrutura imutável de cor RGBA multiplataforma (canais de 0 a 255) com utilitários de conversão para `SKColor`, parsing hexadecimal e interpolação linear.

#### Propriedades de `FormigaColor`

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `R` | `byte` | Parâmetro posicional (`get; init;`) | Componente vermelho (0–255). |
| `G` | `byte` | Parâmetro posicional (`get; init;`) | Componente verde (0–255). |
| `B` | `byte` | Parâmetro posicional (`get; init;`) | Componente azul (0–255). |
| `A` | `byte` | `255` (`get; init;`) | Canal alfa / opacidade (0 = totalmente transparente, 255 = totalmente opaco). |
| `Transparent` | `FormigaColor` (`static`) | `new(0, 0, 0, 0)` (`get;`) | Cor completamente transparente. |
| `White` | `FormigaColor` (`static`) | `new(255, 255, 255, 255)` (`get;`) | Branco opaco (`#FFFFFF`). |
| `Black` | `FormigaColor` (`static`) | `new(0, 0, 0, 255)` (`get;`) | Preto opaco (`#000000`). |

#### Métodos de `FormigaColor`

##### ToSKColor

```csharp
public SKColor ToSKColor()
```

- **Para que serve:** Converte a cor `FormigaColor` diretamente para `SkiaSharp.SKColor(R, G, B, A)` para renderização no SkiaSharp.
- **Parâmetros:** Nenhum.
- **Retorno:** `SKColor`.
- **Como usar:**

```csharp
var cor = FormigaColor.FromHex("#0A84FF");
SkiaSharp.SKColor skColor = cor.ToSKColor();
```

##### WithAlpha

```csharp
public FormigaColor WithAlpha(byte alpha)
```

- **Para que serve:** Retorna uma nova instância de `FormigaColor` preservando `R`, `G` e `B`, mas substituindo o canal alfa pelo valor especificado.
- **Parâmetros:**
  - `alpha` (`byte`): Novo valor de transparência (`0` a `255`).
- **Retorno:** `FormigaColor`.
- **Como usar:**

```csharp
var destaqueSuave = FormigaColor.FromHex("#0A84FF").WithAlpha(120);
```

##### FromHex

```csharp
public static FormigaColor FromHex(string hex)
```

- **Para que serve:** Converte uma string hexadecimal nos formatos `#RRGGBB`, `RRGGBB` (alfa = 255), `#AARRGGBB` ou `AARRGGBB` em um `FormigaColor`. Remove espaços extras e `#` inicial automaticamente. Lança `ArgumentException` caso o formato não possua 6 ou 8 dígitos hexadecimais.
- **Parâmetros:**
  - `hex` (`string`): Código hexadecimal da cor (ex.: `"#2A92FF"` ou `"#802A92FF"`).
- **Retorno:** `FormigaColor`.
- **Como usar:**

```csharp
var azulSolido = FormigaColor.FromHex("#2A92FF");
var azulTranslucido = FormigaColor.FromHex("#802A92FF"); // Alpha = 0x80 (128)
```

##### Lerp

```csharp
public static FormigaColor Lerp(FormigaColor from, FormigaColor to, float t)
```

- **Para que serve:** Realiza interpolação linear canal a canal (`R`, `G`, `B`, `A`) entre duas cores. O fator `t` é limitado automaticamente ao intervalo `[0f, 1f]`. Muito usado em animações de *hover*, foco e transições de cor.
- **Parâmetros:**
  - `from` (`FormigaColor`): Cor inicial (`t = 0`).
  - `to` (`FormigaColor`): Cor final (`t = 1`).
  - `t` (`float`): Progresso da interpolação (`0f` a `1f`).
- **Retorno:** `FormigaColor` interpolada.
- **Como usar:**

```csharp
var meioTermo = FormigaColor.Lerp(
    FormigaColor.FromHex("#2A92FF"),
    FormigaColor.FromHex("#10B981"),
    0.5f);
```

---

### `WindowChromeStyle`

Enumeração que define o estilo visual da barra de título e dos botões de controle das janelas internas (`Outside = false`).

| Valor | Descrição |
| :--- | :--- |
| `Minimal` | Estilo minimalista: controles circulares posicionados à esquerda e título centralizado. |
| `Classic` | Estilo clássico vítreo: reflexo brilhante na barra e controles retangulares alinhados à direita. |

---

### `ThemePreset`

Enumeração dos temas integrados prontos para uso com `FormigaTheme.FromPreset(...)` e `FormigaAPI.ThemeApp(ThemePreset)`.

| Valor | Descrição |
| :--- | :--- |
| `Light` | Tema claro moderno com superfície limpa. |
| `Dark` | Tema escuro moderno de alto contraste suave. |
| `Glass` | Tema vítreo translúcido com brilho suave e chrome clássico. |

---

### `ShadowStyle`

```csharp
public sealed class ShadowStyle
```

Configuração de sombra projetada utilizada em `FormigaTheme.WindowShadow`, `FormigaTheme.ControlShadow` e `ViewStyle.Shadow`.

#### Propriedades de `ShadowStyle`

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `OffsetX` | `float` | `0f` (`get; set;`) | Deslocamento horizontal da sombra em pixels lógicos. |
| `OffsetY` | `float` | `8f` (`get; set;`) | Deslocamento vertical da sombra em pixels lógicos. |
| `BlurRadius` | `float` | `18f` (`get; set;`) | Raio de desfoque (suavização) da sombra. |
| `Color` | `FormigaColor` | `new FormigaColor(0, 0, 0, 75)` (`get; set;`) | Cor e opacidade da sombra projetada. |

---

### `TypographyStyle`

```csharp
public sealed class TypographyStyle
```

Configuração tipográfica global de um `FormigaTheme`.

#### Propriedades de `TypographyStyle`

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `FontFamily` | `string` | `"Segoe UI"` (`get; set;`) | Nome da família tipográfica utilizada como fonte padrão. |
| `BodyFontSize` | `float` | `15f` (`get; set;`) | Tamanho padrão da fonte para textos de corpo e controles. |
| `TitleFontSize` | `float` | `24f` (`get; set;`) | Tamanho padrão da fonte para títulos principais. |
| `WindowTitleFontSize` | `float` | `13.5f` (`get; set;`) | Tamanho da fonte para títulos nas barras de janelas internas. |
| `Bold` | `bool` | `false` (`get; set;`) | Indica se o estilo tipográfico padrão é em negrito. |

---

### `ViewStyle`

```csharp
public sealed class ViewStyle
```

Modelo de sobrescrita visual por componente ou janela (usado com `ThemeManager.ApplyViewStyle` / `FormigaAPI.ThemeView`). Todas as propriedades são anuláveis (`nullable`): qualquer propriedade deixada como `null` herda automaticamente do tema global (`FormigaTheme`).

#### Propriedades de `ViewStyle`

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `BackgroundColor` | `FormigaColor?` | `null` (`get; set;`) | Cor de fundo (ou cor inicial do gradiente) do componente. |
| `BackgroundGradientEnd` | `FormigaColor?` | `null` (`get; set;`) | Cor final do gradiente de fundo do componente. |
| `HoverBackgroundColor` | `FormigaColor?` | `null` (`get; set;`) | Cor de fundo quando o ponteiro está sobre o componente. |
| `PressedBackgroundColor` | `FormigaColor?` | `null` (`get; set;`) | Cor de fundo enquanto o componente está pressionado. |
| `ForegroundColor` | `FormigaColor?` | `null` (`get; set;`) | Cor de texto / primeiro plano do componente. |
| `BorderColor` | `FormigaColor?` | `null` (`get; set;`) | Cor da borda do componente. |
| `FocusRingColor` | `FormigaColor?` | `null` (`get; set;`) | Cor do anel de destaque quando o componente recebe foco. |
| `BorderWidth` | `float?` | `null` (`get; set;`) | Espessura da borda em pixels lógicos. |
| `CornerRadius` | `float?` | `null` (`get; set;`) | Raio de arredondamento dos cantos do componente. |
| `Opacity` | `float?` | `null` (`get; set;`) | Opacidade sobrescrita do componente (`0f` a `1f`). |
| `FontSize` | `float?` | `null` (`get; set;`) | Tamanho de fonte específico para o componente. |
| `FontFamily` | `string?` | `null` (`get; set;`) | Família tipográfica específica para o componente. |
| `FontBold` | `bool?` | `null` (`get; set;`) | Define se o texto do componente deve ser renderizado em negrito. |
| `Shadow` | `ShadowStyle?` | `null` (`get; set;`) | Configuração personalizada de sombra projetada do componente. |
| `GlossyHighlight` | `bool?` | `null` (`get; set;`) | Habilita ou desabilita o reflexo brilhante superior especificamente neste componente. |

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Estilização com ThemeModels", width: 620, height: 320);

    // Criando cores com FromHex, WithAlpha e Lerp
    FormigaColor baseColor = FormigaColor.FromHex("#EF4444");
    FormigaColor darkColor = FormigaColor.FromHex("#B91C1C");
    FormigaColor hoverColor = FormigaColor.Lerp(baseColor, FormigaColor.White, 0.18f);

    var btnExcluir = api.CreateButton(page, "Excluir Registro", x: 32, y: 40, width: 200, height: 46);

    // Sobrescrevendo apenas as propriedades desejadas via ViewStyle
    api.ThemeView(btnExcluir, new ViewStyle
    {
        BackgroundColor = baseColor,
        BackgroundGradientEnd = darkColor,
        HoverBackgroundColor = hoverColor,
        PressedBackgroundColor = FormigaColor.FromHex("#991B1B"),
        ForegroundColor = FormigaColor.White,
        BorderColor = darkColor.WithAlpha(220),
        BorderWidth = 1.5f,
        CornerRadius = 10f,
        FontSize = 15f,
        FontBold = true,
        GlossyHighlight = true,
        Shadow = new ShadowStyle
        {
            OffsetX = 0f,
            OffsetY = 6f,
            BlurRadius = 14f,
            Color = baseColor.WithAlpha(95)
        }
    });
});
```
