# FormigaToast

- **Finalidade:** Notificação flutuante temporizada (toast) exibida sobre uma janela com severidade visual (`Info`, `Success`, `Warning`, `Error`), barra de progresso regressiva, animação suave de entrada/saída em opacidade e descarte por clique.
- **Namespace:** `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte:** `APIFormiga/Components/FormigaToast.cs`
- **Herança / Interfaces:** `FormigaToast` (`public sealed class`, não herda de `FormigaView`)

---

## Visão Geral

`FormigaToast` representa uma notificação não bloqueante exibida na camada superior de uma `FormigaPage` por `DurationSeconds` segundos. Seu ciclo de vida animado é dividido em três fases conduzidas pelo loop principal via `Advance(dt)`:

1. **Entrada (`FadeInDurationSeconds`):** A opacidade (`CurrentOpacity`) sobe de `0` até `1` e `SlideOffsetY` desliza suavemente de `-10f` até `0f`.
2. **Permanência (`DurationSeconds`):** O toast permanece totalmente visível enquanto `RemainingRatio` diminui de `1.0` até `0.0` (alimentando a barra de tempo opcional `ShowTimerBar`).
3. **Saída (`FadeOutDurationSeconds`):** A opacidade decai usando uma curva suavizada (*smoothstep*) até `0`, `SlideOffsetY` sobe levemente até `-8f`, `IsExpired` se torna `true` e o evento `OnClosed` é invocado uma única vez.

O método `Dismiss()` permite iniciar imediatamente a fase de saída em opacidade suave (por exemplo, ao clicar no toast ou no botão `×`).

---

## Tipos Auxiliares, Opções e Enums

### Enum `ToastType`

Define a severidade visual e o estilo cromático padrão do toast.

| Valor | Descrição |
| --- | --- |
| `Info` | Notificação informativa padrão. |
| `Success` | Feedback de operação concluída com sucesso. |
| `Warning` | Alerta ou atenção. |
| `Error` | Indicação de erro ou falha. |

### Enum `ToastPosition`

Define a ancoragem na janela onde os toasts são empilhados e exibidos.

| Valor | Descrição |
| --- | --- |
| `TopRight` | Canto superior direito (padrão). |
| `TopLeft` | Canto superior esquerdo. |
| `TopCenter` | Topo centralizado. |
| `BottomRight` | Canto inferior direito. |
| `BottomLeft` | Canto inferior esquerdo. |
| `BottomCenter` | Base centralizada. |

### Classe `ToastOptions`

Opções de configuração passadas para `new FormigaToast(options)` ou `api.ShowToast(page, options)`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `string.Empty` | Título exibido no topo do toast. |
| `Message` | `string` | `string.Empty` | Corpo da mensagem (suporta quebras de linha `\n` e estima altura automática de 1 a 4 linhas). |
| `Type` | `ToastType` | `ToastType.Info` | Severidade visual do toast. |
| `Position` | `ToastPosition` | `ToastPosition.TopRight` | Posição de ancoragem na janela. |
| `DurationSeconds` | `float` | `3.5f` | Tempo em segundos em que permanece visível antes de iniciar o fade-out (mínimo garantido: `0.2f`). |
| `FadeInDurationSeconds` | `float` | `0.18f` | Duração da animação de entrada em segundos (clamp `[0f, 1.5f]`). |
| `FadeOutDurationSeconds` | `float` | `0.65f` | Duração da animação de saída em segundos (clamp `[0.05f, 3f]`). |
| `Width` | `float` | `330f` | Largura do toast em pixels lógicos (clamp `[200f, 560f]`). |
| `DismissOnClick` | `bool` | `true` | Permite fechar o toast ao clicar sobre o seu corpo. |
| `ShowCloseButton` | `bool` | `true` | Exibe o botão de fechar (`×`) no canto do toast. |
| `ShowTimerBar` | `bool` | `true` | Exibe a barra regressiva de tempo restante na parte inferior. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque/barra de tempo customizada. |
| `TextColor` | `FormigaColor?` | `null` | Cor do texto customizada. |
| `OnClosed` | `Action?` | `null` | Callback inscrito automaticamente no evento `OnClosed`. |

---

## Construtores

### `FormigaToast(ToastOptions options)`

```csharp
public FormigaToast(ToastOptions options)
```

- **Parâmetros:**
  - `options`: Configurações obrigatórias do toast (`ArgumentNullException` se nulo).
- **Comportamento:** Normaliza durações e largura, inscreve `options.OnClosed` em `OnClosed` e inicializa `CurrentOpacity` e `SlideOffsetY` conforme `FadeInDurationSeconds` (`0f` e `-10f` se houver fade-in; `1f` e `0f` se imediato).
- **Exemplo:**
```csharp
var toast = new FormigaToast(new ToastOptions
{
    Title = "Backup concluído",
    Message = "Todos os arquivos foram salvos na nuvem.",
    Type = ToastType.Success,
    Position = ToastPosition.BottomRight,
    DurationSeconds = 4.0f
});
page.AddToast(toast);
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Acesso / Padrão | Descrição |
| --- | --- | --- | --- |
| `Id` | `Guid` | `get` (`Guid.NewGuid()`) | Identificador único do toast. |
| `Title` | `string` | `get` | Título configurado. |
| `Message` | `string` | `get` | Mensagem configurada. |
| `Type` | `ToastType` | `get` | Severidade visual. |
| `Position` | `ToastPosition` | `get` | Posição configurada na janela. |
| `DurationSeconds` | `float` | `get` | Tempo total de permanência antes do fade-out (`>= 0.2f`). |
| `FadeInDurationSeconds` | `float` | `get` | Duração do fade-in (`[0f, 1.5f]`). |
| `FadeOutDurationSeconds` | `float` | `get` | Duração do fade-out (`[0.05f, 3f]`). |
| `Width` | `float` | `get` | Largura em pixels lógicos (`[200f, 560f]`). |
| `DismissOnClick` | `bool` | `get` | Indica se clicar no toast dispara descarte. |
| `ShowCloseButton` | `bool` | `get` | Indica se o botão `×` é exibido. |
| `ShowTimerBar` | `bool` | `get` | Indica se a barra de progresso de tempo é exibida. |
| `BackgroundColor` | `FormigaColor?` | `get` | Cor de fundo customizada. |
| `AccentColor` | `FormigaColor?` | `get` | Cor de destaque customizada. |
| `TextColor` | `FormigaColor?` | `get` | Cor do texto customizada. |
| `ElapsedSeconds` | `float` | `get; private set;` (`0f`) | Tempo decorrido em segundos desde a criação. |
| `CurrentOpacity` | `float` | `get; private set;` | Opacidade atual da animação (`0f` a `1f`). |
| `SlideOffsetY` | `float` | `get; private set;` | Deslocamento vertical animado em pixels durante entrada e saída. |
| `IsFadingOut` | `bool` | `get; private set;` (`false`) | `true` quando está na fase de desaparecimento suave. |
| `IsExpired` | `bool` | `get; private set;` (`false`) | `true` quando concluiu o fade-out e pode ser removido da página. |
| `IsDismissed` | `bool` | `get; private set;` (`false`) | `true` se `Dismiss()` foi chamado manualmente. |
| `RemainingRatio` | `float` | `get` | Fração restante da barra de tempo (`1.0` no início até `0.0` ao iniciar o fade-out). |
| `Bounds` | `RectF` | `get; internal set;` | Retângulo final em tela calculado durante renderização/hit-test. |
| `CloseButtonRect` | `RectF` | `get; internal set;` | Retângulo clicável do botão de fechar (`×`). |

### Eventos

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `OnClosed` | `event Action?` | Disparado exatamente uma vez quando a animação de saída termina e `IsExpired` se torna `true`. |

---

## Métodos

### `Dismiss`

```csharp
public void Dismiss()
```

- **Para que serve:** Inicia imediatamente o desaparecimento suave em opacidade, marcando `IsDismissed = true`, `IsFadingOut = true` e avançando `ElapsedSeconds` até `DurationSeconds` caso ainda não tenha chegado. Não produz efeito se já estiver expirado ou descartado.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
FormigaToast toast = api.ShowToast(page, "Processando...", ToastType.Info, durationSeconds: 30f);
// Quando o processo terminar antes do tempo limite:
toast.Dismiss();
```

---

### `Advance` *(internal)*

```csharp
internal bool Advance(float dt)
```

- **Para que serve:** Avança o relógio interno do toast em `dt` segundos, atualizando `CurrentOpacity`, `SlideOffsetY`, `IsFadingOut` e `IsExpired`, e disparando `OnClosed` ao concluir o fade-out.
- **Parâmetros:** `dt` — Delta de tempo do frame em segundos.
- **Retorno:** `true` enquanto o toast ainda estava ativo neste passo (mesmo no último frame em que expira); `false` se já estava expirado antes da chamada.

---

### `ComputeHeight` *(internal)*

```csharp
internal float ComputeHeight()
```

- **Para que serve:** Estima a altura visual do toast considerando presença de `Title`, número estimado de linhas da `Message` (entre 1 e 4 linhas, contando quebras `\n` e ~40 caracteres por linha) e presença de `ShowTimerBar`.
- **Parâmetros:** Nenhum.
- **Retorno:** `float` com a altura em pixels lógicos.

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Demonstração de Toasts", width: 760, height: 420);
    FormigaToast? activeToast = null;

    // 1. Uso rápido via sobrecarga simplificada de FormigaAPI.ShowToast
    api.CreateButton(page, "Toast Sucesso", x: 24, y: 24, width: 160, height: 38, onClick: () =>
    {
        api.ShowToast(page, "Registro salvo com sucesso!", ToastType.Success, durationSeconds: 3.0f);
    });

    // 2. Toast totalmente customizado via ToastOptions
    api.CreateButton(page, "Toast Aviso (Base)", x: 200, y: 24, width: 180, height: 38, onClick: () =>
    {
        activeToast = api.ShowToast(page, new ToastOptions
        {
            Title = "Conexão instável",
            Message = "Tentando reconectar ao servidor...\nAguarde alguns segundos.",
            Type = ToastType.Warning,
            Position = ToastPosition.BottomCenter,
            DurationSeconds = 6.0f,
            FadeInDurationSeconds = 0.2f,
            FadeOutDurationSeconds = 0.7f,
            Width = 380f,
            ShowTimerBar = true,
            ShowCloseButton = true,
            OnClosed = () => Console.WriteLine("Toast de aviso encerrado.")
        });
    });

    // 3. Fechamento manual antecipado com Dismiss()
    api.CreateButton(page, "Dispensar Aviso", x: 396, y: 24, width: 160, height: 38, onClick: () =>
    {
        activeToast?.Dismiss();
    });
});
```
