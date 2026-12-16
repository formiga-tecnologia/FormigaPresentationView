using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Modo de operação da barra de progresso (<see cref="FormigaProgressBar"/>).</summary>
public enum ProgressBarMode
{
    /// <summary>Sobe conforme o valor/percentual de referência informado até atingir 100%.</summary>
    Determinate,
    /// <summary>Avança automaticamente de 0% até 100% ao longo de <see cref="FormigaProgressBar.AutoDurationSeconds"/>.</summary>
    Automatic
}

/// <summary>Opções de criação de uma barra de progresso via API <c>CreateProgressBar</c>.</summary>
public sealed class ProgressBarOptions
{
    public ProgressBarMode Mode { get; set; } = ProgressBarMode.Determinate;
    public float Min { get; set; }
    public float Max { get; set; } = 100f;
    public float Value { get; set; }
    public float AutoDurationSeconds { get; set; } = 3.0f;
    public bool AutoLoop { get; set; }
    public bool AutoStart { get; set; } = true;
    public bool SmoothTransition { get; set; } = true;
    public float SmoothSpeed { get; set; } = 6.0f;
    public bool ShowPercentage { get; set; } = true;
    public string? Label { get; set; }
    public bool ShowStripes { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 280f;
    public float Height { get; set; } = 24f;
    public float? CornerRadius { get; set; }
    public float? FontSize { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? TrackColor { get; set; }
    public FormigaColor? FillColor { get; set; }
    public FormigaColor? FillGradientEndColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<float>? OnProgressChanged { get; set; }
    public Action? OnCompleted { get; set; }
}

/// <summary>
/// Barra de progresso multiplataforma que suporta modo automático (sobe sozinha até 100%)
/// ou modo percentual por referência (sobe conforme <see cref="Value"/> / <see cref="Percentage"/> chega a 100%).
/// </summary>
public sealed class FormigaProgressBar : FormigaView
{
    private ProgressBarMode _mode = ProgressBarMode.Determinate;
    private float _min;
    private float _max = 100f;
    private float _value;
    private float _displayPercentage;
    private float _autoDurationSeconds = 3.0f;
    private bool _autoLoop;
    private bool _isAutoRunning;
    private bool _isCompleted;
    private bool _completedFired;
    private bool _smoothTransition = true;
    private float _smoothSpeed = 6.0f;
    private bool _showPercentage = true;
    private string? _label;
    private bool _showStripes;
    private float _stripePhase;
    private float? _cornerRadius;
    private float? _fontSize;
    private FormigaColor? _trackColor;
    private FormigaColor? _fillColor;
    private FormigaColor? _fillGradientEndColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _textColor;

    public ProgressBarMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value) return;
            _mode = value;
            Invalidate();
        }
    }

    public float Min
    {
        get => _min;
        set
        {
            _min = value;
            if (_max <= _min) _max = _min + 1f;
            _value = Math.Clamp(_value, _min, _max);
            Invalidate();
        }
    }

    public float Max
    {
        get => _max;
        set
        {
            _max = Math.Max(_min + 0.001f, value);
            _value = Math.Clamp(_value, _min, _max);
            Invalidate();
        }
    }

    /// <summary>Valor de referência atual (entre <see cref="Min"/> e <see cref="Max"/>).</summary>
    public float Value
    {
        get => _value;
        set => SetValueInternal(value, immediateDisplay: !_smoothTransition);
    }

    /// <summary>Percentual de referência atual entre 0 e 100.</summary>
    public float Percentage
    {
        get => Math.Clamp((_value - _min) / Math.Max(0.0001f, _max - _min) * 100f, 0f, 100f);
        set => SetPercentage(value);
    }

    /// <summary>Percentual atualmente exibido na tela (suavizado quando <see cref="SmoothTransition"/> é verdadeiro).</summary>
    public float DisplayPercentage => _displayPercentage;

    /// <summary>Progresso normalizado entre 0.0 e 1.0.</summary>
    public float NormalizedProgress => Math.Clamp(_displayPercentage / 100f, 0f, 1f);

    /// <summary>Duração em segundos para ir de 0% a 100% no modo <see cref="ProgressBarMode.Automatic"/>.</summary>
    public float AutoDurationSeconds
    {
        get => _autoDurationSeconds;
        set => _autoDurationSeconds = Math.Max(0.1f, value);
    }

    /// <summary>Quando verdadeiro no modo automático, reinicia em 0% após alcançar 100%.</summary>
    public bool AutoLoop
    {
        get => _autoLoop;
        set => _autoLoop = value;
    }

    public bool IsAutoRunning => _isAutoRunning;
    public bool IsCompleted => _isCompleted;

    public bool SmoothTransition
    {
        get => _smoothTransition;
        set => _smoothTransition = value;
    }

    public float SmoothSpeed
    {
        get => _smoothSpeed;
        set => _smoothSpeed = Math.Clamp(value, 0.5f, 30f);
    }

    public bool ShowPercentage
    {
        get => _showPercentage;
        set { _showPercentage = value; Invalidate(); }
    }

    public string? Label
    {
        get => _label;
        set { _label = value; Invalidate(); }
    }

    public bool ShowStripes
    {
        get => _showStripes;
        set { _showStripes = value; Invalidate(); }
    }

    internal float StripePhase => _stripePhase;

    public float? CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; Invalidate(); }
    }

    public float? FontSize
    {
        get => _fontSize;
        set { _fontSize = value; Invalidate(); }
    }

    public FormigaColor? TrackColor
    {
        get => _trackColor;
        set { _trackColor = value; Invalidate(); }
    }

    public FormigaColor? FillColor
    {
        get => _fillColor;
        set { _fillColor = value; Invalidate(); }
    }

    public FormigaColor? FillGradientEndColor
    {
        get => _fillGradientEndColor;
        set { _fillGradientEndColor = value; Invalidate(); }
    }

    public FormigaColor? BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public FormigaColor? TextColor
    {
        get => _textColor;
        set { _textColor = value; Invalidate(); }
    }

    /// <summary>Disparado quando o percentual de progresso muda (entrega o percentual 0..100).</summary>
    public event Action<float>? OnProgressChanged;

    /// <summary>Disparado quando a barra de progresso atinge 100%.</summary>
    public event Action? OnCompleted;

    public FormigaProgressBar(ProgressBarOptions? options = null)
    {
        if (options is null)
            return;

        _mode = options.Mode;
        _min = options.Min;
        _max = Math.Max(_min + 0.001f, options.Max);
        _value = Math.Clamp(options.Value, _min, _max);
        _displayPercentage = Percentage;
        _autoDurationSeconds = Math.Max(0.1f, options.AutoDurationSeconds);
        _autoLoop = options.AutoLoop;
        _smoothTransition = options.SmoothTransition;
        _smoothSpeed = Math.Clamp(options.SmoothSpeed, 0.5f, 30f);
        _showPercentage = options.ShowPercentage;
        _label = options.Label;
        _showStripes = options.ShowStripes;
        _cornerRadius = options.CornerRadius;
        _fontSize = options.FontSize;
        _trackColor = options.TrackColor;
        _fillColor = options.FillColor;
        _fillGradientEndColor = options.FillGradientEndColor;
        _borderColor = options.BorderColor;
        _textColor = options.TextColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.OnProgressChanged is not null)
            OnProgressChanged += options.OnProgressChanged;
        if (options.OnCompleted is not null)
            OnCompleted += options.OnCompleted;

        if (_mode == ProgressBarMode.Automatic && options.AutoStart)
            _isAutoRunning = true;

        if (Percentage >= 99.99f)
        {
            _isCompleted = true;
            _completedFired = true;
        }
    }

    /// <summary>Define diretamente o percentual de referência (0 a 100).</summary>
    public void SetPercentage(float percent, bool immediate = false)
    {
        float clamped = Math.Clamp(percent, 0f, 100f);
        float targetValue = _min + (_max - _min) * (clamped / 100f);
        SetValueInternal(targetValue, immediate || !_smoothTransition);
    }

    /// <summary>Incrementa o valor atual pelo delta informado até atingir <see cref="Max"/>.</summary>
    public void Increment(float delta) => Value = _value + delta;

    /// <summary>Inicia ou retoma o avanço automático até 100%.</summary>
    public void StartAuto()
    {
        _mode = ProgressBarMode.Automatic;
        if (_isCompleted && !_autoLoop)
            Reset();
        _isAutoRunning = true;
        Invalidate();
    }

    /// <summary>Pausa o avanço automático mantendo o percentual atual.</summary>
    public void PauseAuto()
    {
        _isAutoRunning = false;
        Invalidate();
    }

    /// <summary>Reinicia o progresso para 0%.</summary>
    public void Reset()
    {
        _value = _min;
        _displayPercentage = 0f;
        _isCompleted = false;
        _completedFired = false;
        Invalidate();
        OnProgressChanged?.Invoke(0f);
    }

    private void SetValueInternal(float value, bool immediateDisplay)
    {
        float clamped = Math.Clamp(value, _min, _max);
        bool changed = MathF.Abs(_value - clamped) > 0.0001f;
        _value = clamped;

        float pct = Percentage;
        if (immediateDisplay)
            _displayPercentage = pct;

        if (pct < 99.99f)
        {
            _isCompleted = false;
            _completedFired = false;
        }
        else if (!_completedFired)
        {
            _isCompleted = true;
            _completedFired = true;
            OnProgressChanged?.Invoke(100f);
            OnCompleted?.Invoke();
            Invalidate();
            return;
        }

        if (changed)
        {
            OnProgressChanged?.Invoke(pct);
            Invalidate();
        }
    }

    /// <summary>Avança o estado da barra de progresso no loop de animação (chamado pelo <see cref="Rendering.AnimationEngine"/>).</summary>
    internal bool Advance(float dt)
    {
        if (IsDisposed || !IsVisible)
            return false;

        bool changed = false;

        if (_showStripes && (_isAutoRunning || (_displayPercentage > 0.5f && _displayPercentage < 99.99f)))
        {
            _stripePhase = (_stripePhase + dt * 36f) % 24f;
            changed = true;
        }

        if (_mode == ProgressBarMode.Automatic && _isAutoRunning)
        {
            float stepPercent = (dt / _autoDurationSeconds) * 100f;
            float nextPct = Percentage + stepPercent;

            if (nextPct >= 100f)
            {
                if (_autoLoop)
                {
                    _value = _min;
                    _displayPercentage = 0f;
                    _isCompleted = false;
                    _completedFired = false;
                    OnProgressChanged?.Invoke(0f);
                }
                else
                {
                    _value = _max;
                    _displayPercentage = 100f;
                    _isAutoRunning = false;
                    if (!_completedFired)
                    {
                        _isCompleted = true;
                        _completedFired = true;
                        OnProgressChanged?.Invoke(100f);
                        OnCompleted?.Invoke();
                    }
                }
            }
            else
            {
                _value = _min + (_max - _min) * (nextPct / 100f);
                _displayPercentage = nextPct;
                OnProgressChanged?.Invoke(nextPct);
            }

            changed = true;
        }
        else
        {
            float targetPct = Percentage;
            if (MathF.Abs(_displayPercentage - targetPct) > 0.05f)
            {
                if (_smoothTransition)
                {
                    float step = Math.Max(12f, MathF.Abs(targetPct - _displayPercentage) * _smoothSpeed) * dt;
                    _displayPercentage = _displayPercentage < targetPct
                        ? Math.Min(targetPct, _displayPercentage + step)
                        : Math.Max(targetPct, _displayPercentage - step);
                }
                else
                {
                    _displayPercentage = targetPct;
                }
                changed = true;
            }
            else if (MathF.Abs(_displayPercentage - targetPct) > 0.0001f)
            {
                _displayPercentage = targetPct;
                changed = true;
            }
        }

        if (changed)
            Invalidate();

        return changed;
    }

    public override void Dispose()
    {
        OnProgressChanged = null;
        OnCompleted = null;
        base.Dispose();
    }
}
