using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.Rendering;

public sealed partial class SkiaRenderer
{
    private void DrawProgressBar(SKCanvas canvas, FormigaProgressBar bar, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(bar);

        SKRect rect = ToSKRect(bar.Bounds);
        float radius = bar.CornerRadius ?? style?.CornerRadius ?? Math.Min(10f, rect.Height * 0.5f);
        FormigaColor trackCol = bar.TrackColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#2E3340") : FormigaColor.FromHex("#E2E8F0"));
        FormigaColor fillStart = bar.FillColor ?? theme.AccentColor;
        FormigaColor fillEnd = bar.FillGradientEndColor ?? Lighten(fillStart, 0.16f);
        FormigaColor borderCol = bar.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor;

        using var trackRRect = new SKRoundRect(rect, radius, radius);
        using (var trackPaint = new SKPaint { Color = trackCol.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(trackRRect, trackPaint);

        float pct = bar.NormalizedProgress;
        if (pct > 0.002f)
        {
            canvas.Save();
            canvas.ClipRoundRect(trackRRect, SKClipOperation.Intersect, true);

            float fillW = Math.Max(radius * 0.5f, rect.Width * pct);
            SKRect fillRect = new(rect.Left, rect.Top, rect.Left + fillW, rect.Bottom);

            using (var fillPaint = new SKPaint
            {
                IsAntialias = true,
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(fillRect.Left, fillRect.Top),
                    new SKPoint(fillRect.Right, fillRect.Top),
                    [fillStart.ToSKColor(), fillEnd.ToSKColor()],
                    SKShaderTileMode.Clamp)
            })
            {
                using var fillRRect = new SKRoundRect(fillRect, radius, radius);
                canvas.DrawRoundRect(fillRRect, fillPaint);
            }

            if (bar.ShowStripes)
            {
                using var stripePaint = new SKPaint
                {
                    Color = new SKColor(255, 255, 255, 42),
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 6f,
                    IsAntialias = true
                };
                float phase = bar.StripePhase;
                for (float sx = fillRect.Left - rect.Height - 24f + phase; sx < fillRect.Right + 24f; sx += 24f)
                {
                    canvas.DrawLine(sx, fillRect.Bottom + 4f, sx + rect.Height, fillRect.Top - 4f, stripePaint);
                }
            }

            canvas.Restore();
        }

        using (var borderPaint = new SKPaint
        {
            Color = borderCol.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = style?.BorderWidth ?? 1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(trackRRect, borderPaint);

        if (bar.ShowPercentage || !string.IsNullOrWhiteSpace(bar.Label))
        {
            string display = !string.IsNullOrWhiteSpace(bar.Label)
                ? (bar.ShowPercentage ? $"{bar.Label} — {bar.DisplayPercentage:0}%" : bar.Label!)
                : $"{bar.DisplayPercentage:0}%";

            float fontSize = bar.FontSize ?? Math.Clamp(rect.Height * 0.56f, 10.5f, 14f);
            FormigaColor textCol = bar.TextColor
                ?? (pct > 0.52f ? FormigaColor.White : theme.TextColor);

            using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: true);
            using var textPaint = new SKPaint { Color = textCol.ToSKColor(), IsAntialias = true };
            SKFontMetrics fm = font.Metrics;
            float baselineY = rect.MidY - (fm.Ascent + fm.Descent) * 0.5f;
            canvas.DrawText(display, rect.MidX, baselineY, SKTextAlign.Center, font, textPaint);
        }
    }

    private void DrawDateTimePicker(SKCanvas canvas, FormigaDateTimePicker picker, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(picker);

        SKRect rect = ToSKRect(picker.Bounds);
        float radius = picker.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        FormigaColor accent = picker.AccentColor ?? theme.AccentColor;
        FormigaColor bg = picker.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#242832") : FormigaColor.White);
        FormigaColor border = (picker.IsFocused || picker.IsOpen)
            ? accent
            : (picker.IsHovered ? accent.WithAlpha(160) : (picker.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor));
        FormigaColor fg = picker.TextColor ?? style?.ForegroundColor ?? theme.TextColor;

        using var rrect = new SKRoundRect(rect, radius, radius);
        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = (picker.IsFocused || picker.IsOpen) ? 1.8f : 1.1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);

        // Ícone de calendário à direita
        float iconAreaW = 32f;
        var iconBox = new RectF(rect.Right - iconAreaW + 8f, rect.MidY - 8f, 16f, 16f);
        DrawVectorIcon(canvas, "calendar", iconBox, (picker.IsOpen ? accent : theme.MutedTextColor).ToSKColor());

        float fontSize = picker.FontSize ?? style?.FontSize ?? 13.5f;
        using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        using var textPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
        SKFontMetrics fm = font.Metrics;

        canvas.Save();
        canvas.ClipRect(new SKRect(rect.Left + 8f, rect.Top, Math.Max(rect.Left + 12f, rect.Right - iconAreaW), rect.Bottom));
        canvas.DrawText(picker.FormattedText, rect.Left + 11f, rect.MidY - (fm.Ascent + fm.Descent) * 0.5f, SKTextAlign.Left, font, textPaint);
        canvas.Restore();
    }

    private void DrawDateTimePickerPopup(SKCanvas canvas, FormigaDateTimePicker picker, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        FormigaColor accent = picker.AccentColor ?? theme.AccentColor;
        FormigaColor bg = theme.IsDark ? FormigaColor.FromHex("#252932") : FormigaColor.White;
        RectF popup = picker.GetPopupScreenRect();

        DrawFloatingMenuSurface(canvas, popup, bg, theme.SurfaceBorderColor, 10f, theme);

        var (prevMonth, nextMonth, hourDown, hourUp, minDown, minUp, todayBtn, confirmBtn) = picker.GetPopupControlRects();
        using var headerFont = CreateFont(theme.Typography.FontFamily, 13.5f, bold: true);
        using var dayFont = CreateFont(theme.Typography.FontFamily, 12f, bold: false);
        using var dayBoldFont = CreateFont(theme.Typography.FontFamily, 12f, bold: true);
        using var weekFont = CreateFont(theme.Typography.FontFamily, 11f, bold: true);

        if (picker.Mode != DateTimePickerMode.Time)
        {
            // Cabeçalho mês/ano + botões < e >
            DrawPopupMiniButton(canvas, prevMonth, "<", picker.HoveredPopupAction == DateTimePickerPopupAction.PrevMonth, theme, headerFont);
            DrawPopupMiniButton(canvas, nextMonth, ">", picker.HoveredPopupAction == DateTimePickerPopupAction.NextMonth, theme, headerFont);

            using (var titlePaint = new SKPaint { Color = theme.TextColor.ToSKColor(), IsAntialias = true })
            {
                SKFontMetrics hm = headerFont.Metrics;
                canvas.DrawText(
                    picker.DisplayMonthTitle,
                    popup.CenterX,
                    prevMonth.CenterY - (hm.Ascent + hm.Descent) * 0.5f,
                    SKTextAlign.Center,
                    headerFont,
                    titlePaint);
            }

            // Dias da semana
            float gridX = popup.X + 10f;
            float cellW = (popup.Width - 20f) / 7f;
            using (var wkPaint = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true })
            {
                SKFontMetrics wm = weekFont.Metrics;
                float wy = popup.Y + 52f - (wm.Ascent + wm.Descent) * 0.5f;
                for (int i = 0; i < 7; i++)
                {
                    canvas.DrawText(FormigaDateTimePicker.WeekdayShortNames[i], gridX + i * cellW + cellW * 0.5f, wy, SKTextAlign.Center, weekFont, wkPaint);
                }
            }

            // Grade de 42 dias
            var cells = picker.GetCalendarDayCells();
            DateTime today = DateTime.Today;
            for (int i = 0; i < cells.Length; i++)
            {
                var (date, rect, isCurMonth) = cells[i];
                bool isSelected = date.Date == picker.Value.Date;
                bool isToday = date.Date == today;
                bool isHovered = picker.HoveredDayIndex == i;
                bool allowed = picker.IsDateAllowed(date);

                SKRect skCell = new(rect.X + 2f, rect.Y + 2f, rect.Right - 2f, rect.Bottom - 2f);
                using var cellRRect = new SKRoundRect(skCell, 6f, 6f);

                if (isSelected)
                {
                    using var selPaint = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true };
                    canvas.DrawRoundRect(cellRRect, selPaint);
                }
                else if (isHovered && allowed)
                {
                    using var hovPaint = new SKPaint { Color = accent.WithAlpha(36).ToSKColor(), IsAntialias = true };
                    canvas.DrawRoundRect(cellRRect, hovPaint);
                }

                if (isToday && !isSelected)
                {
                    using var ringPaint = new SKPaint { Color = accent.ToSKColor(), Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, IsAntialias = true };
                    canvas.DrawRoundRect(cellRRect, ringPaint);
                }

                FormigaColor fg = isSelected
                    ? FormigaColor.White
                    : (!allowed ? theme.MutedTextColor.WithAlpha(85) : (isCurMonth ? theme.TextColor : theme.MutedTextColor.WithAlpha(135)));

                SKFont f = isSelected || isToday ? dayBoldFont : dayFont;
                using var fgPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
                SKFontMetrics dm = f.Metrics;
                canvas.DrawText(date.Day.ToString(), rect.CenterX, rect.CenterY - (dm.Ascent + dm.Descent) * 0.5f, SKTextAlign.Center, f, fgPaint);
            }
        }

        if (picker.Mode != DateTimePickerMode.Date)
        {
            DrawPopupMiniButton(canvas, hourDown, "−", picker.HoveredPopupAction == DateTimePickerPopupAction.HourDown, theme, headerFont);
            DrawPopupMiniButton(canvas, hourUp, "+", picker.HoveredPopupAction == DateTimePickerPopupAction.HourUp, theme, headerFont);
            DrawPopupMiniButton(canvas, minDown, "−", picker.HoveredPopupAction == DateTimePickerPopupAction.MinuteDown, theme, headerFont);
            DrawPopupMiniButton(canvas, minUp, "+", picker.HoveredPopupAction == DateTimePickerPopupAction.MinuteUp, theme, headerFont);

            using var valPaint = new SKPaint { Color = theme.TextColor.ToSKColor(), IsAntialias = true };
            SKFontMetrics hm = headerFont.Metrics;
            float baseY = hourDown.CenterY - (hm.Ascent + hm.Descent) * 0.5f;
            canvas.DrawText(picker.Value.Hour.ToString("00"), (hourDown.Right + hourUp.X) * 0.5f, baseY, SKTextAlign.Center, headerFont, valPaint);
            canvas.DrawText(":", popup.CenterX, baseY, SKTextAlign.Center, headerFont, valPaint);
            canvas.DrawText(picker.Value.Minute.ToString("00"), (minDown.Right + minUp.X) * 0.5f, baseY, SKTextAlign.Center, headerFont, valPaint);
        }

        // Rodapé: Hoje / OK
        DrawPopupMiniButton(canvas, todayBtn, "Hoje", picker.HoveredPopupAction == DateTimePickerPopupAction.Today, theme, dayBoldFont);

        using (var okRRect = new SKRoundRect(ToSKRect(confirmBtn), 6f, 6f))
        using (var okBg = new SKPaint { Color = (picker.HoveredPopupAction == DateTimePickerPopupAction.Confirm ? Lighten(accent, 0.08f) : accent).ToSKColor(), IsAntialias = true })
        using (var okFg = new SKPaint { Color = SKColors.White, IsAntialias = true })
        {
            canvas.DrawRoundRect(okRRect, okBg);
            SKFontMetrics om = dayBoldFont.Metrics;
            canvas.DrawText("OK", confirmBtn.CenterX, confirmBtn.CenterY - (om.Ascent + om.Descent) * 0.5f, SKTextAlign.Center, dayBoldFont, okFg);
        }
    }

    private static void DrawPopupMiniButton(SKCanvas canvas, RectF rect, string text, bool hovered, FormigaTheme theme, SKFont font)
    {
        SKRect sk = ToSKRect(rect);
        using var rrect = new SKRoundRect(sk, 6f, 6f);
        FormigaColor bg = hovered
            ? (theme.IsDark ? FormigaColor.FromHex("#3B4150") : FormigaColor.FromHex("#E2E8F0"))
            : (theme.IsDark ? FormigaColor.FromHex("#2E3340") : FormigaColor.FromHex("#F1F5F9"));

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        using var fgPaint = new SKPaint { Color = theme.TextColor.ToSKColor(), IsAntialias = true };
        SKFontMetrics m = font.Metrics;
        canvas.DrawText(text, sk.MidX, sk.MidY - (m.Ascent + m.Descent) * 0.5f, SKTextAlign.Center, font, fgPaint);
    }

    private void DrawToasts(SKCanvas canvas, FormigaPage rootPage, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        const float margin = 16f;
        const float gap = 10f;

        var grouped = rootPage.ActiveToasts.GroupBy(t => t.Position);
        using var titleFont = CreateFont(theme.Typography.FontFamily, 13f, bold: true);
        using var msgFont = CreateFont(theme.Typography.FontFamily, 12f, bold: false);

        foreach (var group in grouped)
        {
            ToastPosition pos = group.Key;
            bool isBottom = pos is ToastPosition.BottomRight or ToastPosition.BottomLeft or ToastPosition.BottomCenter;
            float cursorY = isBottom ? rootPage.Height - margin : margin + 36f;

            foreach (FormigaToast toast in group)
            {
                if (toast.CurrentOpacity <= 0.005f)
                    continue;

                float h = toast.ComputeHeight();
                float w = Math.Min(toast.Width, Math.Max(180f, rootPage.Width - margin * 2f));
                float x = pos switch
                {
                    ToastPosition.TopLeft or ToastPosition.BottomLeft => margin,
                    ToastPosition.TopCenter or ToastPosition.BottomCenter => (rootPage.Width - w) * 0.5f,
                    _ => rootPage.Width - margin - w
                };

                float y = isBottom ? (cursorY - h) : cursorY;
                float visualY = y + (isBottom ? -toast.SlideOffsetY : toast.SlideOffsetY);

                toast.Bounds = new RectF(x, visualY, w, h);
                toast.CloseButtonRect = toast.ShowCloseButton
                    ? new RectF(x + w - 26f, visualY + 8f, 18f, 18f)
                    : default;

                FormigaColor accent = toast.AccentColor ?? toast.Type switch
                {
                    ToastType.Success => FormigaColor.FromHex("#10B981"),
                    ToastType.Warning => FormigaColor.FromHex("#F59E0B"),
                    ToastType.Error => FormigaColor.FromHex("#EF4444"),
                    _ => theme.AccentColor
                };
                FormigaColor bg = toast.BackgroundColor ?? (theme.IsDark ? FormigaColor.FromHex("#242834") : FormigaColor.White);
                FormigaColor fg = toast.TextColor ?? theme.TextColor;

                byte alpha = (byte)Math.Clamp(MathF.Round(toast.CurrentOpacity * 255f), 0f, 255f);
                canvas.Save();
                using var layerPaint = new SKPaint { Color = new SKColor(255, 255, 255, alpha) };
                canvas.SaveLayer(layerPaint);

                SKRect skRect = ToSKRect(toast.Bounds);
                using var rrect = new SKRoundRect(skRect, 10f, 10f);

                using (var shadow = new SKPaint
                {
                    Color = new SKColor(0, 0, 0, theme.IsDark ? (byte)130 : (byte)65),
                    IsAntialias = true,
                    ImageFilter = SKImageFilter.CreateDropShadowOnly(0f, 6f, 12f, 12f, new SKColor(0, 0, 0, theme.IsDark ? (byte)140 : (byte)70))
                })
                    canvas.DrawRoundRect(rrect, shadow);

                using (var bgPaint = new SKPaint { Color = bg.WithAlpha(248).ToSKColor(), IsAntialias = true })
                    canvas.DrawRoundRect(rrect, bgPaint);

                canvas.Save();
                canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);

                // Faixa colorida esquerda
                using (var stripe = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true })
                    canvas.DrawRect(new SKRect(skRect.Left, skRect.Top, skRect.Left + 4.5f, skRect.Bottom), stripe);

                // Barra de tempo restante na base
                if (toast.ShowTimerBar)
                {
                    float barW = skRect.Width * toast.RemainingRatio;
                    using var barPaint = new SKPaint { Color = accent.WithAlpha(185).ToSKColor(), IsAntialias = true };
                    canvas.DrawRect(new SKRect(skRect.Left, skRect.Bottom - 3f, skRect.Left + barW, skRect.Bottom), barPaint);
                }

                // Ícone
                string iconName = toast.Type switch
                {
                    ToastType.Success => "check",
                    ToastType.Warning => "info",
                    ToastType.Error => "trash",
                    _ => "info"
                };
                DrawVectorIcon(canvas, iconName, new RectF(skRect.Left + 13f, skRect.Top + 13f, 16f, 16f), accent.ToSKColor());

                float textLeft = skRect.Left + 38f;
                float textRight = toast.ShowCloseButton ? skRect.Right - 30f : skRect.Right - 12f;
                float textY = skRect.Top + 12f;

                canvas.Save();
                canvas.ClipRect(new SKRect(textLeft, skRect.Top + 6f, Math.Max(textLeft + 10f, textRight), skRect.Bottom - 6f));

                if (!string.IsNullOrWhiteSpace(toast.Title))
                {
                    using var tPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
                    SKFontMetrics tm = titleFont.Metrics;
                    canvas.DrawText(toast.Title, textLeft, textY - tm.Ascent, SKTextAlign.Left, titleFont, tPaint);
                    textY += 20f;
                }

                using (var mPaint = new SKPaint { Color = (string.IsNullOrWhiteSpace(toast.Title) ? fg : theme.MutedTextColor).ToSKColor(), IsAntialias = true })
                {
                    SKFontMetrics mm = msgFont.Metrics;
                    foreach (string line in WrapTextLines(toast.Message, msgFont, Math.Max(60f, textRight - textLeft)))
                    {
                        canvas.DrawText(line, textLeft, textY - mm.Ascent, SKTextAlign.Left, msgFont, mPaint);
                        textY += 16.5f;
                    }
                }
                canvas.Restore();

                // Botão fechar '×'
                if (toast.ShowCloseButton)
                {
                    using var xPaint = new SKPaint
                    {
                        Color = theme.MutedTextColor.ToSKColor(),
                        Style = SKPaintStyle.Stroke,
                        StrokeWidth = 1.4f,
                        StrokeCap = SKStrokeCap.Round,
                        IsAntialias = true
                    };
                    float cx = toast.CloseButtonRect.CenterX;
                    float cy = toast.CloseButtonRect.CenterY;
                    canvas.DrawLine(cx - 3.5f, cy - 3.5f, cx + 3.5f, cy + 3.5f, xPaint);
                    canvas.DrawLine(cx + 3.5f, cy - 3.5f, cx - 3.5f, cy + 3.5f, xPaint);
                }

                canvas.Restore();

                using (var borderPaint = new SKPaint
                {
                    Color = accent.WithAlpha(110).ToSKColor(),
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 1f,
                    IsAntialias = true
                })
                    canvas.DrawRoundRect(rrect, borderPaint);

                canvas.Restore(); // SaveLayer
                canvas.Restore();

                cursorY = isBottom ? (y - gap) : (y + h + gap);
            }
        }
    }

    private void DrawTreeView(SKCanvas canvas, FormigaTreeView tree, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(tree);

        float radius = tree.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        FormigaColor bg = tree.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#22252C") : FormigaColor.White);
        FormigaColor border = tree.IsFocused
            ? theme.AccentColor
            : (tree.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor);
        FormigaColor selectedBg = tree.SelectedColor ?? theme.AccentColor.WithAlpha(theme.IsDark ? (byte)75 : (byte)36);
        FormigaColor hoverBg = tree.HoverColor ?? (theme.IsDark ? new FormigaColor(255, 255, 255, 16) : new FormigaColor(10, 132, 255, 16));
        FormigaColor lineCol = tree.LineColor ?? theme.SurfaceBorderColor.WithAlpha(140);
        FormigaColor baseText = tree.TextColor ?? style?.ForegroundColor ?? theme.TextColor;

        SKRect rect = ToSKRect(tree.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        canvas.Save();
        canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);

        float headerH = tree.GetHeaderHeight();
        if (headerH > 0f)
        {
            SKRect hRect = new(rect.Left, rect.Top, rect.Right, rect.Top + headerH);
            using (var hBg = new SKPaint { Color = (theme.IsDark ? FormigaColor.FromHex("#2E333E") : FormigaColor.FromHex("#F1F4F9")).ToSKColor() })
                canvas.DrawRect(hRect, hBg);

            using var hFont = CreateFont(theme.Typography.FontFamily, 13f, bold: true);
            using var hPaint = new SKPaint { Color = baseText.ToSKColor(), IsAntialias = true };
            SKFontMetrics hm = hFont.Metrics;
            canvas.DrawText(tree.Title, hRect.Left + 12f, hRect.MidY - (hm.Ascent + hm.Descent) * 0.5f, SKTextAlign.Left, hFont, hPaint);

            using var sep = new SKPaint { Color = border.WithAlpha(160).ToSKColor(), StrokeWidth = 1f };
            canvas.DrawLine(hRect.Left, hRect.Bottom, hRect.Right, hRect.Bottom, sep);
        }

        RectF content = tree.GetContentRect();
        canvas.Save();
        canvas.ClipRect(ToSKRect(content), SKClipOperation.Intersect, true);

        var visible = tree.GetVisibleNodes();
        float fontSize = tree.FontSize ?? style?.FontSize ?? 13f;
        using var nodeFont = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        using var nodeBoldFont = CreateFont(theme.Typography.FontFamily, fontSize, bold: true);
        using var badgeFont = CreateFont(theme.Typography.FontFamily, 10f, bold: true);

        for (int i = 0; i < visible.Count; i++)
        {
            var (node, depth) = visible[i];
            RectF rowRect = tree.GetRowRect(i);
            if (rowRect.Bottom < content.Y - 2f || rowRect.Y > content.Bottom + 2f)
                continue;

            SKRect skRow = ToSKRect(rowRect);
            bool isSelected = ReferenceEquals(tree.SelectedNode, node);
            bool isHovered = tree.HoveredVisibleIndex == i && node.IsEnabled;

            if (isSelected)
            {
                using var selPaint = new SKPaint { Color = selectedBg.ToSKColor() };
                canvas.DrawRect(skRow, selPaint);
                using var bar = new SKPaint { Color = theme.AccentColor.ToSKColor() };
                canvas.DrawRect(new SKRect(skRow.Left, skRow.Top + 2f, skRow.Left + 3f, skRow.Bottom - 2f), bar);
            }
            else if (isHovered)
            {
                using var hovPaint = new SKPaint { Color = hoverBg.ToSKColor() };
                canvas.DrawRect(skRow, hovPaint);
            }

            // Linhas verticais de hierarquia por nível
            if (tree.ShowLines && depth > 0)
            {
                using var lp = new SKPaint { Color = lineCol.ToSKColor(), StrokeWidth = 1f };
                for (int d = 0; d < depth; d++)
                {
                    float lx = rowRect.X + 16f + d * tree.IndentWidth;
                    canvas.DrawLine(lx, rowRect.Y, lx, rowRect.Bottom, lp);
                }
                float connX = rowRect.X + 16f + (depth - 1) * tree.IndentWidth;
                canvas.DrawLine(connX, rowRect.CenterY, connX + tree.IndentWidth * 0.65f, rowRect.CenterY, lp);
            }

            RectF chevronRect = tree.GetChevronRect(i, depth);
            if (node.HasChildren)
            {
                using var chevPaint = new SKPaint
                {
                    Color = (isSelected ? theme.AccentColor : theme.MutedTextColor).ToSKColor(),
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 1.6f,
                    StrokeCap = SKStrokeCap.Round,
                    StrokeJoin = SKStrokeJoin.Round,
                    IsAntialias = true
                };
                float cx = chevronRect.CenterX;
                float cy = chevronRect.CenterY;
                using var path = new SKPath();
                if (node.IsExpanded)
                {
                    path.MoveTo(cx - 4f, cy - 2f);
                    path.LineTo(cx, cy + 2.5f);
                    path.LineTo(cx + 4f, cy - 2f);
                }
                else
                {
                    path.MoveTo(cx - 2f, cy - 4f);
                    path.LineTo(cx + 2.5f, cy);
                    path.LineTo(cx - 2f, cy + 4f);
                }
                canvas.DrawPath(path, chevPaint);
            }

            float cursorX = chevronRect.Right + 2f;
            FormigaColor fg = node.TextColor ?? baseText;
            if (!node.IsEnabled)
                fg = fg.WithAlpha(105);

            string? icon = node.Icon ?? (node.HasChildren ? "open" : "file");
            DrawVectorIcon(canvas, icon, new RectF(cursorX, rowRect.CenterY - 7f, 14f, 14f), (isSelected ? theme.AccentColor : fg).ToSKColor());
            cursorX += 20f;

            float rightPad = 8f;
            if (!string.IsNullOrWhiteSpace(node.Badge))
            {
                float bw = Math.Clamp(badgeFont.MeasureText(node.Badge) + 12f, 22f, 64f);
                var bRect = new SKRect(skRow.Right - bw - 8f, skRow.MidY - 8.5f, skRow.Right - 8f, skRow.MidY + 8.5f);
                using var bRRect = new SKRoundRect(bRect, 8.5f, 8.5f);
                using var bBg = new SKPaint { Color = theme.AccentColor.WithAlpha(32).ToSKColor(), IsAntialias = true };
                using var bFg = new SKPaint { Color = theme.AccentColor.ToSKColor(), IsAntialias = true };
                canvas.DrawRoundRect(bRRect, bBg);
                SKFontMetrics bm = badgeFont.Metrics;
                canvas.DrawText(node.Badge, bRect.MidX, bRect.MidY - (bm.Ascent + bm.Descent) * 0.5f, SKTextAlign.Center, badgeFont, bFg);
                rightPad = bw + 14f;
            }

            canvas.Save();
            canvas.ClipRect(new SKRect(cursorX, skRow.Top, Math.Max(cursorX + 8f, skRow.Right - rightPad), skRow.Bottom));
            SKFont f = isSelected || node.HasChildren ? nodeBoldFont : nodeFont;
            using var fgPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
            SKFontMetrics fm = f.Metrics;
            canvas.DrawText(node.Text, cursorX, skRow.MidY - (fm.Ascent + fm.Descent) * 0.5f, SKTextAlign.Left, f, fgPaint);
            canvas.Restore();
        }

        canvas.Restore();

        if (tree.HasVerticalScrollbar)
            DrawSimpleScrollbar(canvas, tree.GetVerticalScrollbarTrackRect(), tree.GetVerticalScrollbarThumbRect(), tree.IsVerticalScrollbarHovered, theme, isHorizontal: false);

        canvas.Restore();

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = tree.IsFocused ? 1.6f : (style?.BorderWidth ?? 1.1f),
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);
    }

    private void DrawWebBrowser(SKCanvas canvas, FormigaWebBrowser browser, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(browser);

        float radius = browser.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        FormigaColor accent = browser.AccentColor ?? theme.AccentColor;
        FormigaColor chromeBg = theme.IsDark ? FormigaColor.FromHex("#2A2E39") : FormigaColor.FromHex("#EEF2F7");
        FormigaColor pageBg = browser.DocumentBackgroundColor ?? browser.BackgroundColor ?? style?.BackgroundColor ?? FormigaColor.White;
        FormigaColor border = browser.IsFocused
            ? accent
            : (browser.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor);

        SKRect rect = ToSKRect(browser.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        using (var bgPaint = new SKPaint { Color = pageBg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        canvas.Save();
        canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);

        // 1. Barra de navegação superior (Voltar, Avançar, Recarregar, Endereço, Ir, Externo)
        if (browser.ShowNavigationBar)
        {
            RectF navBar = browser.GetNavigationBarRect();
            using (var navBg = new SKPaint { Color = chromeBg.ToSKColor() })
                canvas.DrawRect(ToSKRect(navBar), navBg);

            var (backBtn, fwdBtn, reloadBtn, addrRect, goBtn, extBtn) = browser.GetNavigationControlRects();
            using var navFont = CreateFont(theme.Typography.FontFamily, 12f, bold: true);
            using var addrFont = CreateFont(theme.Typography.FontFamily, 12f, bold: false);

            DrawBrowserNavButton(canvas, backBtn, "←", browser.CanGoBack, browser.HoveredAction == WebBrowserAction.Back, theme, navFont);
            DrawBrowserNavButton(canvas, fwdBtn, "→", browser.CanGoForward, browser.HoveredAction == WebBrowserAction.Forward, theme, navFont);
            DrawBrowserNavButton(canvas, reloadBtn, "↻", true, browser.HoveredAction == WebBrowserAction.Reload, theme, navFont);
            DrawBrowserNavButton(canvas, goBtn, "Ir", true, browser.HoveredAction == WebBrowserAction.Go, theme, navFont, accentFill: accent);
            DrawBrowserNavButton(canvas, extBtn, "↗", true, browser.HoveredAction == WebBrowserAction.OpenExternal, theme, navFont);

            // Caixa de endereço URL
            SKRect skAddr = ToSKRect(addrRect);
            using var addrRRect = new SKRoundRect(skAddr, 6f, 6f);
            using (var addrFill = new SKPaint { Color = (theme.IsDark ? FormigaColor.FromHex("#1D2028") : FormigaColor.White).ToSKColor(), IsAntialias = true })
                canvas.DrawRoundRect(addrRRect, addrFill);

            using (var addrBorder = new SKPaint
            {
                Color = (browser.IsAddressFocused ? accent : theme.SurfaceBorderColor).ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = browser.IsAddressFocused ? 1.6f : 1f,
                IsAntialias = true
            })
                canvas.DrawRoundRect(addrRRect, addrBorder);

            canvas.Save();
            canvas.ClipRect(new SKRect(skAddr.Left + 8f, skAddr.Top, skAddr.Right - 8f, skAddr.Bottom));
            using (var addrTextPaint = new SKPaint { Color = theme.TextColor.ToSKColor(), IsAntialias = true })
            {
                SKFontMetrics am = addrFont.Metrics;
                string shownAddr = browser.IsAddressFocused ? browser.AddressText + "|" : browser.AddressText;
                canvas.DrawText(shownAddr, skAddr.Left + 8f, skAddr.MidY - (am.Ascent + am.Descent) * 0.5f, SKTextAlign.Left, addrFont, addrTextPaint);
            }
            canvas.Restore();

            using (var sep = new SKPaint { Color = theme.SurfaceBorderColor.WithAlpha(180).ToSKColor(), StrokeWidth = 1f })
                canvas.DrawLine(navBar.X, navBar.Bottom - 0.5f, navBar.Right, navBar.Bottom - 0.5f, sep);

            if (browser.IsLoading)
            {
                using var loadBar = new SKPaint { Color = accent.ToSKColor() };
                canvas.DrawRect(new SKRect(navBar.X, navBar.Bottom - 2.5f, navBar.X + navBar.Width * 0.65f, navBar.Bottom), loadBar);
            }
        }

        // 2. Viewport Web renderizando os blocos HTML/CSS
        RectF vp = browser.GetContentViewportRect();
        canvas.Save();
        canvas.ClipRect(ToSKRect(vp), SKClipOperation.Intersect, true);

        using (var docBg = new SKPaint { Color = pageBg.ToSKColor() })
            canvas.DrawRect(ToSKRect(vp), docBg);

        bool darkPage = (pageBg.R * 0.299f + pageBg.G * 0.587f + pageBg.B * 0.114f) < 120f;
        FormigaColor defaultDocText = darkPage ? FormigaColor.FromHex("#F1F5F9") : FormigaColor.FromHex("#1E293B");
        FormigaColor mutedDocText = darkPage ? FormigaColor.FromHex("#94A3B8") : FormigaColor.FromHex("#475569");

        using var h1Font = CreateFont(theme.Typography.FontFamily, 22f, bold: true);
        using var h2Font = CreateFont(theme.Typography.FontFamily, 17f, bold: true);
        using var h3Font = CreateFont(theme.Typography.FontFamily, 14.5f, bold: true);
        using var bodyFont = CreateFont(theme.Typography.FontFamily, 13.5f, bold: false);
        using var codeFont = CreateFont("Consolas", 12.5f, bold: false);

        const float padX = 18f;
        const float padY = 14f;
        float contentW = Math.Max(80f, vp.Width - padX * 2f);
        float y = vp.Y + padY - browser.ScrollY;
        float startY = y;
        var linkRegions = new List<WebLinkHitRegion>();

        if (browser.IsLoading && browser.DocumentBlocks.Count == 0)
        {
            using var loadPaint = new SKPaint { Color = mutedDocText.ToSKColor(), IsAntialias = true };
            SKFontMetrics bm = bodyFont.Metrics;
            canvas.DrawText($"Carregando {browser.Url}...", vp.CenterX, vp.CenterY - (bm.Ascent + bm.Descent) * 0.5f, SKTextAlign.Center, bodyFont, loadPaint);
        }
        else
        {
            foreach (WebDocumentBlock block in browser.DocumentBlocks)
            {
                if (block.Kind == WebBlockKind.Divider)
                {
                    y += 6f;
                    using var hrPaint = new SKPaint { Color = theme.SurfaceBorderColor.ToSKColor(), StrokeWidth = 1f };
                    canvas.DrawLine(vp.X + padX, y, vp.X + padX + contentW, y, hrPaint);
                    y += 12f;
                    continue;
                }

                if (block.Kind == WebBlockKind.Image && !string.IsNullOrWhiteSpace(block.ImageUrl))
                {
                    SKBitmap? bmp = browser.GetCachedImage(block.ImageUrl);
                    if (bmp is not null)
                    {
                        float scale = Math.Min(1f, contentW / Math.Max(1, bmp.Width));
                        float drawW = bmp.Width * scale;
                        float drawH = Math.Min(260f, bmp.Height * scale);
                        if (y + drawH >= vp.Y && y <= vp.Bottom)
                            canvas.DrawBitmap(bmp, new SKRect(vp.X + padX, y, vp.X + padX + drawW, y + drawH));
                        y += drawH + 12f;
                    }
                    else if (!string.IsNullOrWhiteSpace(block.Text))
                    {
                        using var altPaint = new SKPaint { Color = mutedDocText.ToSKColor(), IsAntialias = true };
                        canvas.DrawText($"[Imagem: {block.Text}]", vp.X + padX, y + 14f, SKTextAlign.Left, bodyFont, altPaint);
                        y += 24f;
                    }
                    continue;
                }

                SKFont font = block.Kind switch
                {
                    WebBlockKind.Heading1 => h1Font,
                    WebBlockKind.Heading2 => h2Font,
                    WebBlockKind.Heading3 => h3Font,
                    WebBlockKind.CodeBlock => codeFont,
                    _ => bodyFont
                };

                float lineH = block.Kind switch
                {
                    WebBlockKind.Heading1 => 29f,
                    WebBlockKind.Heading2 => 23f,
                    WebBlockKind.Heading3 => 20f,
                    _ => 19f
                };

                float leftIndent = block.Kind switch
                {
                    WebBlockKind.ListItem => 16f,
                    WebBlockKind.Quote => 14f,
                    WebBlockKind.CodeBlock => 10f,
                    _ => 0f
                };

                string textToWrap = block.Kind == WebBlockKind.ListItem ? $"• {block.Text}" : block.Text;
                List<string> lines = WrapTextLines(textToWrap, font, Math.Max(60f, contentW - leftIndent * 2f));
                float blockH = lines.Count * lineH + (block.Kind is WebBlockKind.CodeBlock or WebBlockKind.Quote ? 12f : 0f);

                if (block.BackgroundColor.HasValue || block.Kind == WebBlockKind.CodeBlock || block.Kind == WebBlockKind.Quote)
                {
                    FormigaColor boxBg = block.BackgroundColor
                        ?? (block.Kind == WebBlockKind.CodeBlock
                            ? (darkPage ? FormigaColor.FromHex("#1E293B") : FormigaColor.FromHex("#F1F5F9"))
                            : accent.WithAlpha(20));

                    var boxRect = new SKRect(vp.X + padX, y - 2f, vp.X + padX + contentW, y + blockH + 2f);
                    using var boxRRect = new SKRoundRect(boxRect, 6f, 6f);
                    using var boxPaint = new SKPaint { Color = boxBg.ToSKColor(), IsAntialias = true };
                    canvas.DrawRoundRect(boxRRect, boxPaint);

                    if (block.Kind == WebBlockKind.Quote)
                    {
                        using var bar = new SKPaint { Color = accent.ToSKColor() };
                        canvas.DrawRect(new SKRect(boxRect.Left, boxRect.Top, boxRect.Left + 3.5f, boxRect.Bottom), bar);
                    }
                }

                FormigaColor fg = block.TextColor ?? (block.Kind == WebBlockKind.Link ? accent : defaultDocText);
                bool isHoveredLink = block.Kind == WebBlockKind.Link
                    && !string.IsNullOrWhiteSpace(block.Href)
                    && string.Equals(browser.HoveredLinkHref, block.Href, StringComparison.OrdinalIgnoreCase);

                using var textPaint = new SKPaint { Color = (isHoveredLink ? Lighten(fg, 0.15f) : fg).ToSKColor(), IsAntialias = true };
                SKFontMetrics fm = font.Metrics;
                float textStartY = y + (block.Kind is WebBlockKind.CodeBlock or WebBlockKind.Quote ? 6f : 0f);
                float maxLineW = 0f;

                for (int li = 0; li < lines.Count; li++)
                {
                    float ly = textStartY + li * lineH;
                    float drawX = vp.X + padX + leftIndent;
                    float lw = font.MeasureText(lines[li]);
                    if (lw > maxLineW) maxLineW = lw;

                    if (ly + lineH >= vp.Y - 4f && ly <= vp.Bottom + 4f)
                    {
                        float baselineY = ly - fm.Ascent;
                        canvas.DrawText(lines[li], drawX, baselineY, SKTextAlign.Left, font, textPaint);

                        if (block.Kind == WebBlockKind.Link)
                        {
                            using var ul = new SKPaint { Color = fg.ToSKColor(), StrokeWidth = isHoveredLink ? 1.5f : 1f };
                            canvas.DrawLine(drawX, baselineY + 2f, drawX + lw, baselineY + 2f, ul);
                        }
                    }
                }

                if (block.Kind == WebBlockKind.Link && !string.IsNullOrWhiteSpace(block.Href))
                {
                    linkRegions.Add(new WebLinkHitRegion
                    {
                        Bounds = new RectF(vp.X + padX + leftIndent, textStartY, Math.Max(40f, maxLineW), Math.Max(lineH, lines.Count * lineH)),
                        Href = block.Href,
                        Text = block.Text
                    });
                }

                y += blockH + (block.Kind is WebBlockKind.Heading1 or WebBlockKind.Heading2 ? 10f : 8f);
            }
        }

        browser.SetLayoutMetrics(Math.Max(0f, (y - startY) + padY * 2f), linkRegions);
        canvas.Restore();

        if (browser.HasVerticalScrollbar)
            DrawSimpleScrollbar(canvas, browser.GetVerticalScrollbarTrackRect(), browser.GetVerticalScrollbarThumbRect(), browser.IsVerticalScrollbarHovered, theme, isHorizontal: false);

        // 3. Barra de status inferior
        if (browser.ShowStatusBar)
        {
            RectF status = browser.GetStatusBarRect();
            using (var sBg = new SKPaint { Color = chromeBg.ToSKColor() })
                canvas.DrawRect(ToSKRect(status), sBg);
            using (var sSep = new SKPaint { Color = theme.SurfaceBorderColor.WithAlpha(160).ToSKColor(), StrokeWidth = 1f })
                canvas.DrawLine(status.X, status.Y + 0.5f, status.Right, status.Y + 0.5f, sSep);

            using var sFont = CreateFont(theme.Typography.FontFamily, 11f, bold: false);
            using var sPaint = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true };
            SKFontMetrics sm = sFont.Metrics;
            string sText = !string.IsNullOrWhiteSpace(browser.HoveredLinkHref)
                ? $"Link: {browser.HoveredLinkHref}"
                : browser.StatusMessage;

            canvas.Save();
            canvas.ClipRect(new SKRect(status.X + 8f, status.Y, status.Right - 8f, status.Bottom));
            canvas.DrawText(sText, status.X + 8f, status.CenterY - (sm.Ascent + sm.Descent) * 0.5f, SKTextAlign.Left, sFont, sPaint);
            canvas.Restore();
        }

        canvas.Restore();

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = browser.IsFocused ? 1.6f : (style?.BorderWidth ?? 1.1f),
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);
    }

    private static void DrawBrowserNavButton(
        SKCanvas canvas,
        RectF rect,
        string glyph,
        bool enabled,
        bool hovered,
        FormigaTheme theme,
        SKFont font,
        FormigaColor? accentFill = null)
    {
        SKRect sk = ToSKRect(rect);
        using var rrect = new SKRoundRect(sk, 5f, 5f);

        FormigaColor bg = accentFill.HasValue
            ? (hovered ? Lighten(accentFill.Value, 0.1f) : accentFill.Value)
            : (hovered && enabled
                ? (theme.IsDark ? FormigaColor.FromHex("#3A3F4E") : FormigaColor.FromHex("#DCE3EE"))
                : (theme.IsDark ? FormigaColor.FromHex("#323744") : FormigaColor.FromHex("#E4EAF2")));

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        FormigaColor fg = accentFill.HasValue ? FormigaColor.White : (enabled ? theme.TextColor : theme.MutedTextColor.WithAlpha(95));
        using var fgPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
        SKFontMetrics m = font.Metrics;
        canvas.DrawText(glyph, sk.MidX, sk.MidY - (m.Ascent + m.Descent) * 0.5f, SKTextAlign.Center, font, fgPaint);
    }

    private static List<string> WrapTextLines(string text, SKFont font, float maxWidth)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(text))
            return result;

        foreach (string paragraph in text.Replace("\r\n", "\n").Split('\n'))
        {
            string[] words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                result.Add(string.Empty);
                continue;
            }

            string current = words[0];
            for (int i = 1; i < words.Length; i++)
            {
                string candidate = current + " " + words[i];
                if (font.MeasureText(candidate) <= maxWidth)
                {
                    current = candidate;
                }
                else
                {
                    result.Add(current);
                    current = words[i];
                }
            }
            result.Add(current);
        }

        return result;
    }
}
