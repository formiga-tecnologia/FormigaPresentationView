namespace FormigaPresentationView.APIFormiga.Layout;

/// <summary>Ponto 2D no plano cartesiano (X horizontal, Y vertical).</summary>
public readonly record struct PointF(float X, float Y)
{
    public static PointF Zero => new(0, 0);
}

/// <summary>Dimensão 2D (Largura e Altura).</summary>
public readonly record struct SizeF(float Width, float Height)
{
    public static SizeF Zero => new(0, 0);
}

/// <summary>Retângulo no plano cartesiano com origem (X, Y) e dimensões (Width, Height).</summary>
public readonly record struct RectF(float X, float Y, float Width, float Height)
{
    public float Left => X;
    public float Top => Y;
    public float Right => X + Width;
    public float Bottom => Y + Height;
    public float CenterX => X + (Width * 0.5f);
    public float CenterY => Y + (Height * 0.5f);

    public bool Contains(float px, float py) =>
        px >= X && px <= Right && py >= Y && py <= Bottom;

    public bool Contains(PointF point) => Contains(point.X, point.Y);

    public RectF Deflate(Thickness thickness)
    {
        float w = Math.Max(0, Width - thickness.Left - thickness.Right);
        float h = Math.Max(0, Height - thickness.Top - thickness.Bottom);
        return new RectF(X + thickness.Left, Y + thickness.Top, w, h);
    }
}

/// <summary>Margens ou espaçamentos internos (Esquerda, Topo, Direita, Base).</summary>
public readonly record struct Thickness(float Left, float Top, float Right, float Bottom)
{
    public static Thickness Zero => new(0, 0, 0, 0);

    public Thickness(float uniform) : this(uniform, uniform, uniform, uniform) { }

    public Thickness(float horizontal, float vertical) : this(horizontal, vertical, horizontal, vertical) { }

    public float Horizontal => Left + Right;
    public float Vertical => Top + Bottom;
}

/// <summary>Alinhamento horizontal de um componente dentro do contêiner.</summary>
public enum HorizontalAlignment
{
    /// <summary>Usa posição absoluta X (a partir da esquerda).</summary>
    Left,
    /// <summary>Centraliza horizontalmente no contêiner (X atua como deslocamento opcional).</summary>
    Center,
    /// <summary>Alinha à direita do contêiner (X atua como deslocamento opcional).</summary>
    Right,
    /// <summary>Expande para preencher toda a largura disponível respeitando margens.</summary>
    Stretch
}

/// <summary>Alinhamento vertical de um componente dentro do contêiner.</summary>
public enum VerticalAlignment
{
    /// <summary>Usa posição absoluta Y (a partir do topo).</summary>
    Top,
    /// <summary>Centraliza verticalmente no contêiner (Y atua como deslocamento opcional).</summary>
    Center,
    /// <summary>Alinha à base do contêiner (Y atua como deslocamento opcional).</summary>
    Bottom,
    /// <summary>Expande para preencher toda a altura disponível respeitando margens.</summary>
    Stretch
}

/// <summary>Alinhamento interno do texto dentro de um componente.</summary>
public enum TextAlignment
{
    Left,
    Center,
    Right
}
