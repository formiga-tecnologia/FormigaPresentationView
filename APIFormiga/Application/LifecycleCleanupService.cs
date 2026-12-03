using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Rendering;

namespace FormigaPresentationView.APIFormiga.Application;

/// <summary>Relatório de uma execução de limpeza do coletor de ciclo de vida.</summary>
public readonly record struct CleanupReport(
    int PurgedEventSubscriptions,
    int DrainedDisposedPages,
    int PurgedAnimations,
    DateTimeOffset ExecutedAt);

/// <summary>
/// Serviço de limpeza em segundo plano responsável por manter o ciclo de vida das janelas
/// e componentes sempre íntegro: remove eventos de views descartadas, drena páginas encerradas,
/// cancela animações órfãs e limpa referências obsoletas de entrada.
/// </summary>
public sealed class LifecycleCleanupService : IDisposable
{
    private readonly EventManager _eventManager;
    private readonly WindowManager.WindowManager _windowManager;
    private readonly AnimationEngine _animationEngine;
    private readonly InputManager.InputManager _inputManager;
    private readonly TimeSpan _interval;
    private readonly object _sync = new();

    private CancellationTokenSource? _cts;
    private Task? _backgroundTask;
    private bool _isDisposed;

    /// <summary>Último relatório gerado pelo serviço de limpeza.</summary>
    public CleanupReport LastReport { get; private set; }

    /// <summary>Total acumulado de ciclos de limpeza executados.</summary>
    public int TotalSweepCount { get; private set; }

    public LifecycleCleanupService(
        EventManager eventManager,
        WindowManager.WindowManager windowManager,
        AnimationEngine animationEngine,
        InputManager.InputManager inputManager,
        TimeSpan? sweepInterval = null)
    {
        _eventManager = eventManager;
        _windowManager = windowManager;
        _animationEngine = animationEngine;
        _inputManager = inputManager;
        _interval = sweepInterval ?? TimeSpan.FromSeconds(2);
    }

    /// <summary>Inicia a tarefa de varredura periódica em segundo plano.</summary>
    public void Start()
    {
        if (_isDisposed || _backgroundTask is not null)
            return;

        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;

        _backgroundTask = Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(_interval);
            try
            {
                while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                {
                    Sweep();
                }
            }
            catch (OperationCanceledException)
            {
                // Encerramento esperado
            }
        }, token);
    }

    /// <summary>Executa imediatamente um ciclo de limpeza completo (thread-safe).</summary>
    public CleanupReport Sweep()
    {
        lock (_sync)
        {
            int purgedEvents = _eventManager.PurgeDeadSubscriptions();
            int drainedPages = _windowManager.DrainDisposedPages();
            int purgedTweens = _animationEngine.PurgeOrphanedTweens();
            _inputManager.SanitizeState();

            TotalSweepCount++;
            LastReport = new CleanupReport(purgedEvents, drainedPages, purgedTweens, DateTimeOffset.UtcNow);
            return LastReport;
        }
    }

    /// <summary>Interrompe a tarefa em segundo plano e executa uma limpeza final.</summary>
    public void Stop()
    {
        if (_cts is not null)
        {
            _cts.Cancel();
            try
            {
                _backgroundTask?.Wait(TimeSpan.FromMilliseconds(500));
            }
            catch
            {
                // Ignora cancelamento ao encerrar
            }

            _cts.Dispose();
            _cts = null;
            _backgroundTask = null;
        }

        Sweep();
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        Stop();
    }
}
