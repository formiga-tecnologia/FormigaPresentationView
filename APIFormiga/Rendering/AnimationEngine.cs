using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.Rendering;

/// <summary>
/// Motor de animações suaves para transições de janelas e interações de componentes (hover/press).
/// Remove automaticamente animações concluídas ou de elementos descartados.
/// </summary>
public sealed class AnimationEngine
{
    private sealed class CustomTween
    {
        public required Guid Id { get; init; }
        public required float Duration { get; init; }
        public float Elapsed { get; set; }
        public required Action<float> OnUpdate { get; init; }
        public Action? OnComplete { get; init; }
        public Func<bool>? IsAlive { get; init; }
    }

    private readonly List<CustomTween> _tweens = new();

    /// <summary>Registra uma animação interpolada personalizada (0..1) com limpeza automática.</summary>
    public Guid StartTween(float durationSeconds, Action<float> onUpdate, Action? onComplete = null, Func<bool>? isAlive = null)
    {
        var tween = new CustomTween
        {
            Id = Guid.NewGuid(),
            Duration = Math.Max(0.01f, durationSeconds),
            OnUpdate = onUpdate,
            OnComplete = onComplete,
            IsAlive = isAlive
        };

        _tweens.Add(tween);
        return tween.Id;
    }

    /// <summary>
    /// Avança todas as animações ativas das páginas e componentes.
    /// Retorna <c>true</c> se algum elemento foi animado neste quadro.
    /// </summary>
    public bool Update(float deltaSeconds, IReadOnlyList<FormigaPage> openPages, float transitionDuration)
    {
        float dt = Math.Clamp(deltaSeconds, 0f, 0.1f);
        bool anyChanged = false;
        float windowSpeed = 1f / Math.Max(0.05f, transitionDuration);
        float hoverSpeed = 8.5f;
        float pressSpeed = 14.0f;

        foreach (FormigaPage page in openPages)
        {
            if (page.IsClosed)
                continue;

            if (page.TransitionProgress < 1f)
            {
                page.TransitionProgress = Math.Min(1f, page.TransitionProgress + dt * windowSpeed);
                page.MarkDirty();
                anyChanged = true;
            }

            foreach (FormigaView view in page.EnumerateAllViews())
            {
                if (view.IsDisposed)
                    continue;

                float targetHover = view.IsHovered && view.IsEnabled ? 1f : 0f;
                if (MathF.Abs(view.HoverProgress - targetHover) > 0.005f)
                {
                    view.HoverProgress = MoveToward(view.HoverProgress, targetHover, dt * hoverSpeed);
                    page.MarkDirty();
                    anyChanged = true;
                }
                else
                {
                    view.HoverProgress = targetHover;
                }

                float targetPress = view.IsPressed && view.IsEnabled ? 1f : 0f;
                if (MathF.Abs(view.PressProgress - targetPress) > 0.005f)
                {
                    view.PressProgress = MoveToward(view.PressProgress, targetPress, dt * pressSpeed);
                    page.MarkDirty();
                    anyChanged = true;
                }
                else
                {
                    view.PressProgress = targetPress;
                }
            }
        }

        // Atualiza tweens customizados e limpa os finalizados/órfãos
        for (int i = _tweens.Count - 1; i >= 0; i--)
        {
            CustomTween tween = _tweens[i];
            if (tween.IsAlive is not null && !tween.IsAlive())
            {
                _tweens.RemoveAt(i);
                continue;
            }

            tween.Elapsed += dt;
            float t = Math.Clamp(tween.Elapsed / tween.Duration, 0f, 1f);
            tween.OnUpdate(EaseOutCubic(t));
            anyChanged = true;

            if (t >= 1f)
            {
                _tweens.RemoveAt(i);
                tween.OnComplete?.Invoke();
            }
        }

        return anyChanged;
    }

    /// <summary>Remove tweens cujos alvos já foram descartados.</summary>
    public int PurgeOrphanedTweens()
    {
        return _tweens.RemoveAll(t => t.IsAlive is not null && !t.IsAlive());
    }

    public int ActiveTweenCount => _tweens.Count;

    public static float EaseOutCubic(float t)
    {
        float inv = 1f - Math.Clamp(t, 0f, 1f);
        return 1f - (inv * inv * inv);
    }

    private static float MoveToward(float current, float target, float maxDelta)
    {
        if (MathF.Abs(target - current) <= maxDelta)
            return target;
        return current + MathF.Sign(target - current) * maxDelta;
    }
}
