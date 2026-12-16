# LayoutTypes

- **Finalidade:** Posicionamento Cartesiano, Alinhamento e Layout Responsivo — define os tipos de valor geométricos imutáveis (`PointF`, `SizeF`, `RectF`, `Thickness`) e os enums de alinhamento (`HorizontalAlignment`, `VerticalAlignment`, `TextAlignment`) utilizados em todo o framework.
- **Namespace:** `FormigaPresentationView.APIFormiga.Layout`
- **Arquivo fonte:** `APIFormiga\Layout\LayoutTypes.cs`
- **Herança / Interfaces:** Estruturas `public readonly record struct` e enums `public enum`.

---

## Visão Geral

O arquivo `LayoutTypes.cs` fornece as primitivas geométricas leves (tipos por valor alocados na stack e imutáveis via `readonly record struct`) e as enumerações de alinhamento compartilhadas por `LayoutEngine`, `LayoutConfig`, componentes (`FormigaView`), `InputManager`, `WindowManager` e `SkiaRenderer`.

Por serem `readonly record struct`, `PointF`, `SizeF`, `RectF` e `Thickness` possuem igualdade estrutural por valor, suporte a expressões `with`, `Deconstruct` e `ToString()` legível gerados automaticamente pelo compilador C#.

---

## Tipos Auxiliares / Estruturas / Enums

### `PointF`

```csharp
public readonly record struct PointF(float X, float Y)
```

Representa um ponto 2D no plano cartesiano (coordenada horizontal `X` e vertical `Y`).

#### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `X` | `float` | Parâmetro posicional (`get; init;`) | Coordenada horizontal no plano cartesiano. |
| `Y` | `float` | Parâmetro posicional (`get; init;`) | Coordenada vertical no plano cartesiano. |
| `Zero` | `PointF` (`static`) | `new PointF(0, 0)` (`get;`) | Retorna o ponto de origem `(0, 0)`. |

---

### `SizeF`

```csharp
public readonly record struct SizeF(float Width, float Height)
```

Representa uma dimensão 2D composta por largura e altura.

#### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `Width` | `float` | Parâmetro posicional (`get; init;`) | Largura em pixels lógicos. |
| `Height` | `float` | Parâmetro posicional (`get; init;`) | Altura em pixels lógicos. |
| `Zero` | `SizeF` (`static`) | `new SizeF(0, 0)` (`get;`) | Retorna uma dimensão nula `(0, 0)`. |

---

### `RectF`

```csharp
public readonly record struct RectF(float X, float Y, float Width, float Height)
```

Representa um retângulo no plano cartesiano com origem superior esquerda `(X, Y)` e dimensões `(Width, Height)`.

#### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `X` | `float` | Parâmetro posicional (`get; init;`) | Coordenada X da borda esquerda. |
| `Y` | `float` | Parâmetro posicional (`get; init;`) | Coordenada Y da borda superior. |
| `Width` | `float` | Parâmetro posicional (`get; init;`) | Largura do retângulo. |
| `Height` | `float` | Parâmetro posicional (`get; init;`) | Altura do retângulo. |
| `Left` | `float` | `X` (`get;`) | Coordenada da borda esquerda (atalho para `X`). |
| `Top` | `float` | `Y` (`get;`) | Coordenada da borda superior (atalho para `Y`). |
| `Right` | `float` | `X + Width` (`get;`) | Coordenada da borda direita. |
| `Bottom` | `float` | `Y + Height` (`get;`) | Coordenada da borda inferior. |
| `CenterX` | `float` | `X + (Width * 0.5f)` (`get;`) | Coordenada horizontal do centro do retângulo. |
| `CenterY` | `float` | `Y + (Height * 0.5f)` (`get;`) | Coordenada vertical do centro do retângulo. |

#### Métodos de `RectF`

##### Contains

```csharp
public bool Contains(float px, float py)
public bool Contains(PointF point)
```

- **Para que serve:** Verifica se o ponto informado está dentro (ou exatamente sobre as bordas) do retângulo, testando `px >= X && px <= Right && py >= Y && py <= Bottom`. Muito utilizado em *hit-testing* de cliques e *hover*.
- **Parâmetros:**
  - Sobrecarga 1: `px` (`float`), `py` (`float`) — coordenadas X e Y do ponto.
  - Sobrecarga 2: `point` (`PointF`) — ponto 2D a testar.
- **Retorno:** `bool` — `true` se o ponto estiver contido no retângulo; caso contrário `false`.
- **Como usar:**

```csharp
var rect = new RectF(10f, 20f, 200f, 50f);
bool inside1 = rect.Contains(50f, 35f);                  // true
bool inside2 = rect.Contains(new PointF(250f, 35f));     // false
```

##### Deflate

```csharp
public RectF Deflate(Thickness thickness)
```

- **Para que serve:** Retorna um novo `RectF` reduzido internamente pelas margens/espaçamentos informados em `thickness` (por exemplo, para obter a área de conteúdo a partir do `Bounds` descontando `Padding`). Garante que largura e altura resultantes nunca fiquem menores que `0`.
- **Parâmetros:**
  - `thickness` (`Thickness`): Espessuras a subtrair das quatro bordas (`Left`, `Top`, `Right`, `Bottom`).
- **Retorno:** `RectF` — novo retângulo interno (`X + Left`, `Y + Top`, `max(0, Width - Left - Right)`, `max(0, Height - Top - Bottom)`).
- **Como usar:**

```csharp
var panelBounds = new RectF(100f, 100f, 300f, 200f);
var contentArea = panelBounds.Deflate(new Thickness(16f, 12f));
// contentArea == RectF(116, 112, 268, 176)
```

---

### `Thickness`

```csharp
public readonly record struct Thickness(float Left, float Top, float Right, float Bottom)
```

Representa margens (`Margin`) ou espaçamentos internos (`Padding`) nas quatro direções: esquerda, topo, direita e base.

#### Construtores de `Thickness`

```csharp
public Thickness(float Left, float Top, float Right, float Bottom)
public Thickness(float uniform)
public Thickness(float horizontal, float vertical)
```

- **Para que serve:**
  - Construtor primário (4 parâmetros): define individualmente `Left`, `Top`, `Right` e `Bottom`.
  - `Thickness(float uniform)`: aplica o mesmo valor às quatro bordas.
  - `Thickness(float horizontal, float vertical)`: aplica `horizontal` em `Left` e `Right`, e `vertical` em `Top` e `Bottom`.
- **Como usar:**

```csharp
var t1 = new Thickness(12f);                    // 12 em todos os lados
var t2 = new Thickness(16f, 8f);                // 16 esquerda/direita, 8 topo/base
var t3 = new Thickness(10f, 20f, 10f, 5f);      // valores individuais
```

#### Propriedades de `Thickness`

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `Left` | `float` | Parâmetro posicional (`get; init;`) | Espessura da borda esquerda. |
| `Top` | `float` | Parâmetro posicional (`get; init;`) | Espessura da borda superior. |
| `Right` | `float` | Parâmetro posicional (`get; init;`) | Espessura da borda direita. |
| `Bottom` | `float` | Parâmetro posicional (`get; init;`) | Espessura da borda inferior. |
| `Zero` | `Thickness` (`static`) | `new Thickness(0, 0, 0, 0)` (`get;`) | Retorna espaçamento zero em todas as bordas. |
| `Horizontal` | `float` | `Left + Right` (`get;`) | Soma total do espaçamento horizontal. |
| `Vertical` | `float` | `Top + Bottom` (`get;`) | Soma total do espaçamento vertical. |

---

### `HorizontalAlignment`

Enumeração que define o alinhamento horizontal de um componente dentro do seu contêiner.

| Valor | Descrição |
| :--- | :--- |
| `Left` | Posiciona a partir da borda esquerda do contêiner usando `X` (e `XPercent`, se definido). |
| `Center` | Centraliza horizontalmente no contêiner; `X` e `XPercent` atuam como deslocamento opcional. |
| `Right` | Alinha à borda direita do contêiner; `X` e `XPercent` atuam como deslocamento opcional. |
| `Stretch` | Expande o componente para ocupar toda a largura disponível respeitando `Margin` (e `MinWidth`/`MaxWidth`). |

---

### `VerticalAlignment`

Enumeração que define o alinhamento vertical de um componente dentro do seu contêiner.

| Valor | Descrição |
| :--- | :--- |
| `Top` | Posiciona a partir do topo do contêiner usando `Y` (e `YPercent`, se definido). |
| `Center` | Centraliza verticalmente no contêiner; `Y` e `YPercent` atuam como deslocamento opcional. |
| `Bottom` | Alinha à base do contêiner; `Y` e `YPercent` atuam como deslocamento opcional. |
| `Stretch` | Expande o componente para ocupar toda a altura disponível respeitando `Margin` (e `MinHeight`/`MaxHeight`). |

---

### `TextAlignment`

Enumeração que define o alinhamento interno do texto dentro de componentes textuais (como `FormigaText`, `FormigaButton`, `FormigaInput`, etc.).

| Valor | Descrição |
| :--- | :--- |
| `Left` | Alinha o texto à esquerda da área útil do componente. |
| `Center` | Centraliza o texto horizontalmente dentro do componente. |
| `Right` | Alinha o texto à direita da área útil do componente. |

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Layout;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Tipos de Layout", width: 720, height: 420);

    // Texto centralizado tanto no contêiner quanto no alinhamento interno do texto
    var titulo = api.CreateText(
        page,
        text: "Bem-vindo ao FormigaPresentationView",
        y: 28f,
        fontSize: 22f,
        textAlignment: TextAlignment.Center,
        horizontalAlignment: HorizontalAlignment.Stretch,
        verticalAlignment: VerticalAlignment.Top,
        bold: true);
    titulo.Layout.Margin = new Thickness(24f, 0f);

    // Painel central e uso de RectF.Deflate e RectF.Contains
    var panel = api.CreatePanel(
        page,
        width: 400f,
        height: 180f,
        horizontalAlignment: HorizontalAlignment.Center,
        verticalAlignment: VerticalAlignment.Center);
    panel.Layout.Padding = new Thickness(16f, 12f);

    api.Application.WindowManager.RecalculateLayout(page);

    RectF innerArea = panel.Bounds.Deflate(panel.Layout.Padding);
    PointF centerPoint = new(innerArea.CenterX, innerArea.CenterY);
    bool isInside = innerArea.Contains(centerPoint); // true

    api.CreateText(
        page,
        text: $"Centro interno: ({centerPoint.X:0}, {centerPoint.Y:0}) | Contido: {isInside}",
        y: -24f,
        textAlignment: TextAlignment.Center,
        horizontalAlignment: HorizontalAlignment.Stretch,
        verticalAlignment: VerticalAlignment.Bottom);
});
```
