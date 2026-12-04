namespace FormigaPresentationView.APIFormiga.Layout;

/// <summary>
/// Configuração completa de posicionamento cartesiano (X, Y), dimensões,
/// alinhamento, margens, espaçamentos e responsividade de um componente.
/// </summary>
public sealed class LayoutConfig
{
    /// <summary>Posição X no plano cartesiano (ou deslocamento quando alinhado).</summary>
    public float X { get; set; }

    /// <summary>Posição Y no plano cartesiano (ou deslocamento quando alinhado).</summary>
    public float Y { get; set; }

    /// <summary>Posição X relativa à largura disponível do contêiner (ex.: 0.5f = 50%).</summary>
    public float? XPercent { get; set; }

    /// <summary>Posição Y relativa à altura disponível do contêiner (ex.: 0.5f = 50%).</summary>
    public float? YPercent { get; set; }

    /// <summary>Largura desejada em pixels lógicos.</summary>
    public float Width { get; set; } = 120f;

    /// <summary>Altura desejada em pixels lógicos.</summary>
    public float Height { get; set; } = 36f;

    /// <summary>Largura relativa ao contêiner (0..1). Quando definida, ativa redimensionamento responsivo.</summary>
    public float? WidthPercent { get; set; }

    /// <summary>Altura relativa ao contêiner (0..1). Quando definida, ativa redimensionamento responsivo.</summary>
    public float? HeightPercent { get; set; }

    /// <summary>Largura mínima ao redimensionar automaticamente.</summary>
    public float MinWidth { get; set; } = 0f;

    /// <summary>Altura mínima ao redimensionar automaticamente.</summary>
    public float MinHeight { get; set; } = 0f;

    /// <summary>Largura máxima (null = sem limite).</summary>
    public float? MaxWidth { get; set; }

    /// <summary>Altura máxima (null = sem limite).</summary>
    public float? MaxHeight { get; set; }

    /// <summary>Alinhamento horizontal no contêiner.</summary>
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;

    /// <summary>Alinhamento vertical no contêiner.</summary>
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;

    /// <summary>Margem externa ao redor do componente.</summary>
    public Thickness Margin { get; set; } = Thickness.Zero;

    /// <summary>Espaçamento interno do componente.</summary>
    public Thickness Padding { get; set; } = new(12f, 8f);

    /// <summary>Quando verdadeiro, permite ao componente ajustar suas dimensões ao conteúdo.</summary>
    public bool AutoSize { get; set; }
}
