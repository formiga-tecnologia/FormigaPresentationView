# AnimationEngine

- **Finalidade:** Motor de animações suaves para transições de janelas, interações de componentes (`hover`/`press`), barras de progresso, toasts, tweens customizados e sistema completo de animações `"from → to"` (únicas, por evento ou contínuas com suporte a `AutoReverse` e curvas de easing).
- **Namespace:** `FormigaPresentationView.APIFormiga.Rendering`
- **Arquivo fonte:** `APIFormiga\Rendering\AnimationEngine.cs`
- **Herança / Interfaces:** `public sealed class AnimationEngine` (e tipos associados `FormigaAnimation`, `FromToAnimationOptions`, `AnimationProperty`, `AnimationEasing`)

---

## Visão Geral

`AnimationEngine` centraliza todas as animações quadro a quadro do **FormigaPresentationView**. A cada iteração do loop principal em `FormigaApplication`, `AnimationEngine.Update(...)` é chamado com o tempo decorrido (`deltaSeconds`), atualizando automaticamente:

- Transições de abertura de páginas (`FormigaPage.TransitionProgress`);
- Ciclo de vida e fade de toasts (`FormigaPage.AdvanceToasts`);
- Progresso e listras animadas de `FormigaProgressBar`;
- Interpolações suaves de `HoverProgress` e `PressProgress` de todos os componentes ativos;
- Animações declarativas `"from → to"` (`FormigaAnimation`);
- Tweens legados customizados (`StartTween`).

A classe é thread-safe para registro, parada e remoção de animações (protegida por `lock (_sync)`) e remove automaticamente animações concluídas ou vinculadas a componentes/páginas descartados.

---

## Tipos Auxiliares, Opções e Enums

### Enum `AnimationProperty`

Define qual propriedade de uma `FormigaView` (ou valor customizado) será interpolada por uma animação `"from → to"`.

| Valor | Descrição |
| --- | --- |
| `X` | Posição horizontal do layout (`Layout.X`). Marca a página para recálculo de layout (`NeedsLayout = true`). |
| `Y` | Posição vertical do layout (`Layout.Y`). Marca `NeedsLayout = true`. |
| `Width` | Largura do layout (`Layout.Width`, mínimo `1f`). Marca `NeedsLayout = true`. |
| `Height` | Altura do layout (`Layout.Height`, mínimo `1f`). Marca `NeedsLayout = true`. |
| `Opacity` | Opacidade visual do componente (`view.Opacity`, `0.0` a `1.0`). |
| `Scale` | Escala visual ao redor do centro (`view.Scale`, `1.0` = tamanho original). |
| `Rotation` | Rotação visual em graus (`view.RotationDegrees`). |
| `OffsetX` | Deslocamento visual horizontal de renderização (`view.RenderOffsetX`), sem recalcular layout. |
| `OffsetY` | Deslocamento visual vertical de renderização (`view.RenderOffsetY`), sem recalcular layout. |
| `Custom` | Propriedade customizada gerenciada pelo usuário via callback `OnUpdate`; apenas invalida a view se informada. |

### Enum `AnimationEasing`

Curvas de suavização disponíveis para interpolação em `FromToAnimationOptions.Easing` e `AnimationEngine.EvaluateEasing`.

| Valor | Descrição |
| --- | --- |
| `Linear` | Interpolação constante sem aceleração (`t`). |
| `EaseInQuad` | Aceleração quadrática no início (`t²`). |
| `EaseOutQuad` | Desaceleração quadrática no final. |
| `EaseInOutQuad` | Aceleração no início e desaceleração no final (quadrática). |
| `EaseInCubic` | Aceleração cúbica mais acentuada no início (`t³`). |
| `EaseOutCubic` | Desaceleração cúbica suave (padrão do motor). |
| `EaseInOutCubic` | Aceleração e desaceleração cúbicas simétricas. |
| `EaseInOutSine` | Suavização senoidal orgânica de entrada e saída. |
| `BounceOut` | Efeito elástico de quique (bounce) ao atingir o valor final. |

### Classe `FromToAnimationOptions`

Configuração para criar animações `"from → to"` via `AnimationEngine.StartFromTo` ou `FormigaAPI.Animate` / `FormigaAPI.AnimateOnEvent`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| --- | --- | --- | --- |
| `Property` | `AnimationProperty` | `AnimationProperty.Opacity` | Propriedade do componente a ser animada. |
| `From` | `float` | `0f` | Valor inicial da animação. |
| `To` | `float` | `1f` | Valor final da animação. |
| `DurationSeconds` | `float` | `0.35f` | Duração em segundos de cada percurso (`From → To`). Valor mínimo efetivo: `0.01f`. |
| `DelaySeconds` | `float` | `0f` | Atraso em segundos antes de iniciar a interpolação. |
| `Easing` | `AnimationEasing` | `AnimationEasing.EaseOutCubic` | Curva de suavização aplicada ao progresso. |
| `Continuous` | `bool` | `false` | Quando `true`, executa em loop infinito até ser interrompida manualmente. |
| `RepeatCount` | `int` | `1` | Número de ciclos quando `Continuous` é `false`. Valores `<= 0` também indicam loop infinito. |
| `AutoReverse` | `bool` | `false` | Quando `true`, faz o percurso de ida e volta (`From → To → From`) em cada ciclo. |
| `ReplaceExistingOnProperty` | `bool` | `true` | Quando `true` (e `Property != Custom`), cancela animações anteriores ativas na mesma propriedade do mesmo componente para evitar conflitos. |
| `ApplyInitialValueImmediately` | `bool` | `true` | Aplica o valor `From` imediatamente ao iniciar a animação e dispara `OnUpdate(From)`. |
| `OnUpdate` | `Action<float>?` | `null` | Callback chamado a cada quadro com o valor interpolado atual. |
| `OnComplete` | `Action?` | `null` | Callback chamado uma única vez ao término de uma animação finita. |

---

### Classe `FormigaAnimation`

Representa uma instância ativa e controlável de uma animação `"from → to"`. Seu construtor é `internal` e instâncias são criadas via `AnimationEngine.StartFromTo` ou `FormigaAPI.Animate`.

#### Propriedades de `FormigaAnimation`

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `Id` | `Guid` | `get;` | Identificador único gerado automaticamente para a animação. |
| `TargetView` | `FormigaView?` | `get;` | Componente alvo animado (`null` para animações puramente customizadas). |
| `Property` | `AnimationProperty` | `get;` | Propriedade sendo animada. |
| `From` | `float` | `get;` | Valor inicial configurado. |
| `To` | `float` | `get;` | Valor final configurado. |
| `DurationSeconds` | `float` | `get;` | Duração efetiva de cada percurso em segundos (`>= 0.01f`). |
| `DelaySeconds` | `float` | `get;` | Atraso inicial configurado em segundos (`>= 0f`). |
| `Easing` | `AnimationEasing` | `get;` | Curva de easing utilizada. |
| `Continuous` | `bool` | `get;` | Indica se foi configurada como contínua. |
| `RepeatCount` | `int` | `get;` | Quantidade de ciclos configurada. |
| `AutoReverse` | `bool` | `get;` | Indica se inverte a direção ao completar cada ida. |
| `CurrentValue` | `float` | `get; internal set;` | Valor interpolado calculado no último quadro. |
| `Progress` | `float` | `get; internal set;` | Progresso linear bruto (`0f..1f`) do trecho atual. |
| `CompletedCycles` | `int` | `get; internal set;` | Número de ciclos já concluídos. |
| `IsRunning` | `bool` | `get; internal set;` | Indica se a animação está ativa no motor. |
| `IsPaused` | `bool` | `get; internal set;` | Indica se a animação está temporariamente pausada. |
| `IsCompleted` | `bool` | `get; internal set;` | Indica se uma animação finita atingiu seu término natural. |

#### Métodos de `FormigaAnimation`

##### `Pause`

```csharp
public void Pause()
```

- **Para que serve:** Pausa a animação mantendo `Elapsed`, `Progress` e `CurrentValue` intactos, caso ela esteja rodando e ainda não tenha sido concluída.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
anim.Pause();
```

##### `Resume`

```csharp
public void Resume()
```

- **Para que serve:** Retoma uma animação anteriormente pausada (quando `IsRunning && !IsCompleted`).
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
anim.Resume();
```

##### `Stop`

```csharp
public void Stop()
```

- **Para que serve:** Encerra definitivamente a animação (`IsRunning = false`, `IsPaused = false`) e a remove da lista ativa do `AnimationEngine`.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
anim.Stop();
```

##### `Restart`

```csharp
public void Restart()
```

- **Para que serve:** Reinicia a animação do zero (zera `Elapsed`, `CompletedCycles`, `Progress`, restaura `RemainingDelay = DelaySeconds`, `Reversing = false`, `IsCompleted = false`, `IsRunning = true`), garante que ela esteja novamente registrada no `AnimationEngine`, aplica imediatamente o valor `From` ao alvo e invoca `OnUpdateCallback?.Invoke(From)`.
- **Parâmetros / Retorno:** Nenhum / `void`.
- **Como usar:**

```csharp
anim.Restart();
```

---

## Construtores de `AnimationEngine`

```csharp
public AnimationEngine()
```

- **Para que serve:** Inicializa uma nova instância do motor de animações com listas vazias de tweens e animações `"from → to"`.
- **Como usar:**

```csharp
var engine = new AnimationEngine();
```

---

## Propriedades e Eventos de `AnimationEngine`

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `ActiveTweenCount` | `int` | `get;` (thread-safe) | Total combinado de tweens customizados e animações `"from → to"` atualmente registradas. |
| `ActiveFromToAnimationCount` | `int` | `get;` (thread-safe) | Quantidade atual de animações `"from → to"` (`FormigaAnimation`) ativas. |

`AnimationEngine` não expõe eventos CLR (utiliza callbacks `OnUpdate` e `OnComplete` por animação/tween).

---

## Métodos de `AnimationEngine`

### StartTween

```csharp
public Guid StartTween(
    float durationSeconds,
    Action<float> onUpdate,
    Action? onComplete = null,
    Func<bool>? isAlive = null)
```

- **Para que serve:** Registra um tween customizado interpolado entre `0f` e `1f` usando a curva `EaseOutCubic`, com limpeza automática ao finalizar ou quando `isAlive()` retornar `false`.
- **Parâmetros:**
  - `durationSeconds` (`float`): duração em segundos (mínimo efetivo `0.01f`).
  - `onUpdate` (`Action<float>`): callback chamado a cada quadro recebendo o progresso suavizado (`0f..1f`).
  - `onComplete` (`Action?`): callback opcional chamado ao atingir o final (`t >= 1f`).
  - `isAlive` (`Func<bool>?`): predicado opcional; se retornar `false`, o tween é removido sem disparar `onComplete`.
- **Retorno:** `Guid` identificador único do tween.
- **Como usar:**

```csharp
Guid tweenId = api.Application.AnimationEngine.StartTween(
    durationSeconds: 0.4f,
    onUpdate: easedT => panel.Opacity = easedT,
    onComplete: () => Console.WriteLine("Fade concluído"),
    isAlive: () => !panel.IsDisposed);
```

---

### StartFromTo

```csharp
public FormigaAnimation StartFromTo(FormigaView? targetView, FromToAnimationOptions options)
```

- **Para que serve:** Inicia uma animação `"from → to"` sobre um componente (`targetView`) ou valor customizado (`targetView == null`). Se `targetView` já estiver descartada (`IsDisposed`), retorna a animação marcada com `IsRunning = false` sem registrá-la. Quando `options.ReplaceExistingOnProperty` é `true` e `Property != Custom`, cancela e remove animações anteriores da mesma propriedade naquele componente. Se `ApplyInitialValueImmediately` for `true`, aplica `options.From` e dispara `OnUpdate` imediatamente.
- **Parâmetros:**
  - `targetView` (`FormigaView?`): componente alvo ou `null` para animação customizada.
  - `options` (`FromToAnimationOptions`): configurações da animação (não pode ser `null`).
- **Retorno:** `FormigaAnimation` controlável (`Pause`, `Resume`, `Restart`, `Stop`).
- **Como usar:**

```csharp
// Via FormigaAPI (atalho recomendado)
FormigaAnimation pulse = api.Animate(button, new FromToAnimationOptions
{
    Property = AnimationProperty.Scale,
    From = 1.0f,
    To = 1.08f,
    DurationSeconds = 0.6f,
    Easing = AnimationEasing.EaseInOutSine,
    Continuous = true,
    AutoReverse = true
});

// Ou diretamente via AnimationEngine
FormigaAnimation slide = api.Application.AnimationEngine.StartFromTo(panel, new FromToAnimationOptions
{
    Property = AnimationProperty.OffsetY,
    From = -30f,
    To = 0f,
    DurationSeconds = 0.35f,
    Easing = AnimationEasing.BounceOut
});
```

---

### StopAnimation

```csharp
public bool StopAnimation(Guid animationId)
```

- **Para que serve:** Para e remove uma animação `"from → to"` ativa pelo seu `Guid` (`FormigaAnimation.Id`), marcando `IsRunning = false`.
- **Parâmetros:**
  - `animationId` (`Guid`): identificador da animação.
- **Retorno:** `true` se ao menos uma animação com esse ID foi encontrada e removida; caso contrário, `false`.
- **Como usar:**

```csharp
bool stopped = api.Application.AnimationEngine.StopAnimation(pulse.Id);
```

---

### StopAnimationsForView

```csharp
public int StopAnimationsForView(FormigaView view, AnimationProperty? property = null)
```

- **Para que serve:** Interrompe e remove todas as animações `"from → to"` associadas a uma `FormigaView`, com filtragem opcional por propriedade específica.
- **Parâmetros:**
  - `view` (`FormigaView`): componente alvo (não pode ser `null`).
  - `property` (`AnimationProperty?`): quando informado, remove somente animações daquela propriedade; quando `null`, remove todas as animações do componente.
- **Retorno:** `int` indicando quantas animações foram removidas.
- **Como usar:**

```csharp
// Para apenas animações de opacidade do botão
int count = api.Application.AnimationEngine.StopAnimationsForView(button, AnimationProperty.Opacity);

// Via FormigaAPI: para todas as animações do botão
int total = api.StopAnimations(button);
```

---

### Update

```csharp
public bool Update(float deltaSeconds, IReadOnlyList<FormigaPage> openPages, float transitionDuration)
```

- **Para que serve:** Avança todas as animações do framework em um quadro (`deltaSeconds` é limitado internamente entre `0f` e `0.1f` para estabilidade):
  1. Avança `TransitionProgress` das páginas abertas (`1f / Math.Max(0.05f, transitionDuration)`).
  2. Avança toasts (`page.AdvanceToasts(dt)`).
  3. Atualiza `FormigaProgressBar.Advance(dt)` e interpola `HoverProgress` (velocidade `8.5f`) e `PressProgress` (velocidade `14.0f`) de todas as views vivas.
  4. Avança todas as `FormigaAnimation` ativas (respeitando pausa, `RemainingDelay`, easing, `AutoReverse`, `RepeatCount`/`Continuous`), descarta órfãs e executa callbacks `OnComplete` fora do `lock`.
  5. Avança todos os `CustomTween` legados e dispara seus callbacks `OnComplete` fora do `lock`.
- **Parâmetros:**
  - `deltaSeconds` (`float`): tempo decorrido desde o quadro anterior, em segundos.
  - `openPages` (`IReadOnlyList<FormigaPage>`): lista de páginas abertas na aplicação.
  - `transitionDuration` (`float`): duração padrão (em segundos) da transição de abertura das janelas.
- **Retorno:** `true` se houve alteração visual que demande redesenho; `false` caso contrário.
- **Como usar:**

```csharp
bool dirty = engine.Update(0.016f, windowManager.OpenPages, theme.TransitionDurationSeconds);
```

---

### PurgeOrphanedTweens

```csharp
public int PurgeOrphanedTweens()
```

- **Para que serve:** Remove imediatamente tweens cujo `IsAlive()` retorne `false` e animações `"from → to"` que não estejam rodando (`!IsRunning`) ou cujo alvo tenha sido descartado/fechado (`!IsTargetAlive()`). É chamado periodicamente pelo `LifecycleCleanupService`.
- **Parâmetros:** Nenhum.
- **Retorno:** `int` com a quantidade total de tweens e animações removidos.
- **Como usar:**

```csharp
int purged = api.Application.AnimationEngine.PurgeOrphanedTweens();
```

---

### EvaluateEasing

```csharp
public static float EvaluateEasing(AnimationEasing easing, float t)
```

- **Para que serve:** Avalia qualquer curva do enum `AnimationEasing` para um progresso normalizado `t` (automaticamente limitado a `[0f, 1f]`).
- **Parâmetros:**
  - `easing` (`AnimationEasing`): curva de suavização desejada.
  - `t` (`float`): progresso normalizado entre `0f` e `1f`.
- **Retorno:** `float` com o fator suavizado correspondente.
- **Como usar:**

```csharp
float progress = AnimationEngine.EvaluateEasing(AnimationEasing.BounceOut, 0.75f);
```

---

### EaseOutCubic

```csharp
public static float EaseOutCubic(float t)
```

- **Para que serve:** Calcula diretamente a curva cúbica de desaceleração `1 - (1 - clamp(t, 0, 1))³`, utilizada em transições de janela e tweens legados.
- **Parâmetros:**
  - `t` (`float`): progresso normalizado (`0f..1f`).
- **Retorno:** `float` suavizado entre `0f` e `1f`.
- **Como usar:**

```csharp
float eased = AnimationEngine.EaseOutCubic(0.5f); // 0.875f
```

---

### Métodos Internos Relevantes

| Método | Visibilidade | Assinatura | Descrição |
| --- | --- | --- | --- |
| `EnsureAnimationRegistered` | `internal` | `internal void EnsureAnimationRegistered(FormigaAnimation animation)` | Garante que uma animação reiniciada via `FormigaAnimation.Restart()` esteja novamente na lista `_fromToAnimations`. |
| `ApplyAnimationValue` | `internal static` | `internal static void ApplyAnimationValue(FormigaView? view, AnimationProperty property, float value)` | Aplica o valor numérico interpolado à propriedade correspondente da `FormigaView` e marca `OwnerPage.NeedsLayout = true` quando a propriedade altera geometria de layout (`X`, `Y`, `Width`, `Height`). |

---

## Exemplo Completo

Exemplo combinando animação contínua, animação disparada por evento (`AnimateOnEvent`) e controle de pausa/retomada via `FormigaAnimation`:

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

FormigaAPI.Run(api =>
{
    FormigaPage page = api.CreatePage("Demonstração de Animações", 760, 440);

    var card = api.CreatePanel(page, x: 40, y: 40, width: 220, height: 120,
        backgroundColor: FormigaColor.FromHex("#2563EB"), cornerRadius: 12f);

    // 1. Animação contínua de flutuação suave (OffsetY com AutoReverse)
    FormigaAnimation floatAnim = api.Animate(card, new FromToAnimationOptions
    {
        Property = AnimationProperty.OffsetY,
        From = 0f,
        To = 14f,
        DurationSeconds = 1.2f,
        Easing = AnimationEasing.EaseInOutSine,
        Continuous = true,
        AutoReverse = true
    });

    // 2. Botão para pausar/retomar a flutuação
    var btnToggle = api.CreateButton(page, "Pausar / Retomar", x: 40, y: 200, width: 180, height: 40, onClick: () =>
    {
        if (floatAnim.IsPaused)
            floatAnim.Resume();
        else
            floatAnim.Pause();
    });

    // 3. Animação disparada ao passar o mouse sobre o botão
    api.AnimateOnEvent(btnToggle, ViewEventType.OnHover, new FromToAnimationOptions
    {
        Property = AnimationProperty.Scale,
        From = 1.0f,
        To = 1.06f,
        DurationSeconds = 0.18f,
        Easing = AnimationEasing.EaseOutQuad
    });

    api.AnimateOnEvent(btnToggle, ViewEventType.OnHoverExit, new FromToAnimationOptions
    {
        Property = AnimationProperty.Scale,
        From = 1.06f,
        To = 1.0f,
        DurationSeconds = 0.18f,
        Easing = AnimationEasing.EaseOutQuad
    });
});
```
