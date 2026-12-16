using System.Globalization;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Modo de seleção do <see cref="FormigaDateTimePicker"/>.</summary>
public enum DateTimePickerMode
{
    Date,
    Time,
    DateTime
}

/// <summary>Ações interativas dentro do popup do <see cref="FormigaDateTimePicker"/>.</summary>
public enum DateTimePickerPopupAction
{
    None,
    PrevMonth,
    NextMonth,
    HourUp,
    HourDown,
    MinuteUp,
    MinuteDown,
    Today,
    Confirm
}

/// <summary>Opções de criação de um seletor de data e hora via API <c>CreateDateTimePicker</c>.</summary>
public sealed class DateTimePickerOptions
{
    public DateTime? Value { get; set; }
    public DateTimePickerMode Mode { get; set; } = DateTimePickerMode.DateTime;
    public string? Format { get; set; }
    public DateTime? MinDate { get; set; }
    public DateTime? MaxDate { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 220f;
    public float Height { get; set; } = 36f;
    public float? CornerRadius { get; set; }
    public float? FontSize { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<DateTime>? OnValueChanged { get; set; }
}

/// <summary>
/// Seletor interativo de Data e Hora (<see cref="FormigaDateTimePicker"/>) com calendário mensal
/// em popup flutuante, ajuste de hora/minuto, botão "Hoje" e validação de faixa mínima/máxima.
/// </summary>
public sealed class FormigaDateTimePicker : FormigaView
{
    private static readonly string[] MonthNamesPt =
    [
        "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
        "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"
    ];

    public static readonly string[] WeekdayShortNames = ["D", "S", "T", "Q", "Q", "S", "S"];

    private DateTime _value;
    private DateTime _displayMonth;
    private DateTimePickerMode _mode = DateTimePickerMode.DateTime;
    private string? _format;
    private DateTime? _minDate;
    private DateTime? _maxDate;
    private bool _isOpen;
    private float? _cornerRadius;
    private float? _fontSize;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _accentColor;
    private FormigaColor? _textColor;

    public const float PopupWidth = 276f;

    public override bool CanFocus => true;

    public DateTime Value
    {
        get => _value;
        set => SetValueInternal(value, notify: true);
    }

    public DateTime DisplayMonth => _displayMonth;

    public string DisplayMonthTitle => $"{MonthNamesPt[_displayMonth.Month - 1]} {_displayMonth.Year}";

    public DateTimePickerMode Mode
    {
        get => _mode;
        set { _mode = value; Invalidate(); }
    }

    public string? Format
    {
        get => _format;
        set { _format = value; Invalidate(); }
    }

    public DateTime? MinDate
    {
        get => _minDate;
        set
        {
            _minDate = value;
            SetValueInternal(_value, notify: false);
            Invalidate();
        }
    }

    public DateTime? MaxDate
    {
        get => _maxDate;
        set
        {
            _maxDate = value;
            SetValueInternal(_value, notify: false);
            Invalidate();
        }
    }

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (_isOpen == value) return;
            _isOpen = value;
            if (_isOpen)
                _displayMonth = new DateTime(_value.Year, _value.Month, 1);
            HoveredDayIndex = -1;
            HoveredPopupAction = DateTimePickerPopupAction.None;
            Invalidate();
        }
    }

    public int HoveredDayIndex { get; internal set; } = -1;
    public DateTimePickerPopupAction HoveredPopupAction { get; internal set; } = DateTimePickerPopupAction.None;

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

    public FormigaColor? BackgroundColor
    {
        get => _backgroundColor;
        set { _backgroundColor = value; Invalidate(); }
    }

    public FormigaColor? BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public FormigaColor? AccentColor
    {
        get => _accentColor;
        set { _accentColor = value; Invalidate(); }
    }

    public FormigaColor? TextColor
    {
        get => _textColor;
        set { _textColor = value; Invalidate(); }
    }

    public string FormattedText
    {
        get
        {
            string fmt = !string.IsNullOrWhiteSpace(_format)
                ? _format!
                : _mode switch
                {
                    DateTimePickerMode.Date => "dd/MM/yyyy",
                    DateTimePickerMode.Time => "HH:mm",
                    _ => "dd/MM/yyyy HH:mm"
                };
            return _value.ToString(fmt, CultureInfo.InvariantCulture);
        }
    }

    public new event Action<DateTime>? OnValueChanged;

    public FormigaDateTimePicker(DateTimePickerOptions? options = null)
    {
        DateTime initial = options?.Value ?? DateTime.Now;
        _minDate = options?.MinDate;
        _maxDate = options?.MaxDate;
        _value = ClampDate(initial);
        _displayMonth = new DateTime(_value.Year, _value.Month, 1);

        if (options is null)
            return;

        _mode = options.Mode;
        _format = options.Format;
        _cornerRadius = options.CornerRadius;
        _fontSize = options.FontSize;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _accentColor = options.AccentColor;
        _textColor = options.TextColor;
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

    public RectF GetScreenBounds()
    {
        float sx = Bounds.X;
        float sy = Bounds.Y;
        FormigaPanel? parent = ParentPanel;
        while (parent is not null)
        {
            sx -= parent.ScrollX;
            sy -= parent.ScrollY;
            parent = parent.ParentPanel;
        }
        return new RectF(sx, sy, Bounds.Width, Bounds.Height);
    }

    public RectF GetPopupScreenRect()
    {
        RectF field = GetScreenBounds();
        float h = _mode switch
        {
            DateTimePickerMode.Date => 282f,
            DateTimePickerMode.Time => 126f,
            _ => 338f
        };
        float w = Math.Max(PopupWidth, Math.Min(field.Width, 320f));
        float x = field.X;
        float y = field.Bottom + 4f;

        if (OwnerPage is not null)
        {
            if (x + w > OwnerPage.Width - 6f)
                x = Math.Max(6f, OwnerPage.Width - w - 6f);
            if (y + h > OwnerPage.Height - 6f && field.Y - h - 4f >= 6f)
                y = field.Y - h - 4f;
        }

        return new RectF(x, y, w, h);
    }

    public (RectF PrevMonth, RectF NextMonth, RectF HourDown, RectF HourUp, RectF MinDown, RectF MinUp, RectF TodayBtn, RectF ConfirmBtn) GetPopupControlRects()
    {
        RectF popup = GetPopupScreenRect();
        RectF prevMonth = default, nextMonth = default;
        RectF hourDown = default, hourUp = default, minDown = default, minUp = default;

        if (_mode != DateTimePickerMode.Time)
        {
            prevMonth = new RectF(popup.X + 10f, popup.Y + 10f, 26f, 26f);
            nextMonth = new RectF(popup.Right - 36f, popup.Y + 10f, 26f, 26f);
        }

        if (_mode != DateTimePickerMode.Date)
        {
            float timeY = _mode == DateTimePickerMode.Time ? popup.Y + 20f : popup.Y + 246f;
            float cx = popup.CenterX;
            hourDown = new RectF(cx - 108f, timeY, 26f, 26f);
            hourUp = new RectF(cx - 42f, timeY, 26f, 26f);
            minDown = new RectF(cx + 16f, timeY, 26f, 26f);
            minUp = new RectF(cx + 82f, timeY, 26f, 26f);
        }

        float footerY = popup.Bottom - 36f;
        var todayBtn = new RectF(popup.X + 10f, footerY, 84f, 26f);
        var confirmBtn = new RectF(popup.Right - 86f, footerY, 76f, 26f);

        return (prevMonth, nextMonth, hourDown, hourUp, minDown, minUp, todayBtn, confirmBtn);
    }

    /// <summary>Retorna as 42 células (6 semanas × 7 dias) do mês exibido no popup.</summary>
    public (DateTime Date, RectF Rect, bool IsCurrentMonth)[] GetCalendarDayCells()
    {
        if (_mode == DateTimePickerMode.Time)
            return Array.Empty<(DateTime, RectF, bool)>();

        RectF popup = GetPopupScreenRect();
        float gridX = popup.X + 10f;
        float gridY = popup.Y + 66f;
        float cellW = (popup.Width - 20f) / 7f;
        const float cellH = 28f;

        DateTime firstOfMonth = new(_displayMonth.Year, _displayMonth.Month, 1);
        int startDow = (int)firstOfMonth.DayOfWeek; // 0 = Domingo
        DateTime gridStart = firstOfMonth.AddDays(-startDow);

        var cells = new (DateTime, RectF, bool)[42];
        for (int i = 0; i < 42; i++)
        {
            DateTime d = gridStart.AddDays(i);
            int row = i / 7;
            int col = i % 7;
            var rect = new RectF(gridX + col * cellW, gridY + row * cellH, cellW, cellH);
            cells[i] = (d, rect, d.Month == _displayMonth.Month);
        }

        return cells;
    }

    public (DateTimePickerPopupAction Action, int DayCellIndex) HitTestPopup(float screenX, float screenY)
    {
        if (!_isOpen || !GetPopupScreenRect().Contains(screenX, screenY))
            return (DateTimePickerPopupAction.None, -1);

        var (prevMonth, nextMonth, hourDown, hourUp, minDown, minUp, todayBtn, confirmBtn) = GetPopupControlRects();

        if (prevMonth.Width > 0 && prevMonth.Contains(screenX, screenY)) return (DateTimePickerPopupAction.PrevMonth, -1);
        if (nextMonth.Width > 0 && nextMonth.Contains(screenX, screenY)) return (DateTimePickerPopupAction.NextMonth, -1);
        if (hourDown.Width > 0 && hourDown.Contains(screenX, screenY)) return (DateTimePickerPopupAction.HourDown, -1);
        if (hourUp.Width > 0 && hourUp.Contains(screenX, screenY)) return (DateTimePickerPopupAction.HourUp, -1);
        if (minDown.Width > 0 && minDown.Contains(screenX, screenY)) return (DateTimePickerPopupAction.MinuteDown, -1);
        if (minUp.Width > 0 && minUp.Contains(screenX, screenY)) return (DateTimePickerPopupAction.MinuteUp, -1);
        if (todayBtn.Contains(screenX, screenY)) return (DateTimePickerPopupAction.Today, -1);
        if (confirmBtn.Contains(screenX, screenY)) return (DateTimePickerPopupAction.Confirm, -1);

        var cells = GetCalendarDayCells();
        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i].Rect.Contains(screenX, screenY))
                return (DateTimePickerPopupAction.None, i);
        }

        return (DateTimePickerPopupAction.None, -1);
    }

    public void NavigateMonth(int deltaMonths)
    {
        _displayMonth = _displayMonth.AddMonths(deltaMonths);
        Invalidate();
    }

    public void SelectDatePart(DateTime date)
    {
        var combined = new DateTime(date.Year, date.Month, date.Day, _value.Hour, _value.Minute, _value.Second);
        SetValueInternal(combined, notify: true);
        _displayMonth = new DateTime(_value.Year, _value.Month, 1);
    }

    public void AdjustHours(int delta)
    {
        SetValueInternal(_value.AddHours(delta), notify: true);
    }

    public void AdjustMinutes(int delta)
    {
        SetValueInternal(_value.AddMinutes(delta), notify: true);
    }

    public void SetToday()
    {
        DateTime now = DateTime.Now;
        SetValueInternal(new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0), notify: true);
        _displayMonth = new DateTime(_value.Year, _value.Month, 1);
    }

    public bool IsDateAllowed(DateTime date)
    {
        if (_minDate.HasValue && date.Date < _minDate.Value.Date)
            return false;
        if (_maxDate.HasValue && date.Date > _maxDate.Value.Date)
            return false;
        return true;
    }

    private DateTime ClampDate(DateTime value)
    {
        if (_minDate.HasValue && value < _minDate.Value)
            value = _minDate.Value;
        if (_maxDate.HasValue && value > _maxDate.Value)
            value = _maxDate.Value;
        return value;
    }

    private void SetValueInternal(DateTime value, bool notify)
    {
        DateTime clamped = ClampDate(value);
        if (_value == clamped)
            return;

        _value = clamped;
        _displayMonth = new DateTime(_value.Year, _value.Month, 1);
        Invalidate();
        if (notify)
            OnValueChanged?.Invoke(_value);
    }

    public override void Dispose()
    {
        OnValueChanged = null;
        base.Dispose();
    }
}
