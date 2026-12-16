# ThemeManager

- **Finalidade:** Temas Globais, Cores e Estilização de Componentes — gerencia o tema ativo global da aplicação (`ThemeApp`) e as sobrescritas de estilo individuais por componente (`ThemeView`), notificando automaticamente a interface sobre mudanças em tempo de execução.
- **Namespace:** `FormigaPresentationView.APIFormiga.ThemeManager`
- **Arquivo fonte:** `APIFormiga\ThemeManager\ThemeManager.cs`
- **Herança / Interfaces:** `public sealed class ThemeManager` (herda de `object`)

---

## Visão Geral

`ThemeManager` centraliza a aparência visual de toda a aplicação no **FormigaPresentationView**. Ele trabalha em dois níveis complementares:

1. **Tema Global (`CurrentTheme` / `ThemeApp`):** define a paleta padrão de cores, tipografia, sombras, cantos arredondados, transparências e barra de título para todas as janelas e componentes.
2. **Estilo Individual (`ViewStyle` / `ThemeView`):** permite sobrescrever propriedades visuais específicas de um único componente (`FormigaView`), mantendo todas as propriedades nulas herdadas automaticamente do tema global.

Sempre que o tema global ou o estilo de uma view é alterado, o evento `ThemeChanged` é disparado — o que faz `FormigaApplication` invalidar e redesenhar automaticamente todas as janelas abertas. O `ThemeManager` também é limpo automaticamente quando componentes são descartados (`RemoveStyle`).

---

## Construtores

```csharp
public ThemeManager(FormigaTheme? initialTheme = null)
```

- **Parâmetros:**
  - `initialTheme` (`FormigaTheme?`, padrão `null`): Tema inicial a ser carregado. Quando `null`, aplica automaticamente `FormigaTheme.FromPreset(ThemePreset.Light)`.
- **Explicação:** Inicializa o gerenciador com o tema informado ou com o preset claro padrão.
- **Como usar:**

```csharp
using FormigaPresentationView.APIFormiga.ThemeManager;

// Inicialização com tema padrão (Light)
var defaultManager = new ThemeManager();

// Inicialização já em modo escuro
var darkManager = new ThemeManager(FormigaTheme.FromPreset(ThemePreset.Dark));
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `CurrentTheme` | `FormigaTheme` | `FormigaTheme.FromPreset(ThemePreset.Light)` (`get; private set;`) | Tema ativo global da aplicação utilizado pelo renderizador e pelos componentes sem estilo customizado. |
| `RegisteredViewStyleCount` | `int` | `0` (`get;`) | Quantidade atual de estilos individuais (`ViewStyle`) registrados no dicionário interno do gerenciador. |
| `ThemeChanged` | `event Action?` | `null` (`event`) | Disparado sempre que o tema global (`ApplyAppTheme`) ou o estilo individual de um componente (`ApplyViewStyle`) é alterado, permitindo re-renderização imediata. |

---

## Métodos

### ApplyAppTheme

```csharp
public void ApplyAppTheme(FormigaTheme theme)
public void ApplyAppTheme(ThemePreset preset, string? defaultFontFamily = null)
```

- **Para que serve:**
  Define o tema global ativo da aplicação (`CurrentTheme`) e dispara `ThemeChanged` para atualizar todas as janelas e componentes em tempo real.
  - A sobrecarga com `FormigaTheme` valida `theme` contra `null` (lançando `ArgumentNullException` se nulo), substitui `CurrentTheme` e invoca `ThemeChanged`.
  - A sobrecarga com `ThemePreset` cria o tema pronto via `FormigaTheme.FromPreset(preset, defaultFontFamily)` e delega para `ApplyAppTheme(FormigaTheme)`.

- **Parâmetros:**
  - Sobrecarga 1:
    - `theme` (`FormigaTheme`): Instância completa do tema personalizado ou pré-configurado.
  - Sobrecarga 2:
    - `preset` (`ThemePreset`): Tema integrado (`Light`, `Dark` ou `Glass`).
    - `defaultFontFamily` (`string?`, padrão `null`): Família tipográfica padrão (ex.: `"Segoe UI"`, `"Inter"`, `"SF Pro"`). Se nulo ou vazio, `FromPreset` utiliza `"Segoe UI"`.

- **Retorno:** `void`.

- **Como usar:**

```csharp
// Via FormigaAPI (recomendado)
api.ThemeApp(ThemePreset.Dark);

// Ou diretamente via ThemeManager com tema customizado
var customTheme = FormigaTheme.FromPreset(ThemePreset.Light, "Inter");
customTheme.AccentColor = FormigaColor.FromHex("#7C3AED");
api.Application.ThemeManager.ApplyAppTheme(customTheme);
```

---

### ApplyViewStyle

```csharp
public void ApplyViewStyle(FormigaView view, ViewStyle style)
```

- **Para que serve:**
  Associa um `ViewStyle` personalizado a um componente específico (`ThemeView`). Armazena o estilo no dicionário interno indexado por `view.Id`, atribui `view.Style = style`, chama `view.Invalidate()` para marcar o componente para redesenho e dispara `ThemeChanged`.
  Lança `ArgumentNullException` se `view` ou `style` forem nulos.

- **Parâmetros:**
  - `view` (`FormigaView`): Componente alvo que receberá a sobrescrita de estilo.
  - `style` (`ViewStyle`): Estilo personalizado cujas propriedades não nulas sobrescreverão o tema global.

- **Retorno:** `void`.

- **Como usar:**

```csharp
var style = new ViewStyle
{
    BackgroundColor = FormigaColor.FromHex("#10B981"),
    HoverBackgroundColor = FormigaColor.FromHex("#34D399"),
    ForegroundColor = FormigaColor.White,
    CornerRadius = 12f
};

// Via FormigaAPI
api.ThemeView(btnSalvar, style);

// Ou diretamente no ThemeManager
api.Application.ThemeManager.ApplyViewStyle(btnSalvar, style);
```

---

### GetViewStyle

```csharp
public ViewStyle? GetViewStyle(FormigaView view)
```

- **Para que serve:**
  Recupera o estilo personalizado (`ViewStyle`) associado a um componente, caso exista. Primeiro verifica `view.Style`; se nulo, consulta o dicionário interno `_viewStyles` pelo `view.Id`.

- **Parâmetros:**
  - `view` (`FormigaView`): Componente cujo estilo será consultado.

- **Retorno:**
  - `ViewStyle?`: O estilo customizado registrado para a view, ou `null` caso o componente utilize apenas o tema global.

- **Como usar:**

```csharp
ViewStyle? existing = api.Application.ThemeManager.GetViewStyle(btnSalvar);
if (existing is not null)
{
    Console.WriteLine($"CornerRadius personalizado: {existing.CornerRadius}");
}
```

---

### RemoveStyle

```csharp
public void RemoveStyle(Guid viewId)
```

- **Para que serve:**
  Remove do dicionário interno a entrada de estilo associada a um componente já descartado, evitando retenção de memória. É chamado automaticamente pelo `WindowManager` e pelo ciclo de vida ao excluir views/páginas.

- **Parâmetros:**
  - `viewId` (`Guid`): Identificador único (`FormigaView.Id`) do componente removido.

- **Retorno:** `void`.

- **Como usar:**

```csharp
Guid viewId = btnTemporario.Id;
api.DeleteView(btnTemporario);
api.Application.ThemeManager.RemoveStyle(viewId);
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Alternador de Temas", width: 640, height: 360);

    // Assinando notificação de mudança de tema
    api.Application.ThemeManager.ThemeChanged += () =>
    {
        Console.WriteLine($"Tema ativo agora: {api.Application.ThemeManager.CurrentTheme.Name}");
    };

    api.CreateText(
        page,
        "Escolha o tema global da aplicação:",
        x: 24, y: 24, fontSize: 18f, bold: true);

    // Botões para alternar presets globais em tempo real
    api.CreateButton(page, "Tema Light", x: 24, y: 80, width: 150, height: 40,
        onClick: () => api.ThemeApp(ThemePreset.Light));

    api.CreateButton(page, "Tema Dark", x: 190, y: 80, width: 150, height: 40,
        onClick: () => api.ThemeApp(ThemePreset.Dark));

    api.CreateButton(page, "Tema Glass", x: 356, y: 80, width: 150, height: 40,
        onClick: () => api.ThemeApp(ThemePreset.Glass));

    // Botão com estilo individual (sobrescreve o tema global via ThemeView)
    var btnDestaque = api.CreateButton(
        page,
        "Ação Personalizada",
        x: 24, y: 160, width: 220, height: 46,
        onClick: () =>
        {
            var custom = FormigaTheme.FromPreset(ThemePreset.Dark, api.Application.Platform.DefaultFontFamily);
            custom.Name = "Roxo Noturno";
            custom.AccentColor = FormigaColor.FromHex("#8B5CF6");
            api.ThemeApp(custom);
        });

    api.ThemeView(btnDestaque, new ViewStyle
    {
        BackgroundColor = FormigaColor.FromHex("#7C3AED"),
        BackgroundGradientEnd = FormigaColor.FromHex("#5B21B6"),
        HoverBackgroundColor = FormigaColor.FromHex("#8B5CF6"),
        PressedBackgroundColor = FormigaColor.FromHex("#4C1D95"),
        ForegroundColor = FormigaColor.White,
        CornerRadius = 10f,
        FontBold = true
    });
});
```
