using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Opções de criação do controlador numérico / slider (ex.: 1 a 10) via API <c>CreateSlider</c>.</summary>
public sealed class SliderOptions
{
    public float Min { get; set; } = 1f;
    public float Max { get; set; } = 10f;
    public float Value { get; set; } = 5f;
    public float Step { get; set; } = 1f;
    public string? Label { get; set; }
    public bool ShowValue { get; set; } = true;
    public bool ShowTicks { get; set; } = true;
    public bool ShowStepButtons { get; set; } = true;
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 240f;
    public float Height { get; set; } = 44f;
    public float? FontSize { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public FormigaColor? TrackColor { get; set; }
    public float Opacity { get; set; } = 1f;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<float>? OnValueChanged { get; set; }
}

/// <summary>
/// Controlador deslizante com passos e botões −/+ (padrão de 1 a 10).
/// Suporta clique na trilha, arraste do marcador, botões de passo e setas do teclado.
/// </summary>
public sealed class FormigaSlider : FormigaView
{
    private float _min = 1f;
    private float _max = 10f;
    private float _step = 1f;
    private float _value = 5f;
    private string? _label;
    private float? _fontSize;
    private FormigaColor? _accentColor;
    private FormigaColor? _trackColor;

    public override bool CanFocus => true;

    public float Min
    {
        get => _min;
        set { _min = value; if (_max < _min) _max = _min; Value = _value; Invalidate(); }
    }

    public float Max
    {
        get => _max;
        set { _max = Math.Max(_min, value); Value = _value; Invalidate(); }
    }

    public float Step
    {
        get => _step;
        set { _step = Math.Max(0.01f, value); Value = _value; Invalidate(); }
    }

    public float Value
    {
        get => _value;
        set
        {
            float snapped = SnapAndClamp(value);
            if (MathF.Abs(_value - snapped) < 0.0001f)
                return;

            _value = snapped;
            Invalidate();
            OnValueChanged?.Invoke(_value);
        }
    }

    /// <summary>Valor inteiro arredondado atual (ideal para escala 1 a 10).</summary>
    public int IntValue => (int)MathF.Round(_value);

    /// <summary>Valor normalizado entre 0 e 1.</summary>
    public float NormalizedValue => _max > _min ? (_value - _min) / (_max - _min) : 0f;

    public string? Label
    {
        get => _label;
        set { _label = value; Invalidate(); }
    }

    public bool ShowValue { get; set; } = true;
    public bool ShowTicks { get; set; } = true;
    public bool ShowStepButtons { get; set; } = true;

    public float? FontSize
    {
        get => _fontSize;
        set { _fontSize = value; Invalidate(); }
    }

    public FormigaColor? AccentColor
    {
        get => _accentColor;
        set { _accentColor = value; Invalidate(); }
    }

    public FormigaColor? TrackColor
    {
        get => _trackColor;
        set { _trackColor = value; Invalidate(); }
    }

    /// <summary>Evento disparado quando o valor do controlador muda.</summary>
    public new event Action<float>? OnValueChanged;

    public FormigaSlider(SliderOptions? options = null)
    {
        if (options is null)
            return;

        _min = options.Min;
        _max = Math.Max(options.Min, options.Max);
        _step = Math.Max(0.01f, options.Step);
        _value = SnapAndClamp(options.Value);
        _label = options.Label;
        ShowValue = options.ShowValue;
        ShowTicks = options.ShowTicks;
        ShowStepButtons = options.ShowStepButtons;
        _fontSize = options.FontSize;
        _accentColor = options.AccentColor;
        _trackColor = options.TrackColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.OnValueChanged is not null)
            OnValueChanged += options.OnValueChanged;
    }

    public void Increment() => Value = _value + _step;
    public void Decrement() => Value = _value - _step;

    /// <summary>Retângulo do botão '−' (decremento).</summary>
    public RectF GetDecrementButtonRect()
    {
        if (!ShowStepButtons)
            return new RectF(0, 0, 0, 0);

        float size = 22f;
        float cy = GetTrackCenterY();
        return new RectF(Bounds.X, cy - size * 0.5f, size, size);
    }

    /// <summary>Retângulo do botão '+' (incremento).</summary>
    public RectF GetIncrementButtonRect()
    {
        if (!ShowStepButtons)
            return new RectF(0, 0, 0, 0);

        float size = 22f;
        float cy = GetTrackCenterY();
        return new RectF(Bounds.Right - size, cy - size * 0.5f, size, size);
    }

    /// <summary>Retângulo da trilha deslizante do controlador.</summary>
    public RectF GetTrackRect()
    {
        float leftPad = ShowStepButtons ? 30f : 10f;
        float rightPad = ShowStepButtons ? 30f : 10f;
        float trackW = Math.Max(24f, Bounds.Width - leftPad - rightPad);
        float cy = GetTrackCenterY();
        return new RectF(Bounds.X + leftPad, cy - 3f, trackW, 6f);
    }

    /// <summary>Centro do marcador deslizante (thumb).</summary>
    public PointF GetThumbCenter()
    {
        RectF track = GetTrackRect();
        float x = track.X + (track.Width * NormalizedValue);
        return new PointF(x, track.CenterY);
    }

    /// <summary>Atualiza o valor do controlador com base na coordenada X do mouse.</summary>
    public void SetValueFromPointerX(float pointerX)
    {
        RectF track = GetTrackRect();
        float t = track.Width > 0f ? Math.Clamp((pointerX - track.X) / track.Width, 0f, 1f) : 0f;
        Value = _min + (t * (_max - _min));
    }

    private float GetTrackCenterY()
    {
        bool hasHeader = !string.IsNullOrWhiteSpace(_label) || ShowValue;
        return hasHeader ? Bounds.Y + Math.Min(Bounds.Height - 14f, 28f) : Bounds.CenterY;
    }

    private float SnapAndClamp(float raw)
    {
        float clamped = Math.Clamp(raw, _min, _max);
        if (_step > 0f)
        {
            float steps = MathF.Round((clamped - _min) / _step);
            clamped = Math.Clamp(_min + (steps * _step), _min, _max);
        }

        return clamped;
    }

    public override void Dispose()
    {
        OnValueChanged = null;
        base.Dispose();
    }
}
