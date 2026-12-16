using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.Rendering;

public sealed partial class SkiaRenderer
{
    private void DrawChart(SKCanvas canvas, FormigaChart chart, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(chart);

        float radius = chart.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        FormigaColor bg = chart.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#222631") : FormigaColor.White);
        FormigaColor border = chart.IsFocused
            ? theme.AccentColor
            : (chart.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor);
        FormigaColor gridCol = chart.GridLineColor ?? theme.SurfaceBorderColor.WithAlpha(110);
        FormigaColor axisCol = chart.AxisColor ?? theme.MutedTextColor.WithAlpha(185);
        FormigaColor fg = chart.TextColor ?? style?.ForegroundColor ?? theme.TextColor;

        SKRect rect = ToSKRect(chart.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        canvas.Save();
        canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);

        using var titleFont = CreateFont(theme.Typography.FontFamily, 14f, bold: true);
        using var axisFont = CreateFont(theme.Typography.FontFamily, 11f, bold: false);
        using var labelFont = CreateFont(theme.Typography.FontFamily, 11f, bold: true);

        float topPad = 12f;
        if (!string.IsNullOrWhiteSpace(chart.Title))
        {
            using var titlePaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
            SKFontMetrics tm = titleFont.Metrics;
            canvas.DrawText(chart.Title, rect.Left + 14f, rect.Top + 10f - tm.Ascent, SKTextAlign.Left, titleFont, titlePaint);
            topPad = 36f;
        }

        var hitRegions = new List<ChartElementHitRegion>();
        IReadOnlyList<ChartDataPoint> data = chart.FilteredData;

        if (data.Count == 0)
        {
            using var emptyPaint = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true };
            SKFontMetrics em = titleFont.Metrics;
            canvas.DrawText(chart.EmptyText, rect.MidX, rect.MidY - (em.Ascent + em.Descent) * 0.5f, SKTextAlign.Center, titleFont, emptyPaint);
            chart.UpdateHitRegions(hitRegions);
        }
        else
        {
            switch (chart.ChartType)
            {
                case ChartType.Pie:
                    DrawPieChart(canvas, chart, rect, topPad, fg, theme, axisFont, labelFont, hitRegions);
                    break;
                case ChartType.Line:
                    DrawLineChart(canvas, chart, rect, topPad, fg, gridCol, axisCol, theme, axisFont, labelFont, hitRegions);
                    break;
                case ChartType.Scatter:
                    DrawScatterChart(canvas, chart, rect, topPad, fg, gridCol, axisCol, theme, axisFont, labelFont, hitRegions);
                    break;
                default:
                    DrawBarChart(canvas, chart, rect, topPad, fg, gridCol, axisCol, theme, axisFont, labelFont, hitRegions);
                    break;
            }

            chart.UpdateHitRegions(hitRegions);

            // Tooltip flutuante ao passar o mouse sobre um elemento
            if (chart.ShowTooltipOnHover && chart.HoveredElementIndex >= 0)
            {
                ChartElementHitRegion? hovered = hitRegions.FirstOrDefault(h => h.FilteredIndex == chart.HoveredElementIndex);
                if (hovered is not null)
                    DrawChartTooltip(canvas, chart, hovered, rect, theme, axisFont, labelFont);
            }
        }

        canvas.Restore();

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = chart.IsFocused ? 1.6f : (style?.BorderWidth ?? 1.1f),
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);
    }

    private void DrawBarChart(
        SKCanvas canvas,
        FormigaChart chart,
        SKRect rect,
        float topPad,
        FormigaColor fg,
        FormigaColor gridCol,
        FormigaColor axisCol,
        FormigaTheme theme,
        SKFont axisFont,
        SKFont labelFont,
        List<ChartElementHitRegion> hits)
    {
        IReadOnlyList<ChartDataPoint> data = chart.FilteredData;
        float leftPad = 52f;
        float rightPad = 18f;
        float bottomPad = string.IsNullOrWhiteSpace(chart.XAxisLabel) ? 38f : 52f;

        SKRect plot = new(rect.Left + leftPad, rect.Top + topPad + 8f, rect.Right - rightPad, rect.Bottom - bottomPad);
        if (plot.Width < 30f || plot.Height < 30f) return;

        float maxVal = Math.Max(1f, data.Max(p => p.Value));
        float niceMax = ComputeNiceCeiling(maxVal);
        float sumPositive = Math.Max(0.0001f, data.Sum(p => Math.Max(0f, p.Value)));

        DrawCartesianGridAndYAxis(canvas, plot, 0f, niceMax, chart.ShowGridLines, gridCol, axisCol, fg, axisFont, chart.YAxisLabel);

        float slotW = plot.Width / data.Count;
        float barW = Math.Clamp(slotW * 0.62f, 10f, 64f);

        for (int i = 0; i < data.Count; i++)
        {
            ChartDataPoint p = data[i];
            float ratio = Math.Clamp(p.Value / niceMax, 0f, 1f);
            float barH = Math.Max(2f, plot.Height * ratio);
            float bx = plot.Left + i * slotW + (slotW - barW) * 0.5f;
            float by = plot.Bottom - barH;
            SKRect barRect = new(bx, by, bx + barW, plot.Bottom);

            bool isSelected = chart.SelectedIndex == i;
            bool isHovered = chart.HoveredElementIndex == i;
            FormigaColor baseCol = chart.GetColorForPoint(i, p);
            FormigaColor topCol = isHovered ? Lighten(baseCol, 0.14f) : baseCol;
            FormigaColor botCol = Darken(baseCol, 0.14f);

            using var barRRect = new SKRoundRect(barRect, 5f, 5f);
            using (var fill = new SKPaint
            {
                IsAntialias = true,
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(barRect.Left, barRect.Top),
                    new SKPoint(barRect.Left, barRect.Bottom),
                    [topCol.ToSKColor(), botCol.ToSKColor()],
                    SKShaderTileMode.Clamp)
            })
                canvas.DrawRoundRect(barRRect, fill);

            if (isSelected || isHovered)
            {
                using var selStroke = new SKPaint
                {
                    Color = (isSelected ? fg : Lighten(baseCol, 0.25f)).ToSKColor(),
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = isSelected ? 2.2f : 1.4f,
                    IsAntialias = true
                };
                canvas.DrawRoundRect(barRRect, selStroke);
            }

            if (chart.ShowValueLabels)
            {
                using var valPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
                canvas.DrawText(FormatNumber(p.Value), barRect.MidX, Math.Max(plot.Top - 2f, barRect.Top - 5f), SKTextAlign.Center, labelFont, valPaint);
            }

            using (var xLblPaint = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true })
            {
                string shortLbl = TruncateLabel(p.Label, slotW - 4f, axisFont);
                canvas.DrawText(shortLbl, barRect.MidX, plot.Bottom + 16f, SKTextAlign.Center, axisFont, xLblPaint);
            }

            hits.Add(new ChartElementHitRegion
            {
                FilteredIndex = i,
                Point = p,
                Bounds = new RectF(barRect.Left, barRect.Top, barRect.Width, barRect.Height),
                Center = new PointF(barRect.MidX, barRect.MidY),
                Percentage = Math.Max(0f, p.Value) / sumPositive * 100f
            });
        }

        DrawXAxisTitle(canvas, plot, chart.XAxisLabel, theme.MutedTextColor, axisFont);
    }

    private void DrawPieChart(
        SKCanvas canvas,
        FormigaChart chart,
        SKRect rect,
        float topPad,
        FormigaColor fg,
        FormigaTheme theme,
        SKFont axisFont,
        SKFont labelFont,
        List<ChartElementHitRegion> hits)
    {
        IReadOnlyList<ChartDataPoint> data = chart.FilteredData;
        float total = data.Sum(p => Math.Max(0f, p.Value));
        if (total <= 0.0001f)
            return;

        float legendW = chart.ShowLegend ? Math.Clamp(rect.Width * 0.34f, 120f, 200f) : 0f;
        SKRect pieArea = new(rect.Left + 14f, rect.Top + topPad + 6f, rect.Right - legendW - 14f, rect.Bottom - 14f);
        float radius = Math.Max(24f, Math.Min(pieArea.Width, pieArea.Height) * 0.45f);
        float cx = pieArea.MidX;
        float cy = pieArea.MidY;

        float startAngle = -90f;
        for (int i = 0; i < data.Count; i++)
        {
            ChartDataPoint p = data[i];
            float val = Math.Max(0f, p.Value);
            float pct = (val / total) * 100f;
            float sweep = (val / total) * 360f;
            if (sweep <= 0.05f) continue;

            bool isSelected = chart.SelectedIndex == i;
            bool isHovered = chart.HoveredElementIndex == i;
            float midRad = (startAngle + sweep * 0.5f) * (MathF.PI / 180f);
            float explode = isSelected ? 10f : (isHovered ? 5f : 0f);
            float scx = cx + MathF.Cos(midRad) * explode;
            float scy = cy + MathF.Sin(midRad) * explode;

            SKRect oval = new(scx - radius, scy - radius, scx + radius, scy + radius);
            FormigaColor sliceCol = chart.GetColorForPoint(i, p);
            if (isHovered) sliceCol = Lighten(sliceCol, 0.12f);

            using var slicePath = new SKPath();
            if (sweep >= 359.9f)
            {
                slicePath.AddOval(oval);
            }
            else
            {
                slicePath.MoveTo(scx, scy);
                slicePath.ArcTo(oval, startAngle, sweep, false);
                slicePath.Close();
            }

            using (var fill = new SKPaint { Color = sliceCol.ToSKColor(), IsAntialias = true })
                canvas.DrawPath(slicePath, fill);

            using (var sep = new SKPaint
            {
                Color = (isSelected ? fg : (theme.IsDark ? FormigaColor.FromHex("#222631") : FormigaColor.White)).ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = isSelected ? 2.4f : 1.6f,
                IsAntialias = true
            })
                canvas.DrawPath(slicePath, sep);

            if (chart.ShowValueLabels && sweep >= 24f)
            {
                float lx = scx + MathF.Cos(midRad) * (radius * 0.62f);
                float ly = scy + MathF.Sin(midRad) * (radius * 0.62f);
                using var pctPaint = new SKPaint { Color = SKColors.White, IsAntialias = true };
                SKFontMetrics fm = labelFont.Metrics;
                canvas.DrawText($"{pct:0}%", lx, ly - (fm.Ascent + fm.Descent) * 0.5f, SKTextAlign.Center, labelFont, pctPaint);
            }

            hits.Add(new ChartElementHitRegion
            {
                FilteredIndex = i,
                Point = p,
                Center = new PointF(scx, scy),
                IsPieSlice = true,
                PieStartAngleDeg = startAngle,
                PieSweepAngleDeg = sweep,
                PieOuterRadius = radius,
                Bounds = new RectF(scx - radius, scy - radius, radius * 2f, radius * 2f),
                Percentage = pct
            });

            startAngle += sweep;
        }

        // Legenda lateral do gráfico de pizza
        if (chart.ShowLegend && legendW > 0f)
        {
            float lx = rect.Right - legendW - 4f;
            float ly = rect.Top + topPad + 14f;
            SKFontMetrics am = axisFont.Metrics;

            for (int i = 0; i < data.Count && ly < rect.Bottom - 16f; i++)
            {
                ChartDataPoint p = data[i];
                float pct = (Math.Max(0f, p.Value) / total) * 100f;
                FormigaColor c = chart.GetColorForPoint(i, p);
                bool active = chart.SelectedIndex == i || chart.HoveredElementIndex == i;

                using (var dot = new SKPaint { Color = c.ToSKColor(), IsAntialias = true })
                    canvas.DrawRoundRect(new SKRoundRect(new SKRect(lx, ly - 5f, lx + 10f, ly + 5f), 2.5f, 2.5f), dot);

                using var txtPaint = new SKPaint { Color = (active ? c : fg).ToSKColor(), IsAntialias = true };
                string legText = $"{p.Label} ({pct:0}%)";
                canvas.Save();
                canvas.ClipRect(new SKRect(lx + 15f, ly - 10f, rect.Right - 8f, ly + 10f));
                canvas.DrawText(legText, lx + 15f, ly - (am.Ascent + am.Descent) * 0.5f, SKTextAlign.Left, active ? labelFont : axisFont, txtPaint);
                canvas.Restore();

                ly += 20f;
            }
        }
    }

    private void DrawLineChart(
        SKCanvas canvas,
        FormigaChart chart,
        SKRect rect,
        float topPad,
        FormigaColor fg,
        FormigaColor gridCol,
        FormigaColor axisCol,
        FormigaTheme theme,
        SKFont axisFont,
        SKFont labelFont,
        List<ChartElementHitRegion> hits)
    {
        IReadOnlyList<ChartDataPoint> data = chart.FilteredData;
        float leftPad = 52f;
        float rightPad = 20f;
        float bottomPad = string.IsNullOrWhiteSpace(chart.XAxisLabel) ? 38f : 52f;

        SKRect plot = new(rect.Left + leftPad, rect.Top + topPad + 8f, rect.Right - rightPad, rect.Bottom - bottomPad);
        if (plot.Width < 30f || plot.Height < 30f) return;

        float minY = Math.Min(0f, data.Min(p => p.Value));
        float maxY = ComputeNiceCeiling(Math.Max(1f, data.Max(p => p.Value)));
        float rangeY = Math.Max(0.0001f, maxY - minY);
        float sumPositive = Math.Max(0.0001f, data.Sum(p => Math.Max(0f, p.Value)));

        DrawCartesianGridAndYAxis(canvas, plot, minY, maxY, chart.ShowGridLines, gridCol, axisCol, fg, axisFont, chart.YAxisLabel);

        // Agrupa por série preservando índice global em FilteredData
        var seriesGroups = data
            .Select((p, idx) => (Point: p, Index: idx))
            .GroupBy(item => item.Point.Series, StringComparer.OrdinalIgnoreCase)
            .ToList();

        int seriesIdx = 0;
        foreach (var group in seriesGroups)
        {
            var items = group.ToList();
            FormigaColor seriesCol = items[0].Point.Color ?? chart.Palette[seriesIdx % Math.Max(1, chart.Palette.Count)];
            var coords = new List<(float X, float Y, ChartDataPoint Point, int Index)>(items.Count);

            for (int k = 0; k < items.Count; k++)
            {
                float t = items.Count == 1 ? 0.5f : (float)k / (items.Count - 1);
                float px = plot.Left + 14f + t * Math.Max(1f, plot.Width - 28f);
                float py = plot.Bottom - ((items[k].Point.Value - minY) / rangeY) * plot.Height;
                coords.Add((px, py, items[k].Point, items[k].Index));
            }

            if (coords.Count >= 2)
            {
                // Preenchimento translúcido suave sob a linha
                using var areaPath = new SKPath();
                areaPath.MoveTo(coords[0].X, plot.Bottom);
                foreach (var c in coords) areaPath.LineTo(c.X, c.Y);
                areaPath.LineTo(coords[^1].X, plot.Bottom);
                areaPath.Close();

                using var areaPaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = SKShader.CreateLinearGradient(
                        new SKPoint(plot.Left, plot.Top),
                        new SKPoint(plot.Left, plot.Bottom),
                        [seriesCol.WithAlpha(65).ToSKColor(), seriesCol.WithAlpha(4).ToSKColor()],
                        SKShaderTileMode.Clamp)
                };
                canvas.DrawPath(areaPath, areaPaint);

                using var linePath = new SKPath();
                linePath.MoveTo(coords[0].X, coords[0].Y);
                for (int k = 1; k < coords.Count; k++)
                    linePath.LineTo(coords[k].X, coords[k].Y);

                using var linePaint = new SKPaint
                {
                    Color = seriesCol.ToSKColor(),
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 2.6f,
                    StrokeJoin = SKStrokeJoin.Round,
                    StrokeCap = SKStrokeCap.Round,
                    IsAntialias = true
                };
                canvas.DrawPath(linePath, linePaint);
            }

            foreach (var (px, py, p, globalIdx) in coords)
            {
                bool isSelected = chart.SelectedIndex == globalIdx;
                bool isHovered = chart.HoveredElementIndex == globalIdx;
                float r = isSelected ? 7.5f : (isHovered ? 6.5f : 5f);
                FormigaColor ptCol = p.Color ?? seriesCol;

                using (var outer = new SKPaint { Color = ptCol.ToSKColor(), IsAntialias = true })
                    canvas.DrawCircle(px, py, r, outer);

                using (var inner = new SKPaint { Color = (isSelected ? ptCol : SKColors.White.ToFormigaColor()).ToSKColor(), IsAntialias = true })
                    canvas.DrawCircle(px, py, r * 0.45f, inner);

                if (isSelected)
                {
                    using var ring = new SKPaint { Color = fg.ToSKColor(), Style = SKPaintStyle.Stroke, StrokeWidth = 2f, IsAntialias = true };
                    canvas.DrawCircle(px, py, r + 2.5f, ring);
                }

                if (chart.ShowValueLabels)
                {
                    using var valPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
                    canvas.DrawText(FormatNumber(p.Value), px, Math.Max(plot.Top + 10f, py - 10f), SKTextAlign.Center, labelFont, valPaint);
                }

                if (seriesIdx == 0)
                {
                    using var xLblPaint = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true };
                    canvas.DrawText(TruncateLabel(p.Label, 68f, axisFont), px, plot.Bottom + 16f, SKTextAlign.Center, axisFont, xLblPaint);
                }

                hits.Add(new ChartElementHitRegion
                {
                    FilteredIndex = globalIdx,
                    Point = p,
                    Center = new PointF(px, py),
                    Radius = r,
                    Bounds = new RectF(px - r, py - r, r * 2f, r * 2f),
                    Percentage = Math.Max(0f, p.Value) / sumPositive * 100f
                });
            }

            seriesIdx++;
        }

        DrawXAxisTitle(canvas, plot, chart.XAxisLabel, theme.MutedTextColor, axisFont);
    }

    private void DrawScatterChart(
        SKCanvas canvas,
        FormigaChart chart,
        SKRect rect,
        float topPad,
        FormigaColor fg,
        FormigaColor gridCol,
        FormigaColor axisCol,
        FormigaTheme theme,
        SKFont axisFont,
        SKFont labelFont,
        List<ChartElementHitRegion> hits)
    {
        IReadOnlyList<ChartDataPoint> data = chart.FilteredData;
        float leftPad = 52f;
        float rightPad = 24f;
        float bottomPad = string.IsNullOrWhiteSpace(chart.XAxisLabel) ? 38f : 52f;

        SKRect plot = new(rect.Left + leftPad, rect.Top + topPad + 8f, rect.Right - rightPad, rect.Bottom - bottomPad);
        if (plot.Width < 30f || plot.Height < 30f) return;

        float[] xs = new float[data.Count];
        for (int i = 0; i < data.Count; i++)
            xs[i] = data[i].XValue ?? (i + 1f);

        float minX = Math.Min(0f, xs.Min());
        float maxX = ComputeNiceCeiling(Math.Max(1f, xs.Max()));
        float minY = Math.Min(0f, data.Min(p => p.Value));
        float maxY = ComputeNiceCeiling(Math.Max(1f, data.Max(p => p.Value)));
        float rangeX = Math.Max(0.0001f, maxX - minX);
        float rangeY = Math.Max(0.0001f, maxY - minY);

        DrawCartesianGridAndYAxis(canvas, plot, minY, maxY, chart.ShowGridLines, gridCol, axisCol, fg, axisFont, chart.YAxisLabel);

        // Linhas verticais e marcas do eixo X numérico
        const int xSteps = 4;
        using var vGrid = new SKPaint { Color = gridCol.ToSKColor(), StrokeWidth = 1f };
        using var xTickPaint = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true };
        for (int s = 0; s <= xSteps; s++)
        {
            float t = (float)s / xSteps;
            float gx = plot.Left + t * plot.Width;
            if (chart.ShowGridLines && s > 0)
                canvas.DrawLine(gx, plot.Top, gx, plot.Bottom, vGrid);
            canvas.DrawText(FormatNumber(minX + t * rangeX), gx, plot.Bottom + 16f, SKTextAlign.Center, axisFont, xTickPaint);
        }

        // Mapeia cores consistentes por categoria
        var catColors = new Dictionary<string, FormigaColor>(StringComparer.OrdinalIgnoreCase);
        int catIdx = 0;
        foreach (ChartDataPoint p in data)
        {
            if (!catColors.ContainsKey(p.Category))
            {
                catColors[p.Category] = p.Color ?? chart.Palette[catIdx % Math.Max(1, chart.Palette.Count)];
                catIdx++;
            }
        }

        float sumPositive = Math.Max(0.0001f, data.Sum(p => Math.Max(0f, p.Value)));

        for (int i = 0; i < data.Count; i++)
        {
            ChartDataPoint p = data[i];
            float px = plot.Left + ((xs[i] - minX) / rangeX) * plot.Width;
            float py = plot.Bottom - ((p.Value - minY) / rangeY) * plot.Height;
            bool isSelected = chart.SelectedIndex == i;
            bool isHovered = chart.HoveredElementIndex == i;
            float r = p.PointRadius + (isSelected ? 3f : (isHovered ? 2f : 0f));
            FormigaColor ptCol = p.Color ?? catColors[p.Category];

            using (var fill = new SKPaint { Color = ptCol.WithAlpha(isSelected || isHovered ? (byte)245 : (byte)195).ToSKColor(), IsAntialias = true })
                canvas.DrawCircle(px, py, r, fill);

            using (var stroke = new SKPaint
            {
                Color = (isSelected ? fg : Darken(ptCol, 0.25f)).ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = isSelected ? 2.2f : 1.3f,
                IsAntialias = true
            })
                canvas.DrawCircle(px, py, r, stroke);

            if (chart.ShowValueLabels && (isSelected || isHovered || data.Count <= 10))
            {
                using var lblPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
                canvas.DrawText(p.Label, px, Math.Max(plot.Top + 10f, py - r - 4f), SKTextAlign.Center, labelFont, lblPaint);
            }

            hits.Add(new ChartElementHitRegion
            {
                FilteredIndex = i,
                Point = p,
                Center = new PointF(px, py),
                Radius = r,
                Bounds = new RectF(px - r, py - r, r * 2f, r * 2f),
                Percentage = Math.Max(0f, p.Value) / sumPositive * 100f
            });
        }

        DrawXAxisTitle(canvas, plot, chart.XAxisLabel, theme.MutedTextColor, axisFont);
    }

    private static void DrawCartesianGridAndYAxis(
        SKCanvas canvas,
        SKRect plot,
        float minY,
        float maxY,
        bool showGrid,
        FormigaColor gridCol,
        FormigaColor axisCol,
        FormigaColor fg,
        SKFont axisFont,
        string yAxisLabel)
    {
        const int ySteps = 4;
        using var gridPaint = new SKPaint { Color = gridCol.ToSKColor(), StrokeWidth = 1f };
        using var tickPaint = new SKPaint { Color = fg.WithAlpha(185).ToSKColor(), IsAntialias = true };
        SKFontMetrics m = axisFont.Metrics;

        for (int s = 0; s <= ySteps; s++)
        {
            float t = (float)s / ySteps;
            float gy = plot.Bottom - t * plot.Height;
            if (showGrid && s > 0)
                canvas.DrawLine(plot.Left, gy, plot.Right, gy, gridPaint);

            float val = minY + t * (maxY - minY);
            canvas.DrawText(FormatNumber(val), plot.Left - 8f, gy - (m.Ascent + m.Descent) * 0.5f, SKTextAlign.Right, axisFont, tickPaint);
        }

        using var axisPaint = new SKPaint { Color = axisCol.ToSKColor(), StrokeWidth = 1.4f };
        canvas.DrawLine(plot.Left, plot.Top, plot.Left, plot.Bottom, axisPaint);
        canvas.DrawLine(plot.Left, plot.Bottom, plot.Right, plot.Bottom, axisPaint);

        if (!string.IsNullOrWhiteSpace(yAxisLabel))
        {
            canvas.DrawText(yAxisLabel, plot.Left, plot.Top - 6f, SKTextAlign.Left, axisFont, tickPaint);
        }
    }

    private static void DrawXAxisTitle(SKCanvas canvas, SKRect plot, string xAxisLabel, FormigaColor color, SKFont axisFont)
    {
        if (string.IsNullOrWhiteSpace(xAxisLabel)) return;
        using var paint = new SKPaint { Color = color.ToSKColor(), IsAntialias = true };
        canvas.DrawText(xAxisLabel, plot.MidX, plot.Bottom + 34f, SKTextAlign.Center, axisFont, paint);
    }

    private static void DrawChartTooltip(
        SKCanvas canvas,
        FormigaChart chart,
        ChartElementHitRegion hit,
        SKRect container,
        FormigaTheme theme,
        SKFont bodyFont,
        SKFont titleFont)
    {
        ChartDataPoint p = hit.Point;
        string line1 = $"{p.Label} ({p.Category})";
        string line2 = chart.ChartType == ChartType.Pie
            ? $"Valor: {FormatNumber(p.Value)} ({hit.Percentage:0.0}%)"
            : chart.ChartType == ChartType.Scatter
                ? $"X: {FormatNumber(p.XValue ?? (hit.FilteredIndex + 1))}  |  Y: {FormatNumber(p.Value)}"
                : $"Valor: {FormatNumber(p.Value)}";

        float w = Math.Max(titleFont.MeasureText(line1), bodyFont.MeasureText(line2)) + 20f;
        float h = 44f;
        float tx = Math.Clamp(hit.Center.X - w * 0.5f, container.Left + 6f, Math.Max(container.Left + 6f, container.Right - w - 6f));
        float ty = hit.Center.Y - h - 14f;
        if (ty < container.Top + 6f)
            ty = Math.Min(container.Bottom - h - 6f, hit.Center.Y + 14f);

        SKRect tipRect = new(tx, ty, tx + w, ty + h);
        using var rrect = new SKRoundRect(tipRect, 7f, 7f);

        using (var bg = new SKPaint { Color = (theme.IsDark ? FormigaColor.FromHex("#11141B") : FormigaColor.FromHex("#0F172A")).WithAlpha(238).ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bg);

        using var tPaint = new SKPaint { Color = SKColors.White, IsAntialias = true };
        using var bPaint = new SKPaint { Color = new SKColor(203, 213, 225, 255), IsAntialias = true };
        canvas.DrawText(line1, tipRect.Left + 10f, tipRect.Top + 17f, SKTextAlign.Left, titleFont, tPaint);
        canvas.DrawText(line2, tipRect.Left + 10f, tipRect.Top + 34f, SKTextAlign.Left, bodyFont, bPaint);
    }

    private void DrawChartFilter(SKCanvas canvas, FormigaChartFilter filter, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(filter);

        float radius = filter.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        FormigaColor bg = filter.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#252935") : FormigaColor.FromHex("#F4F7FB"));
        FormigaColor border = filter.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor;
        FormigaColor accent = filter.AccentColor ?? theme.AccentColor;
        FormigaColor fg = filter.TextColor ?? style?.ForegroundColor ?? theme.TextColor;

        SKRect rect = ToSKRect(filter.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        canvas.Save();
        canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);

        using var titleFont = CreateFont(theme.Typography.FontFamily, 12.5f, bold: true);
        using var chipFont = CreateFont(theme.Typography.FontFamily, 12f, bold: false);
        using var chipBoldFont = CreateFont(theme.Typography.FontFamily, 12f, bold: true);

        float cursorX = rect.Left + 12f;
        float midY = rect.MidY;
        const float chipH = 26f;
        const float gap = 6f;

        if (!string.IsNullOrWhiteSpace(filter.Title))
        {
            using var tPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
            SKFontMetrics tm = titleFont.Metrics;
            canvas.DrawText(filter.Title, cursorX, midY - (tm.Ascent + tm.Descent) * 0.5f, SKTextAlign.Left, titleFont, tPaint);
            cursorX += titleFont.MeasureText(filter.Title) + 10f;
        }

        var chipRects = new List<ChartFilterChipRect>();

        // Botão "Todos"
        DrawFilterChip(canvas, filter, "__all__", "Todos", filter.IsAllCategoriesActive, ref cursorX, midY, chipH, accent, fg, theme, chipFont, chipBoldFont, chipRects, isAll: true);
        cursorX += gap;

        // Chips de categoria
        foreach (string cat in filter.Categories)
        {
            if (cursorX > rect.Right - 90f) break;
            bool active = filter.IsCategorySelected(cat);
            DrawFilterChip(canvas, filter, cat, cat, active, ref cursorX, midY, chipH, accent, fg, theme, chipFont, chipBoldFont, chipRects);
            cursorX += gap;
        }

        // Controle opcional de valor mínimo (Min Y) + Botão Limpar à direita
        float rightCursor = rect.Right - 10f;

        if (filter.ShowResetButton)
        {
            float resetW = Math.Max(58f, chipFont.MeasureText("Limpar") + 16f);
            rightCursor -= resetW;
            var resetRect = new RectF(rightCursor, midY - chipH * 0.5f, resetW, chipH);
            bool resetHover = filter.HoveredChipKey == "__reset__";
            DrawActionPill(canvas, resetRect, "Limpar", filter.HasActiveFilter, resetHover, accent, fg, theme, chipFont);
            chipRects.Add(new ChartFilterChipRect { Key = "__reset__", Label = "Limpar", Bounds = resetRect, IsResetButton = true });
            rightCursor -= gap;
        }

        if (filter.ShowMinValueControl && rightCursor - cursorX > 130f)
        {
            const float stepW = 24f;
            rightCursor -= stepW;
            var upRect = new RectF(rightCursor, midY - chipH * 0.5f, stepW, chipH);
            DrawActionPill(canvas, upRect, "+", true, filter.HoveredChipKey == "__min_up__", accent, fg, theme, chipBoldFont);
            chipRects.Add(new ChartFilterChipRect { Key = "__min_up__", Label = "+", Bounds = upRect, IsMinStepUp = true });

            string minLabel = filter.MinValue.HasValue ? $"Mín: {filter.MinValue.Value:0}" : "Mín: 0";
            float lblW = Math.Max(54f, chipFont.MeasureText(minLabel) + 10f);
            rightCursor -= lblW;
            using (var mp = new SKPaint { Color = (filter.MinValue.HasValue ? accent : theme.MutedTextColor).ToSKColor(), IsAntialias = true })
            {
                SKFontMetrics m = chipFont.Metrics;
                canvas.DrawText(minLabel, rightCursor + lblW * 0.5f, midY - (m.Ascent + m.Descent) * 0.5f, SKTextAlign.Center, chipBoldFont, mp);
            }

            rightCursor -= stepW;
            var downRect = new RectF(rightCursor, midY - chipH * 0.5f, stepW, chipH);
            DrawActionPill(canvas, downRect, "−", filter.MinValue.HasValue, filter.HoveredChipKey == "__min_down__", accent, fg, theme, chipBoldFont);
            chipRects.Add(new ChartFilterChipRect { Key = "__min_down__", Label = "−", Bounds = downRect, IsMinStepDown = true });
        }

        filter.UpdateChipRects(chipRects);
        canvas.Restore();

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = style?.BorderWidth ?? 1.1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);
    }

    private static void DrawFilterChip(
        SKCanvas canvas,
        FormigaChartFilter filter,
        string key,
        string label,
        bool isActive,
        ref float cursorX,
        float midY,
        float chipH,
        FormigaColor accent,
        FormigaColor fg,
        FormigaTheme theme,
        SKFont normalFont,
        SKFont boldFont,
        List<ChartFilterChipRect> list,
        bool isAll = false)
    {
        SKFont f = isActive ? boldFont : normalFont;
        float w = Math.Max(46f, f.MeasureText(label) + 20f);
        var bounds = new RectF(cursorX, midY - chipH * 0.5f, w, chipH);
        bool isHover = string.Equals(filter.HoveredChipKey, key, StringComparison.Ordinal);

        SKRect sk = ToSKRect(bounds);
        using var rrect = new SKRoundRect(sk, chipH * 0.5f, chipH * 0.5f);

        FormigaColor chipBg = isActive
            ? (isHover ? Lighten(accent, 0.1f) : accent)
            : (isHover
                ? (theme.IsDark ? FormigaColor.FromHex("#3A4050") : FormigaColor.FromHex("#DCE6F5"))
                : (theme.IsDark ? FormigaColor.FromHex("#2E3340") : FormigaColor.White));

        using (var fill = new SKPaint { Color = chipBg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, fill);

        if (!isActive)
        {
            using var stroke = new SKPaint { Color = theme.SurfaceBorderColor.ToSKColor(), Style = SKPaintStyle.Stroke, StrokeWidth = 1f, IsAntialias = true };
            canvas.DrawRoundRect(rrect, stroke);
        }

        using var txtPaint = new SKPaint { Color = (isActive ? FormigaColor.White : fg).ToSKColor(), IsAntialias = true };
        SKFontMetrics m = f.Metrics;
        canvas.DrawText(label, sk.MidX, sk.MidY - (m.Ascent + m.Descent) * 0.5f, SKTextAlign.Center, f, txtPaint);

        list.Add(new ChartFilterChipRect
        {
            Key = key,
            Label = label,
            Bounds = bounds,
            IsAllButton = isAll
        });

        cursorX += w;
    }

    private static void DrawActionPill(
        SKCanvas canvas,
        RectF bounds,
        string label,
        bool enabled,
        bool hovered,
        FormigaColor accent,
        FormigaColor fg,
        FormigaTheme theme,
        SKFont font)
    {
        SKRect sk = ToSKRect(bounds);
        using var rrect = new SKRoundRect(sk, 6f, 6f);
        FormigaColor bg = hovered && enabled
            ? accent.WithAlpha(40)
            : (theme.IsDark ? FormigaColor.FromHex("#2E3340") : FormigaColor.White);

        using (var fill = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, fill);

        using (var stroke = new SKPaint { Color = (enabled ? theme.SurfaceBorderColor : theme.SurfaceBorderColor.WithAlpha(90)).ToSKColor(), Style = SKPaintStyle.Stroke, StrokeWidth = 1f, IsAntialias = true })
            canvas.DrawRoundRect(rrect, stroke);

        using var txt = new SKPaint { Color = (enabled ? fg : theme.MutedTextColor.WithAlpha(110)).ToSKColor(), IsAntialias = true };
        SKFontMetrics m = font.Metrics;
        canvas.DrawText(label, sk.MidX, sk.MidY - (m.Ascent + m.Descent) * 0.5f, SKTextAlign.Center, font, txt);
    }

    private static float ComputeNiceCeiling(float rawMax)
    {
        if (rawMax <= 10f) return MathF.Ceiling(rawMax / 2f) * 2f;
        float magnitude = MathF.Pow(10f, MathF.Floor(MathF.Log10(rawMax)));
        float normalized = rawMax / magnitude;
        float nice = normalized <= 1.2f ? 1.2f
            : normalized <= 1.5f ? 1.5f
            : normalized <= 2f ? 2f
            : normalized <= 2.5f ? 2.5f
            : normalized <= 5f ? 5f
            : 10f;
        return nice * magnitude;
    }

    private static string FormatNumber(float val) =>
        MathF.Abs(val - MathF.Round(val)) < 0.05f ? $"{MathF.Round(val):0}" : $"{val:0.0}";

    private static string TruncateLabel(string text, float maxWidth, SKFont font)
    {
        if (string.IsNullOrEmpty(text) || font.MeasureText(text) <= maxWidth)
            return text;

        int len = text.Length;
        while (len > 1 && font.MeasureText(text[..len] + "…") > maxWidth)
            len--;
        return text[..len] + "…";
    }
}

internal static class SkColorExtensions
{
    public static FormigaColor ToFormigaColor(this SKColor c) => new(c.Red, c.Green, c.Blue, c.Alpha);
}
