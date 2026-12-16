# FormigaProgressBar

- **Finalidade**: Indicador visual de progresso multiplataforma com suporte a modo determinado (por valor/percentual de referência) e modo automático temporizado, com transição suave, gradiente e listras animadas.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaProgressBar.cs`
- **Herança / Interfaces**: `FormigaView` (`IDisposable`)

---

## Visão Geral

`FormigaProgressBar` permite exibir o andamento de tarefas ou temporizações de duas formas:
- **Modo `Determinate`**: o preenchimento acompanha o valor de referência (`Value` entre `Min` e `Max`, ou `Percentage` entre `0` e `100`), com opção de interpolação suave (`SmoothTransition` e `SmoothSpeed`).
- **Modo `Automatic`**: a barra avança automaticamente de `0%` a `100%` ao longo de `AutoDurationSeconds`, podendo repetir em loop (`AutoLoop`) ou disparar `OnCompleted` ao concluir.

O avanço de animações (modo automático, suavização visual e movimento das listras `ShowStripes`) é conduzido pelo método interno `Advance(float dt)` chamado pelo `AnimationEngine`.

---

## Tipos Auxiliares, Opções e Enums

### `ProgressBarMode` (enum)

Define o modo de operação da barra de progresso.

| Valor | Descrição |
| --- | --- |
| `Determinate` | Sobe conforme o valor ou percentual de referência informado (`Value` / `Percentage`) até atingir 100%. |
| `Automatic` | Avança automaticamente de 0% até 100% durante `AutoDurationSeconds`. |

### `ProgressBarOptions` (class)

Opções de criação utilizadas via `FormigaAPI.CreateProgressBar` ou construtor de `FormigaProgressBar`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Mode` | `ProgressBarMode` | `ProgressBarMode.Determinate` | Modo de operação da barra. |
| `Min` | `float` | `0f` | Valor mínimo da escala de referência. |
| `Max` | `float` | `100f` | Valor máximo da escala de referência (sempre ajustado para ser maior que `Min`). |
| `Value` | `float` | `0f` | Valor inicial (limitado entre `Min` e `Max`). |
| `AutoDurationSeconds` | `float` | `3.0f` | Duração em segundos de 0% a 100% no modo `Automatic` (mínimo `0.1f`). |
| `AutoLoop` | `bool` | `false` | Se `true` no modo `Automatic`, reinicia em 0% ao atingir 100%. |
| `AutoStart` | `bool` | `true` | Se `true` e `Mode == Automatic`, inicia o avanço automaticamente na criação. |
| `SmoothTransition` | `bool` | `true` | Habilita interpolação visual suave entre o percentual exibido e o percentual alvo. |
| `SmoothSpeed` | `float` | `6.0f` | Velocidade da transição suave (limitada entre `0.5f` e `30f`). |
| `ShowPercentage` | `bool` | `true` | Exibe o texto do percentual sobre a barra. |
| `Label` | `string?` | `null` | Texto/rótulo opcional exibido junto à barra. |
| `ShowStripes` | `bool` | `false` | Exibe listras diagonais animadas sobre o preenchimento. |
| `X` | `float` | `0f` | Coordenada X do componente. |
| `Y` | `float` | `0f` | Coordenada Y do componente. |
| `Width` | `float` | `280f` | Largura inicial da barra. |
| `Height` | `float` | `24f` | Altura inicial da barra. |
| `CornerRadius` | `float?` | `null` | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` | Tamanho da fonte do rótulo/percentual. |
| `Opacity` | `float` | `1f` | Opacidade (`0f` a `1f`). |
| `TrackColor` | `FormigaColor?` | `null` | Cor da trilha de fundo da barra. |
| `FillColor` | `FormigaColor?` | `null` | Cor principal (ou inicial do gradiente) de preenchimento. |
| `FillGradientEndColor` | `FormigaColor?` | `null` | Cor final opcional para efeito gradiente no preenchimento. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda externa da barra. |
| `TextColor` | `FormigaColor?` | `null` | Cor do texto do percentual/rótulo. |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no layout. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no layout. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `OnProgressChanged` | `Action<float>?` | `null` | Callback disparado quando o percentual muda (`0..100`). |
| `OnCompleted` | `Action?` | `null` | Callback disparado quando o progresso atinge 100%. |

---

## Construtores

### `FormigaProgressBar(ProgressBarOptions? options = null)`

```csharp
public FormigaProgressBar(ProgressBarOptions? options = null)
```

- **Parâmetros**:
  - `options` (`ProgressBarOptions?`, padrão `null`): Configurações iniciais de modo, faixa numérica, animação, estilo, layout e eventos.
- **Comportamento**: Configura faixa `[Min, Max]`, inicializa `DisplayPercentage` igual ao `Percentage` inicial, inscreve os callbacks, ativa `IsAutoRunning` se `Mode == Automatic && AutoStart`, e marca `IsCompleted = true` caso o percentual inicial já seja `>= 99.99f` (sem disparar `OnCompleted` no construtor).
- **Exemplo**:

```csharp
// Via FormigaAPI (modo determinado)
var pbDownload = api.CreateProgressBar(page, new ProgressBarOptions
{
    X = 24,
    Y = 40,
    Width = 340,
    Height = 26,
    Mode = ProgressBarMode.Determinate,
    Label = "Baixando pacote",
    ShowStripes = true,
    OnCompleted = () => api.ShowToast(page, "Download concluído!", ToastType.Success)
});

// Instanciação direta (modo automático)
var pbAuto = new FormigaProgressBar(new ProgressBarOptions
{
    Mode = ProgressBarMode.Automatic,
    AutoDurationSeconds = 5f,
    AutoLoop = true
});
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Mode` | `ProgressBarMode` | `ProgressBarMode.Determinate` (`public get/set`) | Modo atual (`Determinate` ou `Automatic`). |
| `Min` | `float` | `0f` (`public get/set`) | Valor mínimo; se `Max <= Min`, ajusta `Max = Min + 1f` e reajusta `Value`. |
| `Max` | `float` | `100f` (`public get/set`) | Valor máximo (garantido `>= Min + 0.001f`) e reajusta `Value`. |
| `Value` | `float` | `0f` (`public get/set`) | Valor de referência atual entre `Min` e `Max`. Dispara `OnProgressChanged` e, ao atingir 100%, `OnCompleted`. |
| `Percentage` | `float` | `0f` (`public get/set`) | Percentual atual (`0..100`) calculado a partir de `Value`, `Min` e `Max`. Atribuir delega a `SetPercentage(value)`. |
| `DisplayPercentage` | `float` | `0f` (`public get`) | Percentual atualmente renderizado na tela (pode estar interpolando rumo a `Percentage` quando `SmoothTransition` está ativo). |
| `NormalizedProgress` | `float` | `0f` (`public get`) | Progresso exibido normalizado entre `0.0f` e `1.0f` (`DisplayPercentage / 100f`). |
| `AutoDurationSeconds` | `float` | `3.0f` (`public get/set`) | Tempo em segundos para completar 0% → 100% no modo `Automatic` (mínimo `0.1f`). |
| `AutoLoop` | `bool` | `false` (`public get/set`) | Indica se o modo automático reinicia continuamente ao chegar a 100%. |
| `IsAutoRunning` | `bool` | `false` (`public get`) | Indica se o avanço automático está em execução no momento. |
| `IsCompleted` | `bool` | `false` (`public get`) | Indica se o progresso atingiu 100% (`>= 99.99f`). |
| `SmoothTransition` | `bool` | `true` (`public get/set`) | Ativa/desativa a suavização da barra visual ao alterar `Value`/`Percentage`. |
| `SmoothSpeed` | `float` | `6.0f` (`public get/set`) | Fator de velocidade da suavização (`0.5f` a `30f`). |
| `ShowPercentage` | `bool` | `true` (`public get/set`) | Mostra ou oculta o texto de percentual. |
| `Label` | `string?` | `null` (`public get/set`) | Rótulo de texto opcional exibido na barra. |
| `ShowStripes` | `bool` | `false` (`public get/set`) | Mostra ou oculta listras diagonais animadas. |
| `StripePhase` | `float` | `0f` (`internal get`) | Fase atual do deslocamento das listras (`0..24`), usada pelo renderizador. |
| `CornerRadius` | `float?` | `null` (`public get/set`) | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` (`public get/set`) | Tamanho da fonte. |
| `TrackColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo da trilha. |
| `FillColor` | `FormigaColor?` | `null` (`public get/set`) | Cor principal de preenchimento. |
| `FillGradientEndColor` | `FormigaColor?` | `null` (`public get/set`) | Cor final do gradiente de preenchimento. |
| `BorderColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da borda. |
| `TextColor` | `FormigaColor?` | `null` (`public get/set`) | Cor do texto. |

### Eventos

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `OnProgressChanged` | `Action<float>?` | `public event` | Disparado sempre que o progresso é atualizado, passando o percentual (`0..100`). |
| `OnCompleted` | `Action?` | `public event` | Disparado uma única vez quando o progresso alcança 100% (até que seja reduzido ou reiniciado com `Reset()`). |

---

## Métodos

### `SetPercentage`

```csharp
public void SetPercentage(float percent, bool immediate = false)
```

- **Para que serve**: Define diretamente o percentual alvo (limitado entre `0f` e `100f`), convertendo-o para o intervalo `[Min, Max]`. Quando `immediate` é `true` (ou `SmoothTransition` é `false`), atualiza `DisplayPercentage` instantaneamente sem animação intermediária.
- **Parâmetros**:
  - `percent` (`float`): Percentual desejado (`0` a `100`).
  - `immediate` (`bool`, padrão `false`): Se `true`, salta imediatamente a exibição para o novo percentual.
- **Retorno**: `void`.
- **Como usar**:

```csharp
progressBar.SetPercentage(65f);                  // Avança suavemente até 65%
progressBar.SetPercentage(100f, immediate: true); // Salta imediatamente para 100%
```

---

### `Increment`

```csharp
public void Increment(float delta)
```

- **Para que serve**: Soma `delta` ao `Value` atual (respeitando `Min` e `Max`), atualizando o progresso e disparando eventos normalmente.
- **Parâmetros**:
  - `delta` (`float`): Quantidade a adicionar (ou subtrair, se negativo) em unidades da escala `[Min, Max]`.
- **Retorno**: `void`.
- **Como usar**:

```csharp
progressBar.Increment(10f);
```

---

### `StartAuto`

```csharp
public void StartAuto()
```

- **Para que serve**: Muda o modo para `ProgressBarMode.Automatic` e inicia (ou retoma) o avanço automático até 100%. Se a barra já estiver concluída (`IsCompleted == true`) e `AutoLoop` for `false`, executa `Reset()` automaticamente antes de iniciar.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
progressBar.AutoDurationSeconds = 4f;
progressBar.StartAuto();
```

---

### `PauseAuto`

```csharp
public void PauseAuto()
```

- **Para que serve**: Pausa o avanço automático mantendo o valor e o percentual atuais, e invalida o componente.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
progressBar.PauseAuto();
```

---

### `Reset`

```csharp
public void Reset()
```

- **Para que serve**: Reinicia `Value` para `Min`, zera `DisplayPercentage` para `0f`, limpa o estado de conclusão (`IsCompleted = false`) permitindo novo disparo futuro de `OnCompleted`, invalida a exibição e dispara `OnProgressChanged(0f)`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
progressBar.Reset();
```

---

### `Advance` (`internal`)

```csharp
internal bool Advance(float dt)
```

- **Para que serve**: Método interno chamado a cada frame pelo `AnimationEngine` para atualizar:
  1. A fase das listras animadas (`StripePhase`) quando `ShowStripes` está ativo.
  2. O incremento automático do progresso no modo `Automatic` (incluindo reinício em `AutoLoop` ou disparo de `OnCompleted`).
  3. A interpolação suave de `DisplayPercentage` em direção a `Percentage` no modo `Determinate`.
- **Parâmetros**:
  - `dt` (`float`): Delta time em segundos decorrido desde o último frame.
- **Retorno**: `bool` — `true` se houve alteração visual que exigiu redesenho (`Invalidate()`), `false` caso contrário.
- **Como usar** *(uso interno do motor de animação)*:

```csharp
// Chamado internamente pelo Rendering.AnimationEngine:
bool needsRedraw = progressBar.Advance(deltaTimeSeconds);
```

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve**: Remove todas as inscrições de `OnProgressChanged` e `OnCompleted` e executa `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
progressBar.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Progresso de Tarefas", width: 520, height: 280);

    var lblStatus = api.CreateText(page, "Pronto para iniciar", x: 24, y: 20, width: 460, fontSize: 15);

    var progress = api.CreateProgressBar(page, new ProgressBarOptions
    {
        X = 24,
        Y = 64,
        Width = 460,
        Height = 28,
        Mode = ProgressBarMode.Determinate,
        Min = 0,
        Max = 100,
        SmoothTransition = true,
        ShowPercentage = true,
        ShowStripes = true,
        Label = "Importação",
        FillColor = FormigaColor.FromHex("#2563EB"),
        FillGradientEndColor = FormigaColor.FromHex("#38BDF8"),
        OnProgressChanged = pct => lblStatus.Text = $"Andamento: {pct:0}%",
        OnCompleted = () => api.ShowToast(page, "Importação finalizada!", ToastType.Success)
    });

    api.CreateButton(page, "+20%", x: 24, y: 120, width: 100, height: 36, onClick: () =>
    {
        progress.Mode = ProgressBarMode.Determinate;
        progress.Increment(20f);
    });

    api.CreateButton(page, "Auto (3s)", x: 136, y: 120, width: 110, height: 36, onClick: () =>
    {
        progress.AutoDurationSeconds = 3f;
        progress.StartAuto();
    });

    api.CreateButton(page, "Pausar", x: 258, y: 120, width: 100, height: 36, onClick: () =>
    {
        progress.PauseAuto();
    });

    api.CreateButton(page, "Reiniciar", x: 370, y: 120, width: 114, height: 36, onClick: () =>
    {
        progress.PauseAuto();
        progress.Reset();
    });
});
```
