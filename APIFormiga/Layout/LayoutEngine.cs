namespace FormigaPresentationView.APIFormiga.Layout;

/// <summary>
/// Motor de layout responsável por calcular os retângulos finais (Bounds) dos componentes
/// com base em coordenadas cartesianas, alinhamentos, margens e redimensionamento responsivo.
/// </summary>
public sealed class LayoutEngine
{
    /// <summary>
    /// Calcula o retângulo final de um componente dentro da área útil do contêiner.
    /// </summary>
    public RectF CalculateBounds(RectF containerRect, LayoutConfig config, SizeF? measuredContentSize = null)
    {
        float availW = Math.Max(0f, containerRect.Width - config.Margin.Horizontal);
        float availH = Math.Max(0f, containerRect.Height - config.Margin.Vertical);

        float width = config.Width;
        float height = config.Height;

        if (config.AutoSize && measuredContentSize.HasValue)
        {
            width = measuredContentSize.Value.Width + config.Padding.Horizontal;
            height = measuredContentSize.Value.Height + config.Padding.Vertical;
        }

        if (config.WidthPercent.HasValue)
            width = availW * Math.Clamp(config.WidthPercent.Value, 0f, 1f);

        if (config.HeightPercent.HasValue)
            height = availH * Math.Clamp(config.HeightPercent.Value, 0f, 1f);

        if (config.HorizontalAlignment == HorizontalAlignment.Stretch)
            width = availW;

        if (config.VerticalAlignment == VerticalAlignment.Stretch)
            height = availH;

        width = Math.Max(config.MinWidth, width);
        height = Math.Max(config.MinHeight, height);

        if (config.MaxWidth.HasValue)
            width = Math.Min(config.MaxWidth.Value, width);

        if (config.MaxHeight.HasValue)
            height = Math.Min(config.MaxHeight.Value, height);

        float offsetX = config.XPercent.HasValue ? (availW * config.XPercent.Value) + config.X : config.X;
        float offsetY = config.YPercent.HasValue ? (availH * config.YPercent.Value) + config.Y : config.Y;

        float x = config.HorizontalAlignment switch
        {
            HorizontalAlignment.Center => containerRect.X + config.Margin.Left + ((availW - width) * 0.5f) + offsetX,
            HorizontalAlignment.Right => containerRect.Right - config.Margin.Right - width + offsetX,
            HorizontalAlignment.Stretch => containerRect.X + config.Margin.Left,
            _ => containerRect.X + config.Margin.Left + offsetX
        };

        float y = config.VerticalAlignment switch
        {
            VerticalAlignment.Center => containerRect.Y + config.Margin.Top + ((availH - height) * 0.5f) + offsetY,
            VerticalAlignment.Bottom => containerRect.Bottom - config.Margin.Bottom - height + offsetY,
            VerticalAlignment.Stretch => containerRect.Y + config.Margin.Top,
            _ => containerRect.Y + config.Margin.Top + offsetY
        };

        return new RectF(x, y, Math.Max(0f, width), Math.Max(0f, height));
    }

    /// <summary>
    /// Garante que uma janela interna (child page com Outside = false) permaneça
    /// totalmente contida dentro dos limites da janela pai.
    /// </summary>
    public RectF ClampInsideParent(RectF childRect, RectF parentClientRect)
    {
        float clampedW = Math.Min(childRect.Width, Math.Max(160f, parentClientRect.Width));
        float clampedH = Math.Min(childRect.Height, Math.Max(80f, parentClientRect.Height));

        float maxX = Math.Max(parentClientRect.X, parentClientRect.Right - clampedW);
        float maxY = Math.Max(parentClientRect.Y, parentClientRect.Bottom - clampedH);

        float x = Math.Clamp(childRect.X, parentClientRect.X, maxX);
        float y = Math.Clamp(childRect.Y, parentClientRect.Y, maxY);

        return new RectF(x, y, clampedW, clampedH);
    }
}
