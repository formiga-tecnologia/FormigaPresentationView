using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Opções de criação do campo prolongado multilinha via API <c>CreateRichBox</c>.</summary>
public sealed class RichBoxOptions
{
    public string Text { get; set; } = string.Empty;
    public string Placeholder { get; set; } = "Digite um texto prolongado...";
    public bool IsReadOnly { get; set; }
    public int MaxLength { get; set; } = 8192;
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 340f;
    public float Height { get; set; } = 120f;
    public float? FontSize { get; set; }
    public float? CornerRadius { get; set; }
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? FontColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<string>? OnTextChanged { get; set; }
}

/// <summary>
/// Campo de texto prolongado multilinha (RichBox) com suporte a múltiplas linhas,
/// quebra de texto, navegação por teclado e rolagem vertical automática.
/// </summary>
public sealed class FormigaRichBox : FormigaView
{
    private string _text = string.Empty;
    private string _placeholder = "Digite um texto prolongado...";
    private int _caretIndex;
    private float _scrollY;
    private float? _fontSize;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _fontColor;

    public override bool CanFocus => true;

    public string Text
    {
        get => _text;
        set
        {
            string normalized = (value ?? string.Empty).Replace("\r\n", "\n");
            if (normalized.Length > MaxLength)
                normalized = normalized[..MaxLength];
            if (_text == normalized)
                return;

            _text = normalized;
            _caretIndex = Math.Clamp(_caretIndex, 0, _text.Length);
            Invalidate();
            OnTextChanged?.Invoke(_text);
        }
    }

    public string Placeholder
    {
        get => _placeholder;
        set { _placeholder = value ?? string.Empty; Invalidate(); }
    }

    public bool IsReadOnly { get; set; }
    public int MaxLength { get; set; } = 8192;

    public int CaretIndex
    {
        get => _caretIndex;
        set { _caretIndex = Math.Clamp(value, 0, _text.Length); Invalidate(); }
    }

    public float ScrollY
    {
        get => _scrollY;
        set { _scrollY = Math.Max(0f, value); Invalidate(); }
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

    /// <summary>Evento disparado sempre que o conteúdo do campo prolongado muda.</summary>
    public event Action<string>? OnTextChanged;

    public FormigaRichBox(RichBoxOptions? options = null)
    {
        if (options is null)
            return;

        MaxLength = Math.Max(1, options.MaxLength);
        IsReadOnly = options.IsReadOnly;
        _placeholder = options.Placeholder;
        _text = (options.Text ?? string.Empty).Replace("\r\n", "\n");
        if (_text.Length > MaxLength)
            _text = _text[..MaxLength];
        _caretIndex = _text.Length;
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

        if (options.OnTextChanged is not null)
            OnTextChanged += options.OnTextChanged;
    }

    /// <summary>Insere texto na posição atual do cursor.</summary>
    public void InsertText(string? text)
    {
        if (IsReadOnly || string.IsNullOrEmpty(text))
            return;

        string clean = text.Replace("\r\n", "\n").Replace('\r', '\n');
        int remaining = Math.Max(0, MaxLength - _text.Length);
        if (remaining == 0)
            return;

        if (clean.Length > remaining)
            clean = clean[..remaining];

        _text = _text.Insert(_caretIndex, clean);
        _caretIndex += clean.Length;
        Invalidate();
        OnTextChanged?.Invoke(_text);
    }

    /// <summary>Insere uma quebra de linha na posição do cursor.</summary>
    public void InsertNewLine() => InsertText("\n");

    /// <summary>Remove o caractere imediatamente antes do cursor.</summary>
    public void Backspace()
    {
        if (IsReadOnly || _caretIndex <= 0 || _text.Length == 0)
            return;

        _text = _text.Remove(_caretIndex - 1, 1);
        _caretIndex--;
        Invalidate();
        OnTextChanged?.Invoke(_text);
    }

    /// <summary>Remove o caractere imediatamente após o cursor.</summary>
    public void Delete()
    {
        if (IsReadOnly || _caretIndex >= _text.Length)
            return;

        _text = _text.Remove(_caretIndex, 1);
        Invalidate();
        OnTextChanged?.Invoke(_text);
    }

    public void MoveCaretLeft() => CaretIndex = Math.Max(0, _caretIndex - 1);
    public void MoveCaretRight() => CaretIndex = Math.Min(_text.Length, _caretIndex + 1);

    public void MoveCaretHome()
    {
        int lineStart = _text.LastIndexOf('\n', Math.Max(0, _caretIndex - 1));
        CaretIndex = lineStart < 0 ? 0 : lineStart + 1;
    }

    public void MoveCaretEnd()
    {
        int lineEnd = _text.IndexOf('\n', _caretIndex);
        CaretIndex = lineEnd < 0 ? _text.Length : lineEnd;
    }

    public void MoveCaretUp()
    {
        int currentLineStart = _caretIndex > 0 ? _text.LastIndexOf('\n', _caretIndex - 1) + 1 : 0;
        if (currentLineStart == 0)
        {
            CaretIndex = 0;
            return;
        }

        int col = _caretIndex - currentLineStart;
        int prevLineEnd = currentLineStart - 1;
        int prevLineStart = prevLineEnd > 0 ? _text.LastIndexOf('\n', prevLineEnd - 1) + 1 : 0;
        int prevLineLen = prevLineEnd - prevLineStart;
        CaretIndex = prevLineStart + Math.Min(col, prevLineLen);
    }

    public void MoveCaretDown()
    {
        int currentLineStart = _caretIndex > 0 ? _text.LastIndexOf('\n', _caretIndex - 1) + 1 : 0;
        int col = _caretIndex - currentLineStart;
        int nextBreak = _text.IndexOf('\n', _caretIndex);
        if (nextBreak < 0)
        {
            CaretIndex = _text.Length;
            return;
        }

        int nextLineStart = nextBreak + 1;
        int nextLineEnd = _text.IndexOf('\n', nextLineStart);
        if (nextLineEnd < 0) nextLineEnd = _text.Length;
        int nextLineLen = nextLineEnd - nextLineStart;
        CaretIndex = nextLineStart + Math.Min(col, nextLineLen);
    }

    /// <summary>Rola o texto verticalmente pelo deslocamento informado.</summary>
    public void ScrollBy(float deltaY)
    {
        _scrollY = Math.Max(0f, _scrollY + deltaY);
        Invalidate();
    }

    public override void Dispose()
    {
        OnTextChanged = null;
        base.Dispose();
    }
}
