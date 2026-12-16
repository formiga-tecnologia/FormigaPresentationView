# FormigaTheme

- **Finalidade:** Temas Globais, Cores e Estilização de Componentes — define o tema completo da aplicação, reunindo paleta de cores, estilo da barra de título MDI, tipografia, cantos arredondados, sombras, efeito vítreo (*glossy*), backdrop modal e duração padrão de animações.
- **Namespace:** `FormigaPresentationView.APIFormiga.ThemeManager`
- **Arquivo fonte:** `APIFormiga\ThemeManager\FormigaTheme.cs`
- **Herança / Interfaces:** `public sealed class FormigaTheme` (herda de `object`)

---

## Visão Geral

`FormigaTheme` representa a folha de estilo global de uma aplicação **FormigaPresentationView**. Todos os componentes que não possuem uma sobrescrita específica em `ViewStyle` leem suas cores, fontes, raios de borda e sombras diretamente da instância ativa em `ThemeManager.CurrentTheme`.

Você pode obter um dos três temas pré-configurados (`Light`, `Dark` ou `Glass`) por meio do método de fábrica `FormigaTheme.FromPreset(...)` ou instanciar/modificar um `FormigaTheme` manualmente para criar a identidade visual da sua aplicação.

---

## Construtores

A classe utiliza o construtor padrão implícito sem parâmetros, já inicializado com os valores do tema claro (`Light`):

```csharp
public FormigaTheme()
```

- **Parâmetros:** Nenhum.
- **Como usar:**

```csharp
using FormigaPresentationView.APIFormiga.ThemeManager;

var meuTema = new FormigaTheme
{
    Name = "Corporativo",
    AccentColor = FormigaColor.FromHex("#2563EB"),
    ControlCornerRadius = 6f
};
```

---

## Propriedades e Eventos

### Identificação e Estilo de Janela

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `Name` | `string` | `"Light"` (`get; set;`) | Nome identificador legível do tema (ex.: `"Light"`, `"Dark"`, `"Glass"`). |
| `IsDark` | `bool` | `false` (`get; set;`) | Indica se o tema é escuro; usado por componentes e renderizadores para adaptar contrastes e destaques. |
| `ChromeStyle` | `WindowChromeStyle` | `WindowChromeStyle.Minimal` (`get; set;`) | Estilo visual da barra de título e dos botões de controle das janelas internas (`Minimal` ou `Classic`). |

### Cores da Janela Principal e Superfícies

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `WindowBackgroundStart` | `FormigaColor` | `#F4F6FA` (`get; set;`) | Cor inicial (topo) do gradiente de fundo das janelas. |
| `WindowBackgroundEnd` | `FormigaColor` | `#E6EBF3` (`get; set;`) | Cor final (base) do gradiente de fundo das janelas. |
| `SurfaceColor` | `FormigaColor` | `RGBA(255, 255, 255, 232)` (`get; set;`) | Cor de fundo padrão de superfícies elevadas (painéis, cartões, menus e campos). |
| `SurfaceBorderColor` | `FormigaColor` | `RGBA(190, 200, 215, 200)` (`get; set;`) | Cor padrão das bordas de superfícies, painéis e controles. |

### Barra de Título das Janelas Internas (MDI)

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `TitleBarStart` | `FormigaColor` | `#ECEEF2` (`get; set;`) | Cor inicial do gradiente da barra de título das janelas filhas internas (`Outside = false`). |
| `TitleBarEnd` | `FormigaColor` | `#D9DCE2` (`get; set;`) | Cor final do gradiente da barra de título das janelas filhas internas. |
| `TitleBarTextColor` | `FormigaColor` | `#2C313A` (`get; set;`) | Cor do título exibido na barra de título das janelas internas. |
| `TitleBarHeight` | `float` | `34f` (`get; set;`) | Altura em pixels lógicos da barra de título das janelas internas (usada também no cálculo da área cliente e *hit-test*). |

### Cores de Texto e Destaque

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `TextColor` | `FormigaColor` | `#1D222B` (`get; set;`) | Cor principal de textos e rótulos. |
| `MutedTextColor` | `FormigaColor` | `#5C6678` (`get; set;`) | Cor secundária para textos auxiliares, subtítulos e *placeholders*. |
| `AccentColor` | `FormigaColor` | `#0A84FF` (`get; set;`) | Cor de destaque/ênfase da aplicação (seleções, links, indicadores ativos). |
| `FocusRingColor` | `FormigaColor` | `RGBA(10, 132, 255, 160)` (`get; set;`) | Cor do anel de foco desenhado ao redor do componente focado. |

### Estilo Padrão de Botões

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `ButtonBackgroundStart` | `FormigaColor` | `#2A92FF` (`get; set;`) | Cor inicial (topo) do gradiente de fundo de botões. |
| `ButtonBackgroundEnd` | `FormigaColor` | `#006CE0` (`get; set;`) | Cor final (base) do gradiente de fundo de botões. |
| `ButtonHoverColor` | `FormigaColor` | `#45A2FF` (`get; set;`) | Cor aplicada ao botão quando o ponteiro está sobre ele (`IsHovered`). |
| `ButtonPressedColor` | `FormigaColor` | `#0055B8` (`get; set;`) | Cor aplicada ao botão enquanto está pressionado (`IsPressed`). |
| `ButtonTextColor` | `FormigaColor` | `FormigaColor.White` (`get; set;`) | Cor do texto exibido nos botões. |
| `ButtonBorderColor` | `FormigaColor` | `RGBA(0, 90, 195, 220)` (`get; set;`) | Cor da borda dos botões. |

### Efeitos Visuais, Sombras e Tipografia

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `WindowCornerRadius` | `float` | `12f` (`get; set;`) | Raio de arredondamento dos cantos de janelas internas e overlays. |
| `ControlCornerRadius` | `float` | `8f` (`get; set;`) | Raio de arredondamento padrão dos controles (botões, inputs, painéis). |
| `EnableGlossyHighlight` | `bool` | `true` (`get; set;`) | Ativa o reflexo superior brilhante (*glossy*) em botões, barras e janelas. |
| `AnimationDurationSeconds` | `float` | `0.22f` (`get; set;`) | Duração padrão (em segundos) para transições visuais gerenciadas pelo `AnimationEngine`. |
| `ModalBackdropColor` | `FormigaColor` | `RGBA(15, 23, 42, 65)` (`get; set;`) | Cor do fundo escurecido/translúcido exibido atrás de janelas ou sobreposições modais. |
| `WindowShadow` | `ShadowStyle` | `OffsetX = 0f, OffsetY = 12f, BlurRadius = 26f, Color = RGBA(0, 0, 0, 85)` (`get; set;`) | Configuração de sombra projetada para janelas internas e painéis flutuantes. |
| `ControlShadow` | `ShadowStyle` | `OffsetX = 0f, OffsetY = 3f, BlurRadius = 8f, Color = RGBA(0, 0, 0, 45)` (`get; set;`) | Configuração de sombra suave projetada por controles individuais. |
| `Typography` | `TypographyStyle` | `new TypographyStyle()` (`get; set;`) | Configurações tipográficas globais (família da fonte e tamanhos de corpo, títulos e barras). |

Esta classe não possui eventos.

---

## Métodos

### FromPreset

```csharp
public static FormigaTheme FromPreset(ThemePreset preset, string? defaultFontFamily = null)
```

- **Para que serve:**
  Cria uma instância pré-configurada de `FormigaTheme` com base em um dos presets nativos do framework:
  - `ThemePreset.Light` (e qualquer valor padrão): tema claro minimalista (`ChromeStyle = Minimal`, `IsDark = false`, `EnableGlossyHighlight = true`).
  - `ThemePreset.Dark`: tema escuro moderno (`ChromeStyle = Minimal`, `IsDark = true`, `EnableGlossyHighlight = false`, fundo `#2B2D31` → `#1E1F23`, texto `#F2F4F8`, sombras mais densas).
  - `ThemePreset.Glass`: tema vítreo translúcido (`ChromeStyle = Classic`, `IsDark = false`, `TitleBarHeight = 32f`, `WindowCornerRadius = 9f`, `ControlCornerRadius = 5f`, `EnableGlossyHighlight = true`, tons azulados translúcidos).

- **Parâmetros:**
  - `preset` (`ThemePreset`): Preset visual desejado (`Light`, `Dark` ou `Glass`).
  - `defaultFontFamily` (`string?`, padrão `null`): Família tipográfica aplicada em `Typography.FontFamily`. Se for nula, vazia ou apenas espaços, utiliza `"Segoe UI"`.

- **Retorno:**
  - `FormigaTheme`: Nova instância de tema pronta para aplicação no `ThemeManager` ou customização adicional.

- **Como usar:**

```csharp
using FormigaPresentationView.APIFormiga.ThemeManager;

// Cria o preset Glass usando a fonte padrão da plataforma atual
FormigaTheme glass = FormigaTheme.FromPreset(ThemePreset.Glass, "Segoe UI");
api.ThemeApp(glass);
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    // Parte do preset Dark e personaliza cores, tipografia e raios de borda
    FormigaTheme temaPersonalizado = FormigaTheme.FromPreset(
        ThemePreset.Dark,
        api.Application.Platform.DefaultFontFamily);

    temaPersonalizado.Name = "Emerald Dark";
    temaPersonalizado.WindowBackgroundStart = FormigaColor.FromHex("#111827");
    temaPersonalizado.WindowBackgroundEnd = FormigaColor.FromHex("#0B1120");
    temaPersonalizado.AccentColor = FormigaColor.FromHex("#10B981");
    temaPersonalizado.FocusRingColor = FormigaColor.FromHex("#10B981").WithAlpha(180);
    temaPersonalizado.ButtonBackgroundStart = FormigaColor.FromHex("#10B981");
    temaPersonalizado.ButtonBackgroundEnd = FormigaColor.FromHex("#059669");
    temaPersonalizado.ButtonHoverColor = FormigaColor.FromHex("#34D399");
    temaPersonalizado.ButtonPressedColor = FormigaColor.FromHex("#047857");
    temaPersonalizado.ControlCornerRadius = 10f;
    temaPersonalizado.AnimationDurationSeconds = 0.18f;
    temaPersonalizado.Typography.BodyFontSize = 15f;

    api.ThemeApp(temaPersonalizado);

    var page = api.CreatePage("Tema Customizado", width: 640, height: 360);
    api.CreateText(page, $"Tema ativo: {temaPersonalizado.Name}", x: 24, y: 24, fontSize: 20f, bold: true);
    api.CreateButton(page, "Confirmar", x: 24, y: 84, width: 160, height: 42);
});
```
