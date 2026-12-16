using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.Rendering;

/// <summary>Propriedade animável por uma animação "from → to".</summary>
public enum AnimationProperty
{
    /// <summary>Posição horizontal do layout (<see cref="Layout.LayoutConfig.X"/>).</summary>
    X,
    /// <summary>Posição vertical do layout (<see cref="Layout.LayoutConfig.Y"/>).</summary>
    Y,
    /// <summary>Largura do layout (<see cref="Layout.LayoutConfig.Width"/>).</summary>
    Width,
    /// <summary>Altura do layout (<see cref="Layout.LayoutConfig.Height"/>).</summary>
    Height,
    /// <summary>Opacidade do componente (0.0 a 1.0).</summary>
    Opacity,
    /// <summary>Escala visual ao redor do centro (1.0 = tamanho original).</summary>
    Scale,
    /// <summary>Rotação visual em graus.</summary>
    Rotation,
    /// <summary>Deslocamento visual horizontal (<see cref="FormigaView.RenderOffsetX"/>).</summary>
    OffsetX,
    /// <summary>Deslocamento visual vertical (<see cref="FormigaView.RenderOffsetY"/>).</summary>
    OffsetY,
    /// <summary>Propriedade customizada controlada via callback <see cref="FromToAnimationOptions.OnUpdate"/>.</summary>
    Custom
}

/// <summary>Curvas de suavização (easing) disponíveis para animações "from → to".</summary>
public enum AnimationEasing
{
    Linear,
    EaseInQuad,
    EaseOutQuad,
    EaseInOutQuad,
    EaseInCubic,
    EaseOutCubic,
    EaseInOutCubic,
    EaseInOutSine,
    BounceOut
}

/// <summary>
/// Configuração de uma animação básica "from → to" (de um valor inicial até um valor final),
/// podendo ser executada uma vez, disparada por evento ou de forma contínua (loop / vai-e-volta).
/// </summary>
public sealed class FromToAnimationOptions
{
    /// <summary>Propriedade do componente a ser animada.</summary>
    public AnimationProperty Property { get; set; } = AnimationProperty.Opacity;

    /// <summary>Valor inicial ("from").</summary>
    public float From { get; set; }

    /// <summary>Valor final ("to").</summary>
    public float To { get; set; } = 1f;

    /// <summary>Duração em segundos de cada percurso (de From até To).</summary>
    public float DurationSeconds { get; set; } = 0.35f;

    /// <summary>Atraso inicial opcional antes de iniciar a animação (em segundos).</summary>
    public float DelaySeconds { get; set; }

    /// <summary>Curva de suavização aplicada ao progresso (padrão: <see cref="AnimationEasing.EaseOutCubic"/>).</summary>
    public AnimationEasing Easing { get; set; } = AnimationEasing.EaseOutCubic;

    /// <summary>Quando verdadeiro, executa continuamente em loop infinito até ser parada.</summary>
    public bool Continuous { get; set; }

    /// <summary>Número de ciclos quando <see cref="Continuous"/> é falso (padrão: 1; valores &lt;= 0 indicam loop contínuo).</summary>
    public int RepeatCount { get; set; } = 1;

    /// <summary>Quando verdadeiro, inverte o percurso (From → To → From) a cada ciclo.</summary>
    public bool AutoReverse { get; set; }

    /// <summary>Substitui animações anteriores ativas na mesma propriedade do mesmo componente (evita conflitos em eventos repetidos).</summary>
    public bool ReplaceExistingOnProperty { get; set; } = true;

    /// <summary>Aplica imediatamente o valor <see cref="From"/> ao iniciar a animação.</summary>
    public bool ApplyInitialValueImmediately { get; set; } = true;

    /// <summary>Callback opcional chamado a cada quadro com o valor interpolado atual.</summary>
    public Action<float>? OnUpdate { get; set; }

    /// <summary>Callback opcional chamado quando uma animação finita termina.</summary>
    public Action? OnComplete { get; set; }
}

/// <summary>
/// Instância ativa e controlável de uma animação "from → to" (Pausar, Retomar, Reiniciar, Parar).
/// </summary>
public sealed class FormigaAnimation
{
    private readonly AnimationEngine _engine;

    internal float Elapsed { get; set; }
    internal float RemainingDelay { get; set; }
    internal bool Reversing { get; set; }
    internal Action<float>? OnUpdateCallback { get; }
    internal Action? OnCompleteCallback { get; }

    public Guid Id { get; } = Guid.NewGuid();
    public FormigaView? TargetView { get; }
    public AnimationProperty Property { get; }
    public float From { get; }
    public float To { get; }
    public float DurationSeconds { get; }
    public float DelaySeconds { get; }
    public AnimationEasing Easing { get; }
    public bool Continuous { get; }
    public int RepeatCount { get; }
    public bool AutoReverse { get; }

    public float CurrentValue { get; internal set; }
    public float Progress { get; internal set; }
    public int CompletedCycles { get; internal set; }
    public bool IsRunning { get; internal set; }
    public bool IsPaused { get; internal set; }
    public bool IsCompleted { get; internal set; }

    internal bool IsInfinite => Continuous || RepeatCount <= 0;

    internal FormigaAnimation(AnimationEngine engine, FormigaView? targetView, FromToAnimationOptions options)
    {
        _engine = engine;
        TargetView = targetView;
        Property = options.Property;
        From = options.From;
        To = options.To;
        DurationSeconds = Math.Max(0.01f, options.DurationSeconds);
        DelaySeconds = Math.Max(0f, options.DelaySeconds);
        RemainingDelay = DelaySeconds;
        Easing = options.Easing;
        Continuous = options.Continuous;
        RepeatCount = options.RepeatCount;
        AutoReverse = options.AutoReverse;
        OnUpdateCallback = options.OnUpdate;
        OnCompleteCallback = options.OnComplete;
        CurrentValue = From;
        IsRunning = true;
    }

    /// <summary>Pausa a animação mantendo o progresso atual.</summary>
    public void Pause()
    {
        if (IsRunning && !IsCompleted)
            IsPaused = true;
    }

    /// <summary>Retoma uma animação pausada.</summary>
    public void Resume()
    {
        if (IsRunning && !IsCompleted)
            IsPaused = false;
    }

    /// <summary>Encerra definitivamente a animação.</summary>
    public void Stop()
    {
        IsRunning = false;
        IsPaused = false;
        _engine.StopAnimation(Id);
    }

    /// <summary>Reinicia a animação a partir do valor inicial (<see cref="From"/>).</summary>
    public void Restart()
    {
        Elapsed = 0f;
        RemainingDelay = DelaySeconds;
        Reversing = false;
        CompletedCycles = 0;
        Progress = 0f;
        CurrentValue = From;
        IsPaused = false;
        IsCompleted = false;
        IsRunning = true;
        _engine.EnsureAnimationRegistered(this);
        AnimationEngine.ApplyAnimationValue(TargetView, Property, From);
        OnUpdateCallback?.Invoke(From);
    }

    internal bool IsTargetAlive()
    {
        if (TargetView is null)
            return true;

        if (TargetView.IsDisposed)
            return false;

        if (TargetView.OwnerPage is { IsClosed: true })
            return false;

        return true;
    }
}

/// <summary>
/// Motor de animações suaves para transições de janelas, interações de componentes (hover/press)
/// e sistema de animação "from → to" (por evento ou contínuo).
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

    private readonly object _sync = new();
    private readonly List<CustomTween> _tweens = new();
    private readonly List<FormigaAnimation> _fromToAnimations = new();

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

        lock (_sync)
            _tweens.Add(tween);

        return tween.Id;
    }

    /// <summary>
    /// Inicia uma animação "from → to" sobre um componente (ou valor customizado),
    /// suportando execução única, disparada por evento ou contínua (com ou sem AutoReverse).
    /// </summary>
    public FormigaAnimation StartFromTo(FormigaView? targetView, FromToAnimationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var animation = new FormigaAnimation(this, targetView, options);

        if (targetView is not null && targetView.IsDisposed)
        {
            animation.IsRunning = false;
            return animation;
        }

        lock (_sync)
        {
            if (options.ReplaceExistingOnProperty && targetView is not null && options.Property != AnimationProperty.Custom)
            {
                for (int i = _fromToAnimations.Count - 1; i >= 0; i--)
                {
                    FormigaAnimation existing = _fromToAnimations[i];
                    if (ReferenceEquals(existing.TargetView, targetView) && existing.Property == options.Property)
                    {
                        existing.IsRunning = false;
                        _fromToAnimations.RemoveAt(i);
                    }
                }
            }

            _fromToAnimations.Add(animation);
        }

        if (options.ApplyInitialValueImmediately)
        {
            ApplyAnimationValue(targetView, options.Property, options.From);
            options.OnUpdate?.Invoke(options.From);
        }

        return animation;
    }

    /// <summary>Para e remove uma animação "from → to" pelo seu identificador.</summary>
    public bool StopAnimation(Guid animationId)
    {
        lock (_sync)
        {
            int removed = 0;
            for (int i = _fromToAnimations.Count - 1; i >= 0; i--)
            {
                if (_fromToAnimations[i].Id == animationId)
                {
                    _fromToAnimations[i].IsRunning = false;
                    _fromToAnimations.RemoveAt(i);
                    removed++;
                }
            }
            return removed > 0;
        }
    }

    /// <summary>Para todas as animações ativas de um componente (opcionalmente filtrando por propriedade).</summary>
    public int StopAnimationsForView(FormigaView view, AnimationProperty? property = null)
    {
        ArgumentNullException.ThrowIfNull(view);

        lock (_sync)
        {
            int removed = 0;
            for (int i = _fromToAnimations.Count - 1; i >= 0; i--)
            {
                FormigaAnimation anim = _fromToAnimations[i];
                if (ReferenceEquals(anim.TargetView, view) && (!property.HasValue || anim.Property == property.Value))
                {
                    anim.IsRunning = false;
                    _fromToAnimations.RemoveAt(i);
                    removed++;
                }
            }
            return removed;
        }
    }

    internal void EnsureAnimationRegistered(FormigaAnimation animation)
    {
        lock (_sync)
        {
            if (!_fromToAnimations.Contains(animation))
                _fromToAnimations.Add(animation);
        }
    }

    /// <summary>
    /// Avança todas as animações ativas das páginas, componentes e animações "from → to".
    /// Retorna <c>true</c> se algum elemento foi animado neste quadro.
    /// </summary>
    public bool Update(float deltaSeconds, IReadOnlyList<FormigaPage> openPages, float transitionDuration)
    {
        float dt = Math.Clamp(deltaSeconds, 0f, 0.1f);
        bool anyChanged = false;
        float windowSpeed = 1f / Math.Max(0.05f, transitionDuration);
        float hoverSpeed = 8.5f;
        float pressSpeed = 14.0f;

        foreach (FormigaPage page in openPages.ToArray())
        {
            if (page.IsClosed)
                continue;

            if (page.TransitionProgress < 1f)
            {
                page.TransitionProgress = Math.Min(1f, page.TransitionProgress + dt * windowSpeed);
                page.MarkDirty();
                anyChanged = true;
            }

            if (page.AdvanceToasts(dt))
                anyChanged = true;

            foreach (FormigaView view in page.EnumerateAllViews().ToArray())
            {
                if (view.IsDisposed)
                    continue;

                if (view is FormigaProgressBar progressBar && progressBar.Advance(dt))
                    anyChanged = true;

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

        // Atualiza animações "from → to"
        List<FormigaAnimation> activeSnapshot;
        lock (_sync)
            activeSnapshot = new List<FormigaAnimation>(_fromToAnimations);

        var toRemoveAnims = new List<FormigaAnimation>();
        var completedCallbacks = new List<Action>();

        foreach (FormigaAnimation anim in activeSnapshot)
        {
            if (!anim.IsRunning || !anim.IsTargetAlive())
            {
                anim.IsRunning = false;
                toRemoveAnims.Add(anim);
                continue;
            }

            if (anim.IsPaused)
                continue;

            if (anim.RemainingDelay > 0f)
            {
                anim.RemainingDelay = Math.Max(0f, anim.RemainingDelay - dt);
                anyChanged = true;
                continue;
            }

            anim.Elapsed += dt;
            float rawT = Math.Clamp(anim.Elapsed / anim.DurationSeconds, 0f, 1f);
            float easedT = EvaluateEasing(anim.Easing, rawT);

            float startVal = anim.Reversing ? anim.To : anim.From;
            float endVal = anim.Reversing ? anim.From : anim.To;
            float current = startVal + (endVal - startVal) * easedT;

            anim.Progress = rawT;
            anim.CurrentValue = current;

            ApplyAnimationValue(anim.TargetView, anim.Property, current);
            anim.OnUpdateCallback?.Invoke(current);
            anyChanged = true;

            if (rawT >= 1f)
            {
                if (anim.AutoReverse && !anim.Reversing)
                {
                    anim.Reversing = true;
                    anim.Elapsed = 0f;
                }
                else
                {
                    anim.CompletedCycles++;
                    anim.Reversing = false;

                    if (anim.IsInfinite || anim.CompletedCycles < anim.RepeatCount)
                    {
                        anim.Elapsed = 0f;
                    }
                    else
                    {
                        anim.IsRunning = false;
                        anim.IsCompleted = true;
                        toRemoveAnims.Add(anim);
                        if (anim.OnCompleteCallback is not null)
                            completedCallbacks.Add(anim.OnCompleteCallback);
                    }
                }
            }
        }

        if (toRemoveAnims.Count > 0)
        {
            lock (_sync)
            {
                foreach (FormigaAnimation dead in toRemoveAnims)
                    _fromToAnimations.Remove(dead);
            }
        }

        foreach (Action cb in completedCallbacks)
            cb();

        // Atualiza tweens customizados legados e limpa os finalizados/órfãos
        List<CustomTween> tweenSnapshot;
        lock (_sync)
            tweenSnapshot = new List<CustomTween>(_tweens);

        var toRemoveTweens = new List<CustomTween>();
        var tweenDoneCallbacks = new List<Action>();

        foreach (CustomTween tween in tweenSnapshot)
        {
            if (tween.IsAlive is not null && !tween.IsAlive())
            {
                toRemoveTweens.Add(tween);
                continue;
            }

            tween.Elapsed += dt;
            float t = Math.Clamp(tween.Elapsed / tween.Duration, 0f, 1f);
            tween.OnUpdate(EaseOutCubic(t));
            anyChanged = true;

            if (t >= 1f)
            {
                toRemoveTweens.Add(tween);
                if (tween.OnComplete is not null)
                    tweenDoneCallbacks.Add(tween.OnComplete);
            }
        }

        if (toRemoveTweens.Count > 0)
        {
            lock (_sync)
            {
                foreach (CustomTween dead in toRemoveTweens)
                    _tweens.Remove(dead);
            }
        }

        foreach (Action cb in tweenDoneCallbacks)
            cb();

        return anyChanged;
    }

    /// <summary>Remove tweens e animações cujos alvos já foram descartados.</summary>
    public int PurgeOrphanedTweens()
    {
        lock (_sync)
        {
            int removedTweens = _tweens.RemoveAll(t => t.IsAlive is not null && !t.IsAlive());
            int removedAnims = _fromToAnimations.RemoveAll(a => !a.IsRunning || !a.IsTargetAlive());
            return removedTweens + removedAnims;
        }
    }

    public int ActiveTweenCount
    {
        get
        {
            lock (_sync)
                return _tweens.Count + _fromToAnimations.Count;
        }
    }

    public int ActiveFromToAnimationCount
    {
        get
        {
            lock (_sync)
                return _fromToAnimations.Count;
        }
    }

    internal static void ApplyAnimationValue(FormigaView? view, AnimationProperty property, float value)
    {
        if (view is null || view.IsDisposed)
            return;

        bool needsLayout = false;

        switch (property)
        {
            case AnimationProperty.X:
                view.Layout.X = value;
                needsLayout = true;
                break;
            case AnimationProperty.Y:
                view.Layout.Y = value;
                needsLayout = true;
                break;
            case AnimationProperty.Width:
                view.Layout.Width = Math.Max(1f, value);
                needsLayout = true;
                break;
            case AnimationProperty.Height:
                view.Layout.Height = Math.Max(1f, value);
                needsLayout = true;
                break;
            case AnimationProperty.Opacity:
                view.Opacity = value;
                break;
            case AnimationProperty.Scale:
                view.Scale = value;
                break;
            case AnimationProperty.Rotation:
                view.RotationDegrees = value;
                break;
            case AnimationProperty.OffsetX:
                view.RenderOffsetX = value;
                break;
            case AnimationProperty.OffsetY:
                view.RenderOffsetY = value;
                break;
            case AnimationProperty.Custom:
                view.Invalidate();
                break;
        }

        if (needsLayout)
        {
            if (view.OwnerPage is not null)
                view.OwnerPage.NeedsLayout = true;
            view.Invalidate();
        }
    }

    public static float EvaluateEasing(AnimationEasing easing, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return easing switch
        {
            AnimationEasing.Linear => t,
            AnimationEasing.EaseInQuad => t * t,
            AnimationEasing.EaseOutQuad => 1f - (1f - t) * (1f - t),
            AnimationEasing.EaseInOutQuad => t < 0.5f ? 2f * t * t : 1f - MathF.Pow(-2f * t + 2f, 2f) * 0.5f,
            AnimationEasing.EaseInCubic => t * t * t,
            AnimationEasing.EaseOutCubic => EaseOutCubic(t),
            AnimationEasing.EaseInOutCubic => t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) * 0.5f,
            AnimationEasing.EaseInOutSine => -(MathF.Cos(MathF.PI * t) - 1f) * 0.5f,
            AnimationEasing.BounceOut => EaseOutBounce(t),
            _ => EaseOutCubic(t)
        };
    }

    public static float EaseOutCubic(float t)
    {
        float inv = 1f - Math.Clamp(t, 0f, 1f);
        return 1f - (inv * inv * inv);
    }

    private static float EaseOutBounce(float t)
    {
        const float n1 = 7.5625f;
        const float d1 = 2.75f;

        if (t < 1f / d1)
            return n1 * t * t;
        if (t < 2f / d1)
        {
            t -= 1.5f / d1;
            return n1 * t * t + 0.75f;
        }
        if (t < 2.5f / d1)
        {
            t -= 2.25f / d1;
            return n1 * t * t + 0.9375f;
        }

        t -= 2.625f / d1;
        return n1 * t * t + 0.984375f;
    }

    private static float MoveToward(float current, float target, float maxDelta)
    {
        if (MathF.Abs(target - current) <= maxDelta)
            return target;
        return current + MathF.Sign(target - current) * maxDelta;
    }
}
