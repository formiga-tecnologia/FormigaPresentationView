# LayoutEngine

- **Finalidade:** Posicionamento Cartesiano, Alinhamento e Layout Responsivo — calcula os retângulos finais (`Bounds`) de componentes e restringe janelas internas aos limites da janela pai.
- **Namespace:** `FormigaPresentationView.APIFormiga.Layout`
- **Arquivo fonte:** `APIFormiga\Layout\LayoutEngine.cs`
- **Herança / Interfaces:** `public sealed class LayoutEngine` (herda de `object`)

---

## Visão Geral

`LayoutEngine` é o motor de cálculo geométrico do **FormigaPresentationView**. A partir do retângulo útil de um contêiner (`RectF`), de uma configuração de posicionamento e responsividade (`LayoutConfig`) e, opcionalmente, do tamanho medido do conteúdo (`SizeF?`), ele resolve as coordenadas finais `(X, Y, Width, Height)` de qualquer componente (`FormigaView`).

Ele também fornece suporte ao modo MDI (janelas internas com `Outside = false`), garantindo que uma página filha nunca extrapole a área cliente da janela pai.

Normalmente o framework instancia e gerencia o `LayoutEngine` automaticamente em `FormigaApplication.LayoutEngine` e o invoca por meio de `WindowManager.RecalculateLayout(page)`. Você também pode instanciá-lo ou reutilizá-lo diretamente ao criar componentes customizados ou realizar cálculos geométricos fora do ciclo padrão.

---

## Construtores

A classe utiliza o construtor padrão implícito sem parâmetros:

```csharp
public LayoutEngine()
```

- **Parâmetros:** Nenhum.
- **Como usar:**

```csharp
using FormigaPresentationView.APIFormiga.Layout;

var engine = new LayoutEngine();
```

---

## Propriedades e Eventos

Esta classe é *stateless* (sem estado interno) e não declara propriedades públicas nem eventos.

---

## Métodos

### CalculateBounds

```csharp
public RectF CalculateBounds(RectF containerRect, LayoutConfig config, SizeF? measuredContentSize = null)
```

- **Para que serve:**
  Calcula o retângulo final (`RectF`) de um componente dentro da área útil de seu contêiner, seguindo uma ordem determinística de precedência:
  1. Calcula a largura e altura disponíveis descontando `config.Margin` (`availW = max(0, containerRect.Width - Margin.Horizontal)` e `availH = max(0, containerRect.Height - Margin.Vertical)`).
  2. Inicia `width` e `height` com `config.Width` e `config.Height`.
  3. Se `config.AutoSize` for `true` e `measuredContentSize` tiver valor, substitui `width` e `height` pelo tamanho medido somado a `config.Padding` (`Horizontal` / `Vertical`).
  4. Se `config.WidthPercent` ou `config.HeightPercent` estiverem definidos, sobrescreve as respectivas dimensões com a fração limitada ao intervalo `[0, 1]` de `availW` / `availH`.
  5. Se `config.HorizontalAlignment == HorizontalAlignment.Stretch`, define `width = availW`. Se `config.VerticalAlignment == VerticalAlignment.Stretch`, define `height = availH`.
  6. Aplica restrições mínimas (`MinWidth`, `MinHeight`) e, quando informadas, máximas (`MaxWidth`, `MaxHeight`).
  7. Calcula os deslocamentos `offsetX` e `offsetY`: quando `XPercent`/`YPercent` estão definidos, calcula `(availW * XPercent) + X` e `(availH * YPercent) + Y`; caso contrário usa `config.X` e `config.Y`.
  8. Resolve `x` e `y` conforme `HorizontalAlignment` (`Left`, `Center`, `Right`, `Stretch`) e `VerticalAlignment` (`Top`, `Center`, `Bottom`, `Stretch`). No modo `Stretch`, a origem é fixada em `containerRect.X + Margin.Left` / `containerRect.Y + Margin.Top` (ignorando `offsetX`/`offsetY`).
  9. Garante largura e altura não negativas (`Math.Max(0f, width)` e `Math.Max(0f, height)`).

- **Parâmetros:**
  - `containerRect` (`RectF`): Retângulo da área útil do contêiner pai (página ou painel).
  - `config` (`LayoutConfig`): Configurações cartesianas, percentuais, margens, padding e alinhamentos do componente.
  - `measuredContentSize` (`SizeF?`, padrão `null`): Dimensão intrínseca medida do conteúdo (ex.: texto renderizado), utilizada apenas quando `config.AutoSize` é `true`.

- **Retorno:**
  - `RectF`: Retângulo calculado com posição e dimensões finais do componente.

- **Como usar:**

```csharp
using FormigaPresentationView.APIFormiga.Layout;

var engine = new LayoutEngine();
var container = new RectF(0f, 0f, 800f, 600f);

var config = new LayoutConfig
{
    WidthPercent = 0.5f,
    Height = 44f,
    MinWidth = 240f,
    MaxWidth = 500f,
    HorizontalAlignment = HorizontalAlignment.Center,
    VerticalAlignment = VerticalAlignment.Bottom,
    Margin = new Thickness(16f),
    Y = -10f // Deslocamento adicional para cima a partir da base
};

RectF bounds = engine.CalculateBounds(container, config);
// Resultado aproximado: X = 208, Y = 530, Width = 384, Height = 44
```

---

### ClampInsideParent

```csharp
public RectF ClampInsideParent(RectF childRect, RectF parentClientRect)
```

- **Para que serve:**
  Restringe posição e dimensões de uma janela filha interna (`FormigaPage` com `Outside = false`) para que permaneça totalmente contida dentro da área cliente da janela pai.
  - Limita a largura da janela filha a `Math.Min(childRect.Width, Math.Max(160f, parentClientRect.Width))` e a altura a `Math.Min(childRect.Height, Math.Max(80f, parentClientRect.Height))`.
  - Garante que `X` fique entre `parentClientRect.X` e `Math.Max(parentClientRect.X, parentClientRect.Right - clampedW)`, e `Y` entre `parentClientRect.Y` e `Math.Max(parentClientRect.Y, parentClientRect.Bottom - clampedH)`.

- **Parâmetros:**
  - `childRect` (`RectF`): Retângulo desejado (posição e tamanho) da janela interna filha.
  - `parentClientRect` (`RectF`): Retângulo da área cliente disponível na janela pai.

- **Retorno:**
  - `RectF`: Retângulo ajustado para permanecer contido nos limites do contêiner pai.

- **Como usar:**

```csharp
using FormigaPresentationView.APIFormiga.Layout;

var engine = new LayoutEngine();
var parentClient = new RectF(0f, 34f, 800f, 566f);
var desiredChild = new RectF(700f, 500f, 320f, 200f);

RectF safeChild = engine.ClampInsideParent(desiredChild, parentClient);
// safeChild.X será limitado a 480 (800 - 320) e safeChild.Y a 400 (600 - 200)
```

---

## Exemplo Completo

O exemplo abaixo demonstra tanto o uso integrado do `LayoutEngine` via `FormigaAPI` (com posicionamento responsivo e janelas internas) quanto o acesso direto a `api.Application.LayoutEngine` para pré-visualizar cálculos geométricos:

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Layout;

FormigaAPI.Run(api =>
{
    var mainPage = api.CreatePage("Demonstração de LayoutEngine", width: 900, height: 600);

    // Painel responsivo centralizado ocupando 70% da largura e 60% da altura da janela
    var card = api.CreatePanel(mainPage, x: 0, y: 0, width: 400, height: 300);
    card.Layout.WidthPercent = 0.70f;
    card.Layout.HeightPercent = 0.60f;
    card.Layout.MinWidth = 320f;
    card.Layout.MaxWidth = 720f;
    card.Layout.HorizontalAlignment = HorizontalAlignment.Center;
    card.Layout.VerticalAlignment = VerticalAlignment.Center;
    card.Layout.Margin = new Thickness(20f);

    // Botão alinhado à base direita da janela com margem
    var btnFechar = api.CreateButton(
        mainPage,
        text: "Fechar",
        width: 140,
        height: 40,
        horizontalAlignment: HorizontalAlignment.Right,
        verticalAlignment: VerticalAlignment.Bottom,
        onClick: () => api.StopApp());
    btnFechar.Layout.Margin = new Thickness(20f);

    // Força recálculo imediato e consulta o retângulo calculado pelo LayoutEngine
    api.Application.WindowManager.RecalculateLayout(mainPage);

    RectF preview = api.Application.LayoutEngine.CalculateBounds(
        new RectF(0, 0, mainPage.Width, mainPage.Height),
        card.Layout);
    Console.WriteLine($"Card Bounds previstos: {preview}");
});
```
