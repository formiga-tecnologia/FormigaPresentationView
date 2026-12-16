# LayoutConfig

- **Finalidade:** Posicionamento Cartesiano, Alinhamento e Layout Responsivo — encapsula todas as regras de posição, tamanho, limites, margens, espaçamento interno e alinhamento de um componente.
- **Namespace:** `FormigaPresentationView.APIFormiga.Layout`
- **Arquivo fonte:** `APIFormiga\Layout\LayoutConfig.cs`
- **Herança / Interfaces:** `public sealed class LayoutConfig` (herda de `object`)

---

## Visão Geral

`LayoutConfig` concentra todas as configurações de layout de um `FormigaView` (acessível via propriedade `view.Layout`). Ele combina três paradigmas de layout que podem ser usados separadamente ou em conjunto:

1. **Posicionamento cartesiano absoluto:** `X`, `Y`, `Width` e `Height` em pixels lógicos.
2. **Posicionamento e dimensionamento responsivo (percentual):** `XPercent`, `YPercent`, `WidthPercent` e `HeightPercent` (fração da área útil do contêiner), combinados com `MinWidth`, `MinHeight`, `MaxWidth` e `MaxHeight`.
3. **Alinhamento e espaçamento:** `HorizontalAlignment`, `VerticalAlignment`, `Margin`, `Padding` e `AutoSize`.

Todas as propriedades dessa classe são interpretadas pelo `LayoutEngine.CalculateBounds(...)`.

---

## Construtores

A classe utiliza o construtor padrão implícito sem parâmetros:

```csharp
public LayoutConfig()
```

- **Parâmetros:** Nenhum.
- **Como usar:**

```csharp
using FormigaPresentationView.APIFormiga.Layout;

var config = new LayoutConfig
{
    X = 24f,
    Y = 16f,
    Width = 220f,
    Height = 42f,
    HorizontalAlignment = HorizontalAlignment.Left,
    VerticalAlignment = VerticalAlignment.Top
};
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `X` | `float` | `0f` (`get; set;`) | Posição horizontal `X` no plano cartesiano (em pixels lógicos). Quando combinado com alinhamentos (`Center`, `Right`) ou `XPercent`, atua como deslocamento adicional. Ignorado quando `HorizontalAlignment == HorizontalAlignment.Stretch`. |
| `Y` | `float` | `0f` (`get; set;`) | Posição vertical `Y` no plano cartesiano (em pixels lógicos). Quando combinado com alinhamentos (`Center`, `Bottom`) ou `YPercent`, atua como deslocamento adicional. Ignorado quando `VerticalAlignment == VerticalAlignment.Stretch`. |
| `XPercent` | `float?` | `null` (`get; set;`) | Posição horizontal relativa à largura útil do contêiner (ex.: `0.5f` = 50% da largura disponível). Quando definida, é somada a `X`. |
| `YPercent` | `float?` | `null` (`get; set;`) | Posição vertical relativa à altura útil do contêiner (ex.: `0.25f` = 25% da altura disponível). Quando definida, é somada a `Y`. |
| `Width` | `float` | `120f` (`get; set;`) | Largura desejada do componente em pixels lógicos. Pode ser sobrescrita por `AutoSize`, `WidthPercent` ou `HorizontalAlignment.Stretch`. |
| `Height` | `float` | `36f` (`get; set;`) | Altura desejada do componente em pixels lógicos. Pode ser sobrescrita por `AutoSize`, `HeightPercent` ou `VerticalAlignment.Stretch`. |
| `WidthPercent` | `float?` | `null` (`get; set;`) | Largura relativa à largura útil do contêiner no intervalo `0f..1f` (limitada via `Math.Clamp`). Ativa redimensionamento horizontal responsivo. |
| `HeightPercent` | `float?` | `null` (`get; set;`) | Altura relativa à altura útil do contêiner no intervalo `0f..1f` (limitada via `Math.Clamp`). Ativa redimensionamento vertical responsivo. |
| `MinWidth` | `float` | `0f` (`get; set;`) | Largura mínima garantida ao componente após cálculo de tamanho responsivo ou `Stretch`. |
| `MinHeight` | `float` | `0f` (`get; set;`) | Altura mínima garantida ao componente após cálculo de tamanho responsivo ou `Stretch`. |
| `MaxWidth` | `float?` | `null` (`get; set;`) | Largura máxima permitida ao componente (`null` = sem limite superior). |
| `MaxHeight` | `float?` | `null` (`get; set;`) | Altura máxima permitida ao componente (`null` = sem limite superior). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` (`get; set;`) | Alinhamento horizontal dentro do contêiner (`Left`, `Center`, `Right` ou `Stretch`). |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` (`get; set;`) | Alinhamento vertical dentro do contêiner (`Top`, `Center`, `Bottom` ou `Stretch`). |
| `Margin` | `Thickness` | `Thickness.Zero` (`get; set;`) | Margem externa ao redor do componente. Reduz a área útil disponível para posicionamento, percentuais e `Stretch`. |
| `Padding` | `Thickness` | `new Thickness(12f, 8f)` (`get; set;`) | Espaçamento interno entre as bordas do componente e seu conteúdo (somado automaticamente ao tamanho medido quando `AutoSize = true`). |
| `AutoSize` | `bool` | `false` (`get; set;`) | Quando `true` e o `LayoutEngine` recebe um `measuredContentSize`, ajusta `Width` e `Height` ao tamanho do conteúdo mais `Padding`. |

Esta classe não possui eventos.

---

## Métodos

`LayoutConfig` é uma classe de modelo/configuração e não define métodos públicos adicionais além dos herdados de `object`.

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Layout;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo LayoutConfig", width: 960, height: 600);

    // 1. Cabeçalho que se estica por toda a largura com margem de 16px
    var header = api.CreatePanel(page, x: 0, y: 0, width: 100, height: 64);
    header.Layout.HorizontalAlignment = HorizontalAlignment.Stretch;
    header.Layout.VerticalAlignment = VerticalAlignment.Top;
    header.Layout.Margin = new Thickness(16f, 16f, 16f, 0f);
    header.Layout.Padding = new Thickness(16f, 10f);

    api.CreateText(page, "Painel Responsivo", fontSize: 20f, bold: true)
        .Layout.Margin = new Thickness(32f, 28f, 0f, 0f);

    // 2. Cartão centralizado com largura responsiva entre 300px e 640px
    var contentPanel = api.CreatePanel(page);
    contentPanel.Layout.WidthPercent = 0.65f;
    contentPanel.Layout.HeightPercent = 0.55f;
    contentPanel.Layout.MinWidth = 300f;
    contentPanel.Layout.MaxWidth = 640f;
    contentPanel.Layout.MinHeight = 200f;
    contentPanel.Layout.HorizontalAlignment = HorizontalAlignment.Center;
    contentPanel.Layout.VerticalAlignment = VerticalAlignment.Center;
    contentPanel.Layout.Y = 24f; // Desloca 24px abaixo do centro

    // 3. Botão posicionado proporcionalmente em 80% da largura e alinhado à base
    var actionBtn = api.CreateButton(page, "Confirmar", width: 160, height: 42);
    actionBtn.Layout.XPercent = 0.80f;
    actionBtn.Layout.X = -80f; // Centraliza o botão de 160px no ponto de 80%
    actionBtn.Layout.VerticalAlignment = VerticalAlignment.Bottom;
    actionBtn.Layout.Margin = new Thickness(0f, 0f, 0f, 24f);

    api.UpdateView();
});
```
