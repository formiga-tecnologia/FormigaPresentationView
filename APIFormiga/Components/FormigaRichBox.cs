using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using SkiaSharp;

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
    public float Opacity { get; set; } = 1f;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<string>? OnTextChanged { get; set; }
}

/// <summary>
/// Campo de texto prolongado multilinha (RichBox) com suporte a múltiplas linhas,
/// quebra de texto, seleção por mouse e teclado, e barra de rolagem vertical arrastável.
/// </summary>
public sealed class FormigaRichBox : FormigaView
{
    private string _text = string.Empty;
    private string _placeholder = "Digite um texto prolongado...";
    private int _caretIndex;
    private int _selectionAnchor;
    private float _scrollY;
    private float? _fontSize;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _fontColor;

    internal float LastTotalTextHeight { get; set; }
    internal float LastContentHeight { get; set; }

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
            _selectionAnchor = _caretIndex;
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
        set
        {
            _caretIndex = Math.Clamp(value, 0, _text.Length);
            _selectionAnchor = _caretIndex;
            Invalidate();
        }
    }

    public int SelectionAnchor => Math.Clamp(_selectionAnchor, 0, _text.Length);
    public int SelectionStart => Math.Min(SelectionAnchor, _caretIndex);
    public int SelectionEnd => Math.Max(SelectionAnchor, _caretIndex);
    public bool HasSelection => SelectionEnd > SelectionStart;
    public string SelectedText => HasSelection ? _text[SelectionStart..SelectionEnd] : string.Empty;

    public float MaxScrollY => Math.Max(0f, LastTotalTextHeight - Math.Max(1f, LastContentHeight));
    public bool HasVerticalScrollbar => MaxScrollY > 0.5f;

    public float ScrollY
    {
        get => _scrollY;
        set
        {
            float clamped = MaxScrollY > 0f ? Math.Clamp(value, 0f, MaxScrollY) : Math.Max(0f, value);
            if (MathF.Abs(_scrollY - clamped) < 0.01f) return;
            _scrollY = clamped;
            Invalidate();
        }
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
        _selectionAnchor = _caretIndex;
        _fontSize = options.FontSize;
        _cornerRadius = options.CornerRadius;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _fontColor = options.FontColor;
        Opacity = options.Opacity;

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

    /// <summary>Seleciona todo o texto do campo prolongado.</summary>
    public void SelectAll()
    {
        _selectionAnchor = 0;
        _caretIndex = _text.Length;
        Invalidate();
    }

    /// <summary>Limpa a seleção mantendo o cursor atual.</summary>
    public void ClearSelection()
    {
        if (_selectionAnchor == _caretIndex) return;
        _selectionAnchor = _caretIndex;
        Invalidate();
    }

    /// <summary>Posiciona o cursor e opcionalmente estende a seleção.</summary>
    public void SetCaretAndSelection(int index, bool extendSelection)
    {
        int clamped = Math.Clamp(index, 0, _text.Length);
        if (!extendSelection)
            _selectionAnchor = clamped;
        _caretIndex = clamped;
        Invalidate();
    }

    /// <summary>Apaga o trecho de texto selecionado.</summary>
    public bool DeleteSelection()
    {
        if (IsReadOnly || !HasSelection)
            return false;

        int start = SelectionStart;
        _text = _text.Remove(start, SelectionEnd - start);
        _caretIndex = start;
        _selectionAnchor = start;
        Invalidate();
        OnTextChanged?.Invoke(_text);
        return true;
    }

    /// <summary>Retângulo da trilha da barra de rolagem vertical do RichBox.</summary>
    public RectF GetVerticalScrollbarTrackRect()
    {
        if (!HasVerticalScrollbar)
            return new RectF(0, 0, 0, 0);

        return new RectF(Bounds.Right - 12f, Bounds.Y + 4f, 10f, Math.Max(16f, Bounds.Height - 8f));
    }

    /// <summary>Retângulo do thumb da barra de rolagem vertical do RichBox.</summary>
    public RectF GetVerticalScrollbarThumbRect()
    {
        if (!HasVerticalScrollbar)
            return new RectF(0, 0, 0, 0);

        RectF track = GetVerticalScrollbarTrackRect();
        float contentH = Math.Max(1f, LastContentHeight);
        float totalH = Math.Max(contentH, LastTotalTextHeight);
        float thumbH = Math.Clamp(track.Height * (contentH / totalH), 20f, track.Height);
        float travel = Math.Max(0f, track.Height - thumbH);
        float ratio = MaxScrollY > 0f ? Math.Clamp(_scrollY / MaxScrollY, 0f, 1f) : 0f;
        return new RectF(track.X + 2f, track.Y + (travel * ratio), Math.Max(4f, track.Width - 4f), thumbH);
    }

    /// <summary>Calcula o índice do caractere sob o ponto (localX, localY) em coordenadas de conteúdo.</summary>
    public int GetCharIndexAtPoint(float localX, float localY, FormigaTheme theme)
    {
        if (string.IsNullOrEmpty(_text))
            return 0;

        float fontSize = _fontSize ?? Style?.FontSize ?? 13.5f;
        string family = Style?.FontFamily ?? theme.Typography.FontFamily;
        using SKTypeface typeface = SKTypeface.FromFamilyName(family, SKFontStyle.Normal) ?? SKTypeface.Default;
        using var font = new SKFont(typeface, fontSize) { Subpixel = true };
        SKFontMetrics m = font.Metrics;
        float lineHeight = (m.Descent - m.Ascent) * 1.32f;

        const float padX = 10f;
        const float padY = 8f;
        float contentW = Math.Max(20f, Bounds.Width - padX * 2f - 12f);
        List<(string Line, int StartIdx, int EndIdx)> lines = WrapLines(_text, font, contentW);

        float relY = (localY - (Bounds.Y + padY)) + _scrollY;
        int lineIdx = Math.Clamp((int)MathF.Floor(relY / Math.Max(1f, lineHeight)), 0, Math.Max(0, lines.Count - 1));
        var (line, startIdx, endIdx) = lines[lineIdx];

        float textLeft = Bounds.X + padX;
        if (localX <= textLeft)
            return startIdx;

        float prevW = 0f;
        for (int i = 1; i <= line.Length; i++)
        {
            float currW = font.MeasureText(line[..i]);
            if (localX < textLeft + (prevW + currW) * 0.5f)
                return startIdx + i - 1;
            prevW = currW;
        }

        return endIdx;
    }

    /// <summary>Quebra o texto em linhas visuais com índices originais (compartilhado entre renderização e seleção).</summary>
    internal static List<(string Line, int StartIdx, int EndIdx)> WrapLines(string text, SKFont font, float maxWidth)
    {
        var result = new List<(string, int, int)>();
        if (string.IsNullOrEmpty(text))
        {
            result.Add((string.Empty, 0, 0));
            return result;
        }

        int pos = 0;
        while (pos <= text.Length)
        {
            int nextNewline = text.IndexOf('\n', pos);
            int segEnd = nextNewline < 0 ? text.Length : nextNewline;
            string paragraph = text[pos..segEnd];

            if (paragraph.Length == 0)
            {
                result.Add((string.Empty, pos, pos));
            }
            else
            {
                int localStart = 0;
                while (localStart < paragraph.Length)
                {
                    int localLen = paragraph.Length - localStart;
                    string slice = paragraph.Substring(localStart, localLen);
                    if (font.MeasureText(slice) <= maxWidth)
                    {
                        result.Add((slice, pos + localStart, pos + localStart + localLen));
                        break;
                    }

                    int fit = 1;
                    int lastSpace = -1;
                    for (int k = 1; k <= localLen; k++)
                    {
                        if (paragraph[localStart + k - 1] == ' ')
                            lastSpace = k;

                        if (font.MeasureText(paragraph.Substring(localStart, k)) > maxWidth)
                        {
                            fit = Math.Max(1, k - 1);
                            break;
                        }
                        fit = k;
                    }

                    if (lastSpace > 1 && lastSpace <= fit)
                        fit = lastSpace;

                    result.Add((paragraph.Substring(localStart, fit), pos + localStart, pos + localStart + fit));
                    localStart += fit;
                }
            }

            if (nextNewline < 0)
                break;

            pos = nextNewline + 1;
        }

        return result;
    }

    /// <summary>Insere texto na posição atual do cursor (substituindo a seleção ativa, se houver).</summary>
    public void InsertText(string? text)
    {
        if (IsReadOnly || string.IsNullOrEmpty(text))
            return;

        string clean = text.Replace("\r\n", "\n").Replace('\r', '\n');

        string working = _text;
        int pos = _caretIndex;
        if (HasSelection)
        {
            pos = SelectionStart;
            working = working.Remove(SelectionStart, SelectionEnd - SelectionStart);
        }

        int remaining = Math.Max(0, MaxLength - working.Length);
        if (remaining == 0)
            return;

        if (clean.Length > remaining)
            clean = clean[..remaining];

        _text = working.Insert(pos, clean);
        _caretIndex = pos + clean.Length;
        _selectionAnchor = _caretIndex;
        Invalidate();
        OnTextChanged?.Invoke(_text);
    }

    /// <summary>Insere uma quebra de linha na posição do cursor.</summary>
    public void InsertNewLine() => InsertText("\n");

    /// <summary>Remove a seleção ativa ou o caractere imediatamente antes do cursor.</summary>
    public void Backspace()
    {
        if (IsReadOnly || _text.Length == 0)
            return;

        if (HasSelection)
        {
            DeleteSelection();
            return;
        }

        if (_caretIndex <= 0)
            return;

        _text = _text.Remove(_caretIndex - 1, 1);
        _caretIndex--;
        _selectionAnchor = _caretIndex;
        Invalidate();
        OnTextChanged?.Invoke(_text);
    }

    /// <summary>Remove a seleção ativa ou o caractere imediatamente após o cursor.</summary>
    public void Delete()
    {
        if (IsReadOnly)
            return;

        if (HasSelection)
        {
            DeleteSelection();
            return;
        }

        if (_caretIndex >= _text.Length)
            return;

        _text = _text.Remove(_caretIndex, 1);
        _selectionAnchor = _caretIndex;
        Invalidate();
        OnTextChanged?.Invoke(_text);
    }

    public void MoveCaretLeft(bool extendSelection = false)
    {
        if (!extendSelection && HasSelection)
        {
            SetCaretAndSelection(SelectionStart, extendSelection: false);
            return;
        }
        SetCaretAndSelection(Math.Max(0, _caretIndex - 1), extendSelection);
    }

    public void MoveCaretRight(bool extendSelection = false)
    {
        if (!extendSelection && HasSelection)
        {
            SetCaretAndSelection(SelectionEnd, extendSelection: false);
            return;
        }
        SetCaretAndSelection(Math.Min(_text.Length, _caretIndex + 1), extendSelection);
    }

    public void MoveCaretHome(bool extendSelection = false)
    {
        int lineStart = _text.LastIndexOf('\n', Math.Max(0, _caretIndex - 1));
        SetCaretAndSelection(lineStart < 0 ? 0 : lineStart + 1, extendSelection);
    }

    public void MoveCaretEnd(bool extendSelection = false)
    {
        int lineEnd = _text.IndexOf('\n', _caretIndex);
        SetCaretAndSelection(lineEnd < 0 ? _text.Length : lineEnd, extendSelection);
    }

    public void MoveCaretUp(bool extendSelection = false)
    {
        int currentLineStart = _caretIndex > 0 ? _text.LastIndexOf('\n', _caretIndex - 1) + 1 : 0;
        if (currentLineStart == 0)
        {
            SetCaretAndSelection(0, extendSelection);
            return;
        }

        int col = _caretIndex - currentLineStart;
        int prevLineEnd = currentLineStart - 1;
        int prevLineStart = prevLineEnd > 0 ? _text.LastIndexOf('\n', prevLineEnd - 1) + 1 : 0;
        int prevLineLen = prevLineEnd - prevLineStart;
        SetCaretAndSelection(prevLineStart + Math.Min(col, prevLineLen), extendSelection);
    }

    public void MoveCaretDown(bool extendSelection = false)
    {
        int currentLineStart = _caretIndex > 0 ? _text.LastIndexOf('\n', _caretIndex - 1) + 1 : 0;
        int col = _caretIndex - currentLineStart;
        int nextBreak = _text.IndexOf('\n', _caretIndex);
        if (nextBreak < 0)
        {
            SetCaretAndSelection(_text.Length, extendSelection);
            return;
        }

        int nextLineStart = nextBreak + 1;
        int nextLineEnd = _text.IndexOf('\n', nextLineStart);
        if (nextLineEnd < 0) nextLineEnd = _text.Length;
        int nextLineLen = nextLineEnd - nextLineStart;
        SetCaretAndSelection(nextLineStart + Math.Min(col, nextLineLen), extendSelection);
    }

    /// <summary>Rola o texto verticalmente pelo deslocamento informado.</summary>
    public void ScrollBy(float deltaY)
    {
        ScrollY = _scrollY + deltaY;
    }

    public override void Dispose()
    {
        OnTextChanged = null;
        base.Dispose();
    }
}
