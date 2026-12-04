using System.Globalization;
using System.Text;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Tipo de entrada suportado pelo componente <see cref="FormigaInput"/>.</summary>
public enum InputType
{
    /// <summary>Texto livre de linha única.</summary>
    Text,
    /// <summary>Entrada numérica com validação e controles de incremento/decremento.</summary>
    Numeric,
    /// <summary>Entrada de data no formato DD/MM/AAAA com formatação automática.</summary>
    Date,
    /// <summary>Entrada de senha mascarada com opção de exibir/ocultar caracteres.</summary>
    Password
}

/// <summary>Opções de criação de um campo de entrada via API <c>CreateInput</c> ou <c>CreateTextBox</c>.</summary>
public sealed class InputOptions
{
    public InputType InputType { get; set; } = InputType.Text;
    public string Value { get; set; } = string.Empty;
    public string Placeholder { get; set; } = string.Empty;
    public int MaxLength { get; set; } = 256;
    public double? MinValue { get; set; }
    public double? MaxValue { get; set; }
    public double Step { get; set; } = 1d;
    public bool AllowDecimals { get; set; } = true;
    public bool ShowPasswordToggle { get; set; } = true;
    public bool IsReadOnly { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 220f;
    public float Height { get; set; } = 34f;
    public float? FontSize { get; set; }
    public float? CornerRadius { get; set; }
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? FontColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<string>? OnValueChanged { get; set; }
}

/// <summary>
/// Campo de entrada de linha única com suporte aos modos Texto, Numérico, Data (DD/MM/AAAA) e Senha.
/// </summary>
public class FormigaInput : FormigaView
{
    private InputType _inputType = InputType.Text;
    private string _value = string.Empty;
    private string _placeholder = string.Empty;
    private int _caretIndex;
    private bool _isPasswordVisible;
    private float? _fontSize;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _fontColor;

    public override bool CanFocus => true;

    public InputType InputType
    {
        get => _inputType;
        set { _inputType = value; Invalidate(); }
    }

    /// <summary>Valor textual atual do campo.</summary>
    public string Value
    {
        get => _value;
        set
        {
            string normalized = SanitizeValue(value ?? string.Empty);
            if (_value == normalized) return;
            _value = normalized;
            _caretIndex = Math.Clamp(_caretIndex, 0, _value.Length);
            Invalidate();
            OnValueChanged?.Invoke(_value);
        }
    }

    /// <summary>Alias conveniente para <see cref="Value"/>.</summary>
    public string Text
    {
        get => Value;
        set => Value = value;
    }

    public string Placeholder
    {
        get => _placeholder;
        set { _placeholder = value ?? string.Empty; Invalidate(); }
    }

    public int MaxLength { get; set; } = 256;
    public double? MinValue { get; set; }
    public double? MaxValue { get; set; }
    public double Step { get; set; } = 1d;
    public bool AllowDecimals { get; set; } = true;
    public bool ShowPasswordToggle { get; set; } = true;
    public bool IsReadOnly { get; set; }

    public int CaretIndex
    {
        get => _caretIndex;
        set { _caretIndex = Math.Clamp(value, 0, _value.Length); Invalidate(); }
    }

    /// <summary>Quando verdadeiro no modo Senha, revela os caracteres digitados.</summary>
    public bool IsPasswordVisible
    {
        get => _isPasswordVisible;
        set { if (_isPasswordVisible == value) return; _isPasswordVisible = value; Invalidate(); }
    }

    public float? FontSize
    {
        get => _fontSize;
        set { _fontSize = value; Invalidate(); }
    }

    public float? CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; Invalidate(); }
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

    public FormigaColor? FontColor
    {
        get => _fontColor;
        set { _fontColor = value; Invalidate(); }
    }

    /// <summary>Evento disparado quando o valor do campo é alterado.</summary>
    public new event Action<string>? OnValueChanged;

    public FormigaInput(InputOptions? options = null)
    {
        if (options is null)
            return;

        _inputType = options.InputType;
        MaxLength = Math.Max(1, options.MaxLength);
        MinValue = options.MinValue;
        MaxValue = options.MaxValue;
        Step = options.Step <= 0d ? 1d : options.Step;
        AllowDecimals = options.AllowDecimals;
        ShowPasswordToggle = options.ShowPasswordToggle;
        IsReadOnly = options.IsReadOnly;
        _placeholder = string.IsNullOrEmpty(options.Placeholder)
            ? DefaultPlaceholderFor(options.InputType)
            : options.Placeholder;
        _value = SanitizeValue(options.Value ?? string.Empty);
        _caretIndex = _value.Length;
        _fontSize = options.FontSize;
        _cornerRadius = options.CornerRadius;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _fontColor = options.FontColor;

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

    /// <summary>Retorna o texto pronto para exibição (mascarado com '•' no modo Senha).</summary>
    public string GetDisplayText()
    {
        if (_inputType == InputType.Password && !_isPasswordVisible)
            return new string('•', _value.Length);

        return _value;
    }

    /// <summary>Tenta converter o valor atual em número (útil para <see cref="InputType.Numeric"/>).</summary>
    public bool TryGetNumericValue(out double numericValue) =>
        double.TryParse(_value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out numericValue);

    /// <summary>Tenta converter o valor atual em data DD/MM/AAAA (útil para <see cref="InputType.Date"/>).</summary>
    public bool TryGetDateValue(out DateTime date) =>
        DateTime.TryParseExact(_value, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>Insere texto na posição atual do cursor respeitando o <see cref="InputType"/>.</summary>
    public void InsertText(string? text)
    {
        if (IsReadOnly || string.IsNullOrEmpty(text))
            return;

        if (_inputType == InputType.Date)
        {
            string digits = ExtractDigits(_value + text);
            if (digits.Length > 8)
                digits = digits[..8];
            string formatted = FormatDateDigits(digits);
            SetValueInternal(formatted, formatted.Length);
            return;
        }

        var filtered = new StringBuilder();
        foreach (char ch in text)
        {
            if (char.IsControl(ch))
                continue;

            if (_inputType == InputType.Numeric)
            {
                bool isDigit = char.IsDigit(ch);
                bool isMinus = ch == '-' && _caretIndex == 0 && !_value.Contains('-');
                bool isDecimal = AllowDecimals && (ch == '.' || ch == ',') && !_value.Contains('.') && !_value.Contains(',');
                if (!isDigit && !isMinus && !isDecimal)
                    continue;
            }

            filtered.Append(ch);
        }

        if (filtered.Length == 0)
            return;

        int maxAllowed = Math.Max(0, MaxLength - _value.Length);
        if (maxAllowed == 0)
            return;

        string toInsert = filtered.Length > maxAllowed ? filtered.ToString(0, maxAllowed) : filtered.ToString();
        string updated = _value.Insert(_caretIndex, toInsert);
        SetValueInternal(updated, _caretIndex + toInsert.Length);
    }

    /// <summary>Apaga o caractere imediatamente antes do cursor.</summary>
    public void Backspace()
    {
        if (IsReadOnly || _caretIndex <= 0 || _value.Length == 0)
            return;

        if (_inputType == InputType.Date)
        {
            string digits = ExtractDigits(_value);
            if (digits.Length > 0)
            {
                digits = digits[..^1];
                string formatted = FormatDateDigits(digits);
                SetValueInternal(formatted, formatted.Length);
            }
            return;
        }

        string updated = _value.Remove(_caretIndex - 1, 1);
        SetValueInternal(updated, _caretIndex - 1);
    }

    /// <summary>Apaga o caractere imediatamente após o cursor.</summary>
    public void Delete()
    {
        if (IsReadOnly || _caretIndex >= _value.Length)
            return;

        string updated = _value.Remove(_caretIndex, 1);
        SetValueInternal(updated, _caretIndex);
    }

    public void MoveCaretLeft() => CaretIndex = Math.Max(0, _caretIndex - 1);
    public void MoveCaretRight() => CaretIndex = Math.Min(_value.Length, _caretIndex + 1);
    public void MoveCaretHome() => CaretIndex = 0;
    public void MoveCaretEnd() => CaretIndex = _value.Length;

    /// <summary>Incrementa o valor numérico em <see cref="Step"/>.</summary>
    public void IncrementNumeric()
    {
        if (IsReadOnly || _inputType != InputType.Numeric) return;
        double current = TryGetNumericValue(out double v) ? v : (MinValue ?? 0d);
        double next = current + Step;
        if (MaxValue.HasValue) next = Math.Min(MaxValue.Value, next);
        if (MinValue.HasValue) next = Math.Max(MinValue.Value, next);
        string formatted = AllowDecimals && Math.Abs(next % 1) > 0.0001
            ? next.ToString("0.##", CultureInfo.InvariantCulture)
            : Math.Round(next).ToString("0", CultureInfo.InvariantCulture);
        SetValueInternal(formatted, formatted.Length);
    }

    /// <summary>Decrementa o valor numérico em <see cref="Step"/>.</summary>
    public void DecrementNumeric()
    {
        if (IsReadOnly || _inputType != InputType.Numeric) return;
        double current = TryGetNumericValue(out double v) ? v : (MinValue ?? 0d);
        double next = current - Step;
        if (MinValue.HasValue) next = Math.Max(MinValue.Value, next);
        if (MaxValue.HasValue) next = Math.Min(MaxValue.Value, next);
        string formatted = AllowDecimals && Math.Abs(next % 1) > 0.0001
            ? next.ToString("0.##", CultureInfo.InvariantCulture)
            : Math.Round(next).ToString("0", CultureInfo.InvariantCulture);
        SetValueInternal(formatted, formatted.Length);
    }

    /// <summary>Alterna a visibilidade de caracteres no modo Senha.</summary>
    public void TogglePasswordVisibility()
    {
        if (_inputType == InputType.Password)
            IsPasswordVisible = !IsPasswordVisible;
    }

    /// <summary>Retângulo do botão de exibir/ocultar senha (quando <see cref="InputType.Password"/>).</summary>
    public RectF GetPasswordToggleRect()
    {
        if (_inputType != InputType.Password || !ShowPasswordToggle)
            return new RectF(0, 0, 0, 0);

        float size = Math.Min(26f, Math.Max(18f, Bounds.Height - 6f));
        return new RectF(Bounds.Right - size - 5f, Bounds.Y + (Bounds.Height - size) * 0.5f, size, size);
    }

    /// <summary>Retângulo do botão superior '+' (incremento) no modo Numérico.</summary>
    public RectF GetNumericUpRect()
    {
        if (_inputType != InputType.Numeric)
            return new RectF(0, 0, 0, 0);

        float w = 22f;
        float h = (Bounds.Height - 4f) * 0.5f;
        return new RectF(Bounds.Right - w - 2f, Bounds.Y + 2f, w, h);
    }

    /// <summary>Retângulo do botão inferior '−' (decremento) no modo Numérico.</summary>
    public RectF GetNumericDownRect()
    {
        if (_inputType != InputType.Numeric)
            return new RectF(0, 0, 0, 0);

        float w = 22f;
        float h = (Bounds.Height - 4f) * 0.5f;
        return new RectF(Bounds.Right - w - 2f, Bounds.Y + 2f + h, w, h);
    }

    private void SetValueInternal(string next, int nextCaret)
    {
        bool changed = _value != next;
        _value = next;
        _caretIndex = Math.Clamp(nextCaret, 0, _value.Length);
        Invalidate();
        if (changed)
            OnValueChanged?.Invoke(_value);
    }

    private string SanitizeValue(string raw)
    {
        if (_inputType == InputType.Date)
        {
            string digits = ExtractDigits(raw);
            if (digits.Length > 8) digits = digits[..8];
            return FormatDateDigits(digits);
        }

        if (_inputType == InputType.Numeric)
        {
            var sb = new StringBuilder();
            bool hasDot = false;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (char.IsDigit(c)) sb.Append(c);
                else if (c == '-' && sb.Length == 0) sb.Append(c);
                else if (AllowDecimals && (c == '.' || c == ',') && !hasDot)
                {
                    sb.Append(c);
                    hasDot = true;
                }
            }
            string num = sb.ToString();
            return num.Length > MaxLength ? num[..MaxLength] : num;
        }

        return raw.Length > MaxLength ? raw[..MaxLength] : raw;
    }

    private static string ExtractDigits(string s)
    {
        var sb = new StringBuilder(8);
        foreach (char c in s)
        {
            if (char.IsDigit(c))
                sb.Append(c);
        }
        return sb.ToString();
    }

    private static string FormatDateDigits(string digits)
    {
        if (digits.Length <= 2) return digits;
        if (digits.Length <= 4) return $"{digits[..2]}/{digits[2..]}";
        return $"{digits[..2]}/{digits[2..4]}/{digits[4..]}";
    }

    private static string DefaultPlaceholderFor(InputType type) => type switch
    {
        InputType.Numeric => "0",
        InputType.Date => "DD/MM/AAAA",
        InputType.Password => "••••••••",
        _ => "Digite aqui..."
    };

    public override void Dispose()
    {
        OnValueChanged = null;
        base.Dispose();
    }
}

/// <summary>
/// Caixa de texto padrão de linha única (especialização direta de <see cref="FormigaInput"/> em modo Texto).
/// </summary>
public sealed class FormigaTextBox : FormigaInput
{
    public FormigaTextBox(InputOptions? options = null)
        : base(PrepareOptions(options))
    {
    }

    private static InputOptions PrepareOptions(InputOptions? options)
    {
        InputOptions prepared = options ?? new InputOptions();
        prepared.InputType = InputType.Text;
        return prepared;
    }
}
