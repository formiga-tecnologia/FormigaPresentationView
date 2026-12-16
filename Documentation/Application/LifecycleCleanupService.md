# LifecycleCleanupService

- **Finalidade:** Serviço de limpeza periódica em segundo plano responsável por manter íntegro o ciclo de vida de janelas, componentes, assinaturas de eventos, animações e estados de entrada.
- **Namespace:** `FormigaPresentationView.APIFormiga.Application`
- **Arquivo fonte:** `APIFormiga/Application/LifecycleCleanupService.cs`
- **Herança / Interfaces:** `public sealed class LifecycleCleanupService : IDisposable`

---

## Visão Geral

`LifecycleCleanupService` executa varreduras (*sweeps*) periódicas em segundo plano (usando `PeriodicTimer`) para evitar vazamentos de memória e referências órfãs ao longo da execução da aplicação.

Em cada ciclo de limpeza, o serviço coordena quatro subsistemas de maneira *thread-safe*:
1. Remove assinaturas de eventos de views descartadas (`EventManager.PurgeDeadSubscriptions()`).
2. Drena a fila de páginas encerradas (`WindowManager.DrainDisposedPages()`).
3. Cancela animações/tweens órfãos cujos alvos foram descartados (`AnimationEngine.PurgeOrphanedTweens()`).
4. Sanitiza referências obsoletas de foco, hover ou arraste no gerenciador de entrada (`InputManager.SanitizeState()`).

O serviço é instanciado e iniciado automaticamente por `FormigaApplication.StartApp()`, mas também pode ser inspecionado (via `api.Application.CleanupService`) ou acionado manualmente via `Sweep()`.

---

## Tipos Auxiliares / Opções / Enums

### `CleanupReport`

Registro imutável (`public readonly record struct CleanupReport`) que armazena o resultado de uma execução do coletor de ciclo de vida.

```csharp
public readonly record struct CleanupReport(
    int PurgedEventSubscriptions,
    int DrainedDisposedPages,
    int PurgedAnimations,
    DateTimeOffset ExecutedAt);
```

| Nome | Tipo | Valor Padrão | Descrição |
| --- | --- | --- | --- |
| `PurgedEventSubscriptions` | `int` | `0` | Quantidade de assinaturas de eventos de componentes já descartados removidas pelo `EventManager`. |
| `DrainedDisposedPages` | `int` | `0` | Quantidade de páginas encerradas drenadas da fila interna de descarte do `WindowManager`. |
| `PurgedAnimations` | `int` | `0` | Quantidade de animações/tweens órfãos removidos pelo `AnimationEngine`. |
| `ExecutedAt` | `DateTimeOffset` | `default` | Instante UTC (`DateTimeOffset.UtcNow`) em que a varredura foi executada. |

---

## Construtores

### `LifecycleCleanupService(...)`

```csharp
public LifecycleCleanupService(
    EventManager eventManager,
    WindowManager.WindowManager windowManager,
    AnimationEngine animationEngine,
    InputManager.InputManager inputManager,
    TimeSpan? sweepInterval = null)
```

- **Parâmetros:**
  - `eventManager` (`EventManager`): Gerenciador de eventos onde assinaturas mortas serão expurgadas.
  - `windowManager` (`WindowManager`): Gerenciador de janelas cuja fila de páginas descartadas será drenada.
  - `animationEngine` (`AnimationEngine`): Motor de animações onde tweens órfãos serão removidos.
  - `inputManager` (`InputManager`): Gerenciador de entrada cujo estado será sanitizado.
  - `sweepInterval` (`TimeSpan?`, padrão `null`): Intervalo entre varreduras automáticas em segundo plano. Quando `null`, assume **`TimeSpan.FromSeconds(2)`**.

```csharp
var cleanup = new LifecycleCleanupService(
    app.EventManager,
    app.WindowManager,
    app.AnimationEngine,
    app.InputManager,
    sweepInterval: TimeSpan.FromSeconds(5));
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `LastReport` | `CleanupReport` | `default` (`get; private set;`) | Último relatório gerado por uma execução de `Sweep()`. |
| `TotalSweepCount` | `int` | `0` (`get; private set;`) | Número total acumulado de ciclos de limpeza executados desde a criação do serviço. |

---

## Métodos

### `Start`

```csharp
public void Start()
```

- **Para que serve:** Inicia a tarefa assíncrona de varredura periódica em segundo plano usando `PeriodicTimer` com o intervalo configurado no construtor. Se o serviço já estiver descartado (`_isDisposed`) ou já estiver em execução, a chamada é ignorada com segurança.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.CleanupService.Start();
```

---

### `Sweep`

```csharp
public CleanupReport Sweep()
```

- **Para que serve:** Executa imediatamente, de forma *thread-safe* (protegida por `lock`), um ciclo completo de limpeza em `EventManager`, `WindowManager`, `AnimationEngine` e `InputManager`. Incrementa `TotalSweepCount`, atualiza `LastReport` e devolve o relatório gerado.
- **Parâmetros:** Nenhum.
- **Retorno:** `CleanupReport` contendo as contagens de itens removidos e o carimbo de data/hora UTC (`ExecutedAt`).
- **Como usar:**

```csharp
CleanupReport report = api.Application.CleanupService.Sweep();
Console.WriteLine($"Eventos: {report.PurgedEventSubscriptions}, Páginas: {report.DrainedDisposedPages}, Animações: {report.PurgedAnimations}");
```

---

### `Stop`

```csharp
public void Stop()
```

- **Para que serve:** Cancela a tarefa periódica em segundo plano (aguardando até 500 ms pela conclusão limpa da `Task`), libera o `CancellationTokenSource` interno e executa uma varredura final (`Sweep()`) para garantir que nenhum recurso pendente permaneça registrado.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.CleanupService.Stop();
```

---

### `Dispose`

```csharp
public void Dispose()
```

- **Para que serve:** Marca o serviço como descartado (de forma idempotente) e chama `Stop()` para encerrar o timer em segundo plano e realizar a limpeza final.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
cleanupService.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Monitor de Ciclo de Vida", width: 640, height: 360);

    var statusText = api.CreateText(page, "Aguardando limpeza...", x: 24, y: 24, width: 580);
    var tempButton = api.CreateButton(page, "Botão Temporário", x: 24, y: 80, onClick: () => { });

    api.CreateButton(page, "Remover Botão e Limpar Agora", x: 24, y: 140, width: 260, onClick: () =>
    {
        api.DeleteView(tempButton);
        CleanupReport report = api.Application.CleanupService.Sweep();

        statusText.Text =
            $"Varredura #{api.Application.CleanupService.TotalSweepCount} às {report.ExecutedAt:HH:mm:ss} | " +
            $"Eventos: {report.PurgedEventSubscriptions} | Páginas: {report.DrainedDisposedPages} | Animações: {report.PurgedAnimations}";
    });
});
```
