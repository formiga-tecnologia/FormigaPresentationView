using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.Rendering;

public sealed partial class SkiaRenderer
{
    private void DrawPageOverlays(SKCanvas canvas, FormigaPage page, RenderContext context)
    {
        // 1. ComboBox dropdowns abertos (inclusive dentro de painéis)
        foreach (FormigaView view in page.EnumerateAllViews())
        {
            if (view is FormigaComboBox { IsVisible: true, IsOpen: true } combo)
                DrawComboBoxDropdown(canvas, combo, context);
            else if (view is FormigaDateTimePicker { IsVisible: true, IsOpen: true } picker)
                DrawDateTimePickerPopup(canvas, picker, context);
        }

        // 2. MenuBar dropdowns expandidos
        foreach (FormigaView view in page.EnumerateAllViews())
        {
            if (view is FormigaMenuBar { IsVisible: true, IsExpanded: true } menuBar)
                DrawMenuBarDropdown(canvas, menuBar, page, context);
        }

        // 3. Tooltips de ToolBar em hover
        foreach (FormigaView view in page.EnumerateAllViews())
        {
            if (view is FormigaToolBar { IsVisible: true } tb && tb.HoveredItemIndex >= 0 && tb.HoveredItemIndex < tb.Items.Count)
            {
                ToolBarItem item = tb.Items[tb.HoveredItemIndex];
                if (!item.IsSeparator && !string.IsNullOrWhiteSpace(item.Tooltip))
                    DrawToolBarTooltip(canvas, tb, tb.HoveredItemIndex, item.Tooltip, context);
            }
        }
    }

    private static void DrawPanelScrollbars(SKCanvas canvas, FormigaPanel panel, FormigaTheme theme)
    {
        SKColor trackBg = theme.IsDark
            ? new SKColor(28, 30, 36, 210)
            : new SKColor(228, 233, 241, 215);
        SKColor thumbNormal = theme.IsDark
            ? new SKColor(125, 134, 150, 180)
            : new SKColor(148, 160, 178, 185);
        SKColor thumbHover = theme.AccentColor.WithAlpha(220).ToSKColor();

        if (panel.HasVerticalScrollbar)
        {
            RectF track = panel.GetVerticalScrollbarTrackRect();
            RectF thumb = panel.GetVerticalScrollbarThumbRect();

            using (var trackPaint = new SKPaint { Color = trackBg, IsAntialias = true })
                canvas.DrawRect(ToSKRect(track), trackPaint);

            using var thumbRRect = new SKRoundRect(ToSKRect(thumb), thumb.Width * 0.5f, thumb.Width * 0.5f);
            using var thumbPaint = new SKPaint
            {
                Color = panel.IsVerticalScrollbarHovered ? thumbHover : thumbNormal,
                IsAntialias = true
            };
            canvas.DrawRoundRect(thumbRRect, thumbPaint);
        }

        if (panel.HasHorizontalScrollbar)
        {
            RectF track = panel.GetHorizontalScrollbarTrackRect();
            RectF thumb = panel.GetHorizontalScrollbarThumbRect();

            using (var trackPaint = new SKPaint { Color = trackBg, IsAntialias = true })
                canvas.DrawRect(ToSKRect(track), trackPaint);

            using var thumbRRect = new SKRoundRect(ToSKRect(thumb), thumb.Height * 0.5f, thumb.Height * 0.5f);
            using var thumbPaint = new SKPaint
            {
                Color = panel.IsHorizontalScrollbarHovered ? thumbHover : thumbNormal,
                IsAntialias = true
            };
            canvas.DrawRoundRect(thumbRRect, thumbPaint);
        }

        if (panel.HasVerticalScrollbar && panel.HasHorizontalScrollbar)
        {
            float s = panel.ScrollbarThickness;
            var corner = new SKRect(panel.Bounds.Right - s, panel.Bounds.Bottom - s, panel.Bounds.Right, panel.Bounds.Bottom);
            using var cornerPaint = new SKPaint { Color = trackBg };
            canvas.DrawRect(corner, cornerPaint);
        }
    }

    private void DrawMenuBar(SKCanvas canvas, FormigaMenuBar menuBar, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(menuBar);
        SKRect barRect = ToSKRect(menuBar.Bounds);

        // Fundo da barra superior
        using (var bgPaint = new SKPaint { IsAntialias = true })
        {
            if (menuBar.BackgroundColor.HasValue || style?.BackgroundColor is not null)
            {
                bgPaint.Color = (menuBar.BackgroundColor ?? style!.BackgroundColor!.Value).ToSKColor();
            }
            else
            {
                bgPaint.Shader = SKShader.CreateLinearGradient(
                    new SKPoint(barRect.Left, barRect.Top),
                    new SKPoint(barRect.Left, barRect.Bottom),
                    new[] { theme.TitleBarStart.ToSKColor(), theme.TitleBarEnd.ToSKColor() },
                    SKShaderTileMode.Clamp);
            }

            canvas.DrawRect(barRect, bgPaint);
        }

        // Borda inferior sutil
        using (var sepPaint = new SKPaint { Color = theme.SurfaceBorderColor.WithAlpha(180).ToSKColor(), StrokeWidth = 1f })
            canvas.DrawLine(barRect.Left, barRect.Bottom, barRect.Right, barRect.Bottom, sepPaint);

        float fontSize = menuBar.FontSize ?? style?.FontSize ?? 13.5f;
        using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        SKFontMetrics metrics = font.Metrics;

        FormigaColor baseText = menuBar.TextColor ?? style?.ForegroundColor ?? theme.TitleBarTextColor;
        FormigaColor hoverBg = menuBar.HoverColor ?? style?.HoverBackgroundColor ?? theme.AccentColor.WithAlpha(35);

        bool hasWindowControls = menuBar.HasWindowControls;
        var (minRect, maxRect, closeRect) = hasWindowControls
            ? menuBar.GetWindowButtonRects()
            : default;

        if (hasWindowControls)
        {
            canvas.Save();
            float itemsClipRight = MathF.Max(barRect.Left, minRect.X - 4f);
            canvas.ClipRect(new SKRect(barRect.Left, barRect.Top, itemsClipRight, barRect.Bottom));
        }

        for (int i = 0; i < menuBar.Items.Count; i++)
        {
            MenuBarItem item = menuBar.Items[i];
            RectF itemRect = menuBar.GetTopItemRect(i);
            bool isOpen = menuBar.OpenMenuIndex == i;
            bool isHovered = menuBar.HoveredTopIndex == i;

            if (isOpen || isHovered)
            {
                using var pill = new SKRoundRect(ToSKRect(itemRect), 5f, 5f);
                using var fill = new SKPaint
                {
                    Color = isOpen ? theme.AccentColor.ToSKColor() : hoverBg.ToSKColor(),
                    IsAntialias = true
                };
                canvas.DrawRoundRect(pill, fill);
            }

            FormigaColor textColor = isOpen ? FormigaColor.White : baseText;
            if (!item.IsEnabled)
                textColor = textColor.WithAlpha(110);

            using var textPaint = new SKPaint { Color = textColor.ToSKColor(), IsAntialias = true };
            float baselineY = itemRect.CenterY - (metrics.Ascent + metrics.Descent) * 0.5f;
            canvas.DrawText(item.Text, itemRect.CenterX, baselineY, SKTextAlign.Center, font, textPaint);
        }

        if (hasWindowControls)
        {
            canvas.Restore();
            DrawMenuBarWindowControls(canvas, menuBar, minRect, maxRect, closeRect, baseText, theme);
        }
    }

    private static void DrawMenuBarWindowControls(
        SKCanvas canvas,
        FormigaMenuBar menuBar,
        RectF minRect,
        RectF maxRect,
        RectF closeRect,
        FormigaColor baseText,
        FormigaTheme theme)
    {
        bool isMaximized = menuBar.OwnerPage is { DisplayMode: WindowDisplayMode.Maximized };
        bool canMaximize = menuBar.OwnerPage?.Resizable ?? true;

        SKColor normalHoverBg = theme.IsDark
            ? new SKColor(255, 255, 255, 28)
            : new SKColor(0, 0, 0, 20);
        SKColor normalPressBg = theme.IsDark
            ? new SKColor(255, 255, 255, 48)
            : new SKColor(0, 0, 0, 36);

        // 1. Botão Minimizar
        bool minHovered = menuBar.HoveredWindowButton == MenuBarWindowButton.Minimize;
        bool minPressed = menuBar.PressedWindowButton == MenuBarWindowButton.Minimize;
        if (minHovered || minPressed)
        {
            using var bgPaint = new SKPaint
            {
                Color = minPressed ? normalPressBg : normalHoverBg,
                IsAntialias = true
            };
            canvas.DrawRect(ToSKRect(minRect), bgPaint);
        }

        using (var minIconPaint = new SKPaint
        {
            Color = baseText.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.4f,
            StrokeCap = SKStrokeCap.Round,
            IsAntialias = true
        })
        {
            float cx = minRect.CenterX;
            float cy = minRect.CenterY + 1f;
            canvas.DrawLine(cx - 5f, cy, cx + 5f, cy, minIconPaint);
        }

        // 2. Botão Maximizar / Restaurar
        bool maxHovered = canMaximize && menuBar.HoveredWindowButton == MenuBarWindowButton.Maximize;
        bool maxPressed = canMaximize && menuBar.PressedWindowButton == MenuBarWindowButton.Maximize;
        if (maxHovered || maxPressed)
        {
            using var bgPaint = new SKPaint
            {
                Color = maxPressed ? normalPressBg : normalHoverBg,
                IsAntialias = true
            };
            canvas.DrawRect(ToSKRect(maxRect), bgPaint);
        }

        using (var maxIconPaint = new SKPaint
        {
            Color = (canMaximize ? baseText : baseText.WithAlpha(90)).ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.3f,
            IsAntialias = true
        })
        {
            float cx = maxRect.CenterX;
            float cy = maxRect.CenterY;
            if (isMaximized)
            {
                // Ícone de restaurar (dois quadrados sobrepostos)
                const float size = 7.5f;
                float frontLeft = cx - 4.8f;
                float frontTop = cy - 2.3f;
                canvas.DrawRect(new SKRect(frontLeft, frontTop, frontLeft + size, frontTop + size), maxIconPaint);

                float backLeft = frontLeft + 2.2f;
                float backTop = frontTop - 2.2f;
                using var backPath = new SKPath();
                backPath.MoveTo(backLeft, frontTop);
                backPath.LineTo(backLeft, backTop);
                backPath.LineTo(backLeft + size, backTop);
                backPath.LineTo(backLeft + size, backTop + size);
                backPath.LineTo(frontLeft + size, backTop + size);
                canvas.DrawPath(backPath, maxIconPaint);
            }
            else
            {
                // Ícone de maximizar (quadrado nítido)
                const float half = 4.6f;
                canvas.DrawRect(new SKRect(cx - half, cy - half, cx + half, cy + half), maxIconPaint);
            }
        }

        // 3. Botão Fechar
        bool closeHovered = menuBar.HoveredWindowButton == MenuBarWindowButton.Close;
        bool closePressed = menuBar.PressedWindowButton == MenuBarWindowButton.Close;
        if (closeHovered || closePressed)
        {
            using var bgPaint = new SKPaint
            {
                Color = closePressed
                    ? new SKColor(197, 15, 31, 255)
                    : new SKColor(232, 17, 35, 255),
                IsAntialias = true
            };
            canvas.DrawRect(ToSKRect(closeRect), bgPaint);
        }

        using (var closeIconPaint = new SKPaint
        {
            Color = (closeHovered || closePressed) ? SKColors.White : baseText.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.4f,
            StrokeCap = SKStrokeCap.Round,
            IsAntialias = true
        })
        {
            float cx = closeRect.CenterX;
            float cy = closeRect.CenterY;
            const float half = 4.6f;
            canvas.DrawLine(cx - half, cy - half, cx + half, cy + half, closeIconPaint);
            canvas.DrawLine(cx + half, cy - half, cx - half, cy + half, closeIconPaint);
        }
    }

    private void DrawMenuBarDropdown(SKCanvas canvas, FormigaMenuBar menuBar, FormigaPage page, RenderContext context)
    {
        if (!menuBar.IsExpanded)
            return;

        FormigaTheme theme = context.Theme;
        MenuBarItem menu = menuBar.Items[menuBar.OpenMenuIndex];
        RectF containerBounds = page.GetClientRect(theme.TitleBarHeight);
        RectF dropdown = menuBar.GetDropdownRect(menuBar.OpenMenuIndex, containerBounds);
        FormigaColor bg = menuBar.DropdownBackgroundColor ?? (theme.IsDark ? FormigaColor.FromHex("#2C2F36") : FormigaColor.White);

        DrawFloatingMenuSurface(canvas, dropdown, bg, theme.SurfaceBorderColor, 8f, theme);

        using var font = CreateFont(theme.Typography.FontFamily, 13f, bold: false);
        using var shortcutFont = CreateFont(theme.Typography.FontFamily, 11.5f, bold: false);

        for (int i = 0; i < menu.Options.Count; i++)
        {
            MenuOption opt = menu.Options[i];
            RectF optRect = menuBar.GetDropdownOptionRect(menuBar.OpenMenuIndex, i, containerBounds);
            bool isHovered = menuBar.HoveredOptionIndex == i && opt.IsEnabled;
            DrawMenuOptionRow(canvas, opt, optRect, isHovered, theme, font, shortcutFont);
        }
    }

    private void DrawContextMenu(SKCanvas canvas, FormigaContextMenu menu, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        FormigaColor bg = menu.BackgroundColor ?? (theme.IsDark ? FormigaColor.FromHex("#2A2D34") : FormigaColor.White);
        FormigaColor border = menu.BorderColor ?? theme.SurfaceBorderColor;
        float radius = menu.CornerRadius ?? 8f;

        DrawFloatingMenuSurface(canvas, menu.Bounds, bg, border, radius, theme);

        using var font = CreateFont(theme.Typography.FontFamily, 13f, bold: false);
        using var shortcutFont = CreateFont(theme.Typography.FontFamily, 11.5f, bold: false);

        for (int i = 0; i < menu.Items.Count; i++)
        {
            MenuOption opt = menu.Items[i];
            RectF optRect = menu.GetItemRect(i);
            bool isHovered = menu.HoveredItemIndex == i && opt.IsEnabled;
            DrawMenuOptionRow(canvas, opt, optRect, isHovered, theme, font, shortcutFont, menu.HoverColor, menu.TextColor);
        }
    }

    private static void DrawFloatingMenuSurface(
        SKCanvas canvas,
        RectF bounds,
        FormigaColor bg,
        FormigaColor border,
        float radius,
        FormigaTheme theme)
    {
        SKRect skRect = ToSKRect(bounds);
        using var rrect = new SKRoundRect(skRect, radius, radius);

        using (var shadowPaint = new SKPaint
        {
            Color = new SKColor(0, 0, 0, theme.IsDark ? (byte)140 : (byte)65),
            IsAntialias = true,
            ImageFilter = SKImageFilter.CreateDropShadowOnly(0f, 6f, 10f, 10f, new SKColor(0, 0, 0, theme.IsDark ? (byte)150 : (byte)70))
        })
            canvas.DrawRoundRect(rrect, shadowPaint);

        using (var bgPaint = new SKPaint { Color = bg.WithAlpha(248).ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);
    }

    private static void DrawMenuOptionRow(
        SKCanvas canvas,
        MenuOption opt,
        RectF optRect,
        bool isHovered,
        FormigaTheme theme,
        SKFont font,
        SKFont shortcutFont,
        FormigaColor? customHover = null,
        FormigaColor? customText = null)
    {
        if (opt.IsSeparator)
        {
            float midY = optRect.CenterY;
            using var sepPaint = new SKPaint
            {
                Color = theme.SurfaceBorderColor.WithAlpha(135).ToSKColor(),
                StrokeWidth = 1f
            };
            canvas.DrawLine(optRect.X + 8f, midY, optRect.Right - 8f, midY, sepPaint);
            return;
        }

        if (isHovered)
        {
            using var hlRRect = new SKRoundRect(ToSKRect(optRect), 5f, 5f);
            using var hlPaint = new SKPaint
            {
                Color = (customHover ?? theme.AccentColor).ToSKColor(),
                IsAntialias = true
            };
            canvas.DrawRoundRect(hlRRect, hlPaint);
        }

        FormigaColor fg = isHovered ? FormigaColor.White : (customText ?? theme.TextColor);
        if (!opt.IsEnabled)
            fg = fg.WithAlpha(105);

        SKFontMetrics m = font.Metrics;
        float baselineY = optRect.CenterY - (m.Ascent + m.Descent) * 0.5f;

        if (opt.IsChecked)
        {
            using var checkPaint = new SKPaint
            {
                Color = fg.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1.8f,
                StrokeCap = SKStrokeCap.Round,
                StrokeJoin = SKStrokeJoin.Round,
                IsAntialias = true
            };
            float cx = optRect.X + 10f;
            float cy = optRect.CenterY;
            using var path = new SKPath();
            path.MoveTo(cx - 3.5f, cy);
            path.LineTo(cx - 1f, cy + 3f);
            path.LineTo(cx + 4.5f, cy - 3.5f);
            canvas.DrawPath(path, checkPaint);
        }
        else if (!string.IsNullOrWhiteSpace(opt.Icon))
        {
            DrawVectorIcon(canvas, opt.Icon, new RectF(optRect.X + 6f, optRect.CenterY - 7f, 14f, 14f), fg.ToSKColor());
        }

        float textX = optRect.X + (opt.IsChecked || !string.IsNullOrWhiteSpace(opt.Icon) ? 26f : 12f);
        using (var textPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true })
            canvas.DrawText(opt.Text, textX, baselineY, SKTextAlign.Left, font, textPaint);

        if (!string.IsNullOrWhiteSpace(opt.Shortcut))
        {
            FormigaColor scColor = isHovered ? FormigaColor.White.WithAlpha(220) : theme.MutedTextColor;
            using var scPaint = new SKPaint { Color = scColor.ToSKColor(), IsAntialias = true };
            SKFontMetrics sm = shortcutFont.Metrics;
            float scBaseY = optRect.CenterY - (sm.Ascent + sm.Descent) * 0.5f;
            canvas.DrawText(opt.Shortcut, optRect.Right - 10f, scBaseY, SKTextAlign.Right, shortcutFont, scPaint);
        }
    }

    private void DrawToolBar(SKCanvas canvas, FormigaToolBar toolBar, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(toolBar);
        SKRect barRect = ToSKRect(toolBar.Bounds);

        FormigaColor bg = toolBar.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#31343B") : FormigaColor.FromHex("#F1F4F9"));
        FormigaColor border = toolBar.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor;

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRect(barRect, bgPaint);

        using (var borderPaint = new SKPaint { Color = border.WithAlpha(170).ToSKColor(), StrokeWidth = 1f })
            canvas.DrawLine(barRect.Left, barRect.Bottom, barRect.Right, barRect.Bottom, borderPaint);

        using var labelFont = CreateFont(theme.Typography.FontFamily, 12f, bold: false);

        for (int i = 0; i < toolBar.Items.Count; i++)
        {
            ToolBarItem item = toolBar.Items[i];
            RectF itemRect = toolBar.GetItemRect(i);

            if (item.IsSeparator)
            {
                using var sepPaint = new SKPaint
                {
                    Color = border.WithAlpha(160).ToSKColor(),
                    StrokeWidth = 1.2f
                };
                canvas.DrawLine(itemRect.CenterX, itemRect.Y + 4f, itemRect.CenterX, itemRect.Bottom - 4f, sepPaint);
                continue;
            }

            bool isHovered = toolBar.HoveredItemIndex == i && item.IsEnabled;
            bool isPressed = toolBar.PressedItemIndex == i && item.IsEnabled;

            if (isHovered || isPressed || item.IsToggled)
            {
                FormigaColor btnBg = isPressed
                    ? theme.AccentColor.WithAlpha(70)
                    : (item.IsToggled ? theme.AccentColor.WithAlpha(50) : theme.AccentColor.WithAlpha(30));

                using var rrect = new SKRoundRect(ToSKRect(itemRect), 6f, 6f);
                using var fill = new SKPaint { Color = btnBg.ToSKColor(), IsAntialias = true };
                using var stroke = new SKPaint
                {
                    Color = theme.AccentColor.WithAlpha(isPressed || item.IsToggled ? (byte)180 : (byte)100).ToSKColor(),
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 1f,
                    IsAntialias = true
                };
                canvas.DrawRoundRect(rrect, fill);
                canvas.DrawRoundRect(rrect, stroke);
            }

            FormigaColor iconCol = item.IconColor ?? (item.IsToggled ? theme.AccentColor : theme.TextColor);
            if (!item.IsEnabled)
                iconCol = iconCol.WithAlpha(95);

            float iconSize = Math.Min(18f, itemRect.Height - 10f);
            float iconX = item.ShowLabel && !string.IsNullOrWhiteSpace(item.Text)
                ? itemRect.X + 8f
                : itemRect.CenterX - iconSize * 0.5f;
            float iconY = itemRect.CenterY - iconSize * 0.5f;

            DrawVectorIcon(canvas, item.Icon, new RectF(iconX, iconY, iconSize, iconSize), iconCol.ToSKColor());

            if (item.ShowLabel && !string.IsNullOrWhiteSpace(item.Text))
            {
                using var textPaint = new SKPaint { Color = iconCol.ToSKColor(), IsAntialias = true };
                SKFontMetrics m = labelFont.Metrics;
                float baselineY = itemRect.CenterY - (m.Ascent + m.Descent) * 0.5f;
                canvas.DrawText(item.Text, iconX + iconSize + 6f, baselineY, SKTextAlign.Left, labelFont, textPaint);
            }
        }
    }

    private void DrawToolBarTooltip(SKCanvas canvas, FormigaToolBar toolBar, int itemIndex, string tooltip, RenderContext context)
    {
        RectF itemRect = toolBar.GetItemRect(itemIndex);
        using var font = CreateFont(context.Theme.Typography.FontFamily, 11.5f, bold: false);
        float textW = font.MeasureText(tooltip);
        float boxW = textW + 16f;
        float boxH = 24f;
        float boxX = Math.Clamp(itemRect.CenterX - boxW * 0.5f, 6f, Math.Max(6f, context.LogicalWidth - boxW - 6f));
        float boxY = itemRect.Bottom + 6f;

        var rect = new SKRect(boxX, boxY, boxX + boxW, boxY + boxH);
        using var rrect = new SKRoundRect(rect, 5f, 5f);
        using var bgPaint = new SKPaint { Color = new SKColor(24, 28, 36, 238), IsAntialias = true };
        using var textPaint = new SKPaint { Color = SKColors.White, IsAntialias = true };

        canvas.DrawRoundRect(rrect, bgPaint);
        SKFontMetrics m = font.Metrics;
        float baselineY = rect.MidY - (m.Ascent + m.Descent) * 0.5f;
        canvas.DrawText(tooltip, rect.MidX, baselineY, SKTextAlign.Center, font, textPaint);
    }

    private void DrawCheckBox(SKCanvas canvas, FormigaCheckBox checkBox, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(checkBox);
        FormigaColor accent = checkBox.AccentColor ?? style?.BackgroundColor ?? theme.AccentColor;

        float boxSize = 18f;
        float boxX = checkBox.Bounds.X + 2f;
        float boxY = checkBox.Bounds.CenterY - boxSize * 0.5f;
        SKRect boxRect = new(boxX, boxY, boxX + boxSize, boxY + boxSize);
        using var boxRRect = new SKRoundRect(boxRect, 4.5f, 4.5f);

        FormigaColor boxBg = checkBox.IsChecked
            ? accent
            : (theme.IsDark ? FormigaColor.FromHex("#20232A") : FormigaColor.White);

        if (!checkBox.IsEnabled)
            boxBg = boxBg.WithAlpha(110);

        using (var fill = new SKPaint { Color = boxBg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(boxRRect, fill);

        FormigaColor borderCol = checkBox.IsChecked
            ? accent
            : (checkBox.IsHovered || checkBox.IsFocused ? accent : theme.SurfaceBorderColor);

        using (var border = new SKPaint
        {
            Color = borderCol.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = checkBox.IsFocused ? 1.8f : 1.3f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(boxRRect, border);

        if (checkBox.IsFocused)
        {
            SKRect focusRect = new(boxRect.Left - 2.5f, boxRect.Top - 2.5f, boxRect.Right + 2.5f, boxRect.Bottom + 2.5f);
            using var focusRRect = new SKRoundRect(focusRect, 6.5f, 6.5f);
            using var focusPaint = new SKPaint
            {
                Color = theme.FocusRingColor.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2f,
                IsAntialias = true
            };
            canvas.DrawRoundRect(focusRRect, focusPaint);
        }

        if (checkBox.IsChecked)
        {
            using var checkPaint = new SKPaint
            {
                Color = SKColors.White,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2.2f,
                StrokeCap = SKStrokeCap.Round,
                StrokeJoin = SKStrokeJoin.Round,
                IsAntialias = true
            };
            using var path = new SKPath();
            path.MoveTo(boxRect.Left + 4.2f, boxRect.MidY + 0.5f);
            path.LineTo(boxRect.Left + 7.6f, boxRect.Bottom - 4.5f);
            path.LineTo(boxRect.Right - 3.8f, boxRect.Top + 4.5f);
            canvas.DrawPath(path, checkPaint);
        }

        float fontSize = checkBox.FontSize ?? style?.FontSize ?? 13.5f;
        FormigaColor textCol = checkBox.FontColor ?? style?.ForegroundColor ?? theme.TextColor;
        if (!checkBox.IsEnabled) textCol = textCol.WithAlpha(120);

        using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        using var textPaint = new SKPaint { Color = textCol.ToSKColor(), IsAntialias = true };
        SKFontMetrics m = font.Metrics;
        float baselineY = checkBox.Bounds.CenterY - (m.Ascent + m.Descent) * 0.5f;
        canvas.DrawText(checkBox.Text, boxRect.Right + 9f, baselineY, SKTextAlign.Left, font, textPaint);
    }

    private void DrawRadioButton(SKCanvas canvas, FormigaRadioButton radio, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(radio);
        FormigaColor accent = radio.AccentColor ?? style?.BackgroundColor ?? theme.AccentColor;

        float radius = 9f;
        float cx = radio.Bounds.X + radius + 2f;
        float cy = radio.Bounds.CenterY;

        FormigaColor fillCol = radio.IsChecked
            ? accent
            : (theme.IsDark ? FormigaColor.FromHex("#20232A") : FormigaColor.White);
        if (!radio.IsEnabled) fillCol = fillCol.WithAlpha(110);

        using (var bg = new SKPaint { Color = fillCol.ToSKColor(), IsAntialias = true })
            canvas.DrawCircle(cx, cy, radius, bg);

        FormigaColor borderCol = radio.IsChecked || radio.IsHovered || radio.IsFocused
            ? accent
            : theme.SurfaceBorderColor;

        using (var stroke = new SKPaint
        {
            Color = borderCol.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = radio.IsFocused ? 1.8f : 1.3f,
            IsAntialias = true
        })
            canvas.DrawCircle(cx, cy, radius, stroke);

        if (radio.IsFocused)
        {
            using var focusPaint = new SKPaint
            {
                Color = theme.FocusRingColor.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2f,
                IsAntialias = true
            };
            canvas.DrawCircle(cx, cy, radius + 2.5f, focusPaint);
        }

        if (radio.IsChecked)
        {
            using var dotPaint = new SKPaint { Color = SKColors.White, IsAntialias = true };
            canvas.DrawCircle(cx, cy, 3.8f, dotPaint);
        }

        float fontSize = radio.FontSize ?? style?.FontSize ?? 13.5f;
        FormigaColor textCol = radio.FontColor ?? style?.ForegroundColor ?? theme.TextColor;
        if (!radio.IsEnabled) textCol = textCol.WithAlpha(120);

        using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        using var textPaint = new SKPaint { Color = textCol.ToSKColor(), IsAntialias = true };
        SKFontMetrics m = font.Metrics;
        float baselineY = radio.Bounds.CenterY - (m.Ascent + m.Descent) * 0.5f;
        canvas.DrawText(radio.Text, cx + radius + 9f, baselineY, SKTextAlign.Left, font, textPaint);
    }

    private void DrawComboBox(SKCanvas canvas, FormigaComboBox combo, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(combo);
        float radius = combo.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        SKRect rect = ToSKRect(combo.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        FormigaColor bg = combo.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#22252C") : FormigaColor.White);
        FormigaColor border = combo.IsFocused || combo.IsOpen
            ? theme.AccentColor
            : (combo.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor);

        using (var fill = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, fill);

        using (var stroke = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = combo.IsFocused || combo.IsOpen ? 1.8f : 1.1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, stroke);

        if (combo.IsFocused)
        {
            SKRect focusRect = new(rect.Left - 2f, rect.Top - 2f, rect.Right + 2f, rect.Bottom + 2f);
            using var focusRRect = new SKRoundRect(focusRect, radius + 2f, radius + 2f);
            using var focusPaint = new SKPaint
            {
                Color = theme.FocusRingColor.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2f,
                IsAntialias = true
            };
            canvas.DrawRoundRect(focusRRect, focusPaint);
        }

        // Texto selecionado ou placeholder
        bool hasSelection = combo.SelectedItem is not null;
        string display = hasSelection ? combo.SelectedItem! : combo.Placeholder;
        float fontSize = combo.FontSize ?? style?.FontSize ?? 13.5f;
        FormigaColor textColor = hasSelection
            ? (combo.FontColor ?? style?.ForegroundColor ?? theme.TextColor)
            : theme.MutedTextColor;

        canvas.Save();
        canvas.ClipRect(new SKRect(rect.Left + 8f, rect.Top + 2f, rect.Right - 28f, rect.Bottom - 2f));
        using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        using var textPaint = new SKPaint { Color = textColor.ToSKColor(), IsAntialias = true };
        SKFontMetrics m = font.Metrics;
        float baselineY = rect.MidY - (m.Ascent + m.Descent) * 0.5f;
        canvas.DrawText(display, rect.Left + 10f, baselineY, SKTextAlign.Left, font, textPaint);
        canvas.Restore();

        // Seta dropdown à direita
        float arrowCx = rect.Right - 15f;
        float arrowCy = rect.MidY;
        using var arrowPaint = new SKPaint
        {
            Color = theme.MutedTextColor.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.8f,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
            IsAntialias = true
        };
        using var arrowPath = new SKPath();
        if (combo.IsOpen)
        {
            arrowPath.MoveTo(arrowCx - 4.5f, arrowCy + 2f);
            arrowPath.LineTo(arrowCx, arrowCy - 2.5f);
            arrowPath.LineTo(arrowCx + 4.5f, arrowCy + 2f);
        }
        else
        {
            arrowPath.MoveTo(arrowCx - 4.5f, arrowCy - 2f);
            arrowPath.LineTo(arrowCx, arrowCy + 2.5f);
            arrowPath.LineTo(arrowCx + 4.5f, arrowCy - 2f);
        }
        canvas.DrawPath(arrowPath, arrowPaint);
    }

    private void DrawComboBoxDropdown(SKCanvas canvas, FormigaComboBox combo, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        RectF dropdown = combo.GetDropdownScreenRect();
        FormigaColor bg = theme.IsDark ? FormigaColor.FromHex("#2A2D35") : FormigaColor.White;

        DrawFloatingMenuSurface(canvas, dropdown, bg, theme.SurfaceBorderColor, 7f, theme);

        float fontSize = combo.FontSize ?? 13f;
        using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        SKFontMetrics m = font.Metrics;

        int visibleCount = Math.Min(combo.Items.Count, Math.Max(1, combo.MaxVisibleItems));
        for (int i = 0; i < visibleCount; i++)
        {
            int itemIdx = combo.ScrollIndex + i;
            if (itemIdx >= combo.Items.Count) break;

            RectF itemRect = combo.GetDropdownItemScreenRect(itemIdx);
            bool isSelected = itemIdx == combo.SelectedIndex;
            bool isHovered = itemIdx == combo.HoveredItemIndex;

            if (isHovered || isSelected)
            {
                using var hl = new SKRoundRect(ToSKRect(itemRect), 5f, 5f);
                using var hlPaint = new SKPaint
                {
                    Color = isHovered ? theme.AccentColor.ToSKColor() : theme.AccentColor.WithAlpha(42).ToSKColor(),
                    IsAntialias = true
                };
                canvas.DrawRoundRect(hl, hlPaint);
            }

            FormigaColor fg = isHovered ? FormigaColor.White : theme.TextColor;
            using var textPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
            float baselineY = itemRect.CenterY - (m.Ascent + m.Descent) * 0.5f;
            canvas.DrawText(combo.Items[itemIdx], itemRect.X + 10f, baselineY, SKTextAlign.Left, font, textPaint);
        }
    }

    private void DrawInput(SKCanvas canvas, FormigaInput input, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(input);
        float radius = input.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        SKRect rect = ToSKRect(input.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        FormigaColor bg = input.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#20232A") : FormigaColor.White);
        FormigaColor border = input.IsFocused
            ? theme.AccentColor
            : (input.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor);

        using (var fill = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, fill);

        using (var stroke = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = input.IsFocused ? 1.8f : 1.1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, stroke);

        if (input.IsFocused)
        {
            SKRect focusRect = new(rect.Left - 2f, rect.Top - 2f, rect.Right + 2f, rect.Bottom + 2f);
            using var focusRRect = new SKRoundRect(focusRect, radius + 2f, radius + 2f);
            using var focusPaint = new SKPaint
            {
                Color = theme.FocusRingColor.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2f,
                IsAntialias = true
            };
            canvas.DrawRoundRect(focusRRect, focusPaint);
        }

        float rightReserve = input.InputType switch
        {
            InputType.Password when input.ShowPasswordToggle => 32f,
            InputType.Numeric => 28f,
            InputType.Date => 28f,
            _ => 10f
        };

        float fontSize = input.FontSize ?? style?.FontSize ?? 13.5f;
        using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        SKFontMetrics m = font.Metrics;
        float baselineY = rect.MidY - (m.Ascent + m.Descent) * 0.5f;

        string displayText = input.GetDisplayText();
        bool isEmpty = string.IsNullOrEmpty(displayText);
        FormigaColor textColor = isEmpty
            ? theme.MutedTextColor.WithAlpha(175)
            : (input.FontColor ?? style?.ForegroundColor ?? theme.TextColor);

        float textLeft = rect.Left + 10f;
        float textAreaW = Math.Max(10f, rect.Width - 10f - rightReserve);

        canvas.Save();
        canvas.ClipRect(new SKRect(textLeft - 1f, rect.Top + 2f, textLeft + textAreaW, rect.Bottom - 2f));

        // Desloca texto horizontalmente se o cursor passar da largura visível
        float caretOffsetX = 0f;
        if (!isEmpty)
        {
            int safeCaret = Math.Clamp(input.CaretIndex, 0, displayText.Length);
            caretOffsetX = font.MeasureText(displayText[..safeCaret]);
        }

        float scrollX = caretOffsetX > textAreaW - 6f ? caretOffsetX - (textAreaW - 6f) : 0f;
        input.LastRenderScrollX = scrollX;

        // Destaque visual da seleção de texto (mouse ou teclado)
        if (!isEmpty && input.HasSelection)
        {
            int selStart = Math.Clamp(input.SelectionStart, 0, displayText.Length);
            int selEnd = Math.Clamp(input.SelectionEnd, selStart, displayText.Length);
            if (selEnd > selStart)
            {
                float x1 = textLeft + font.MeasureText(displayText[..selStart]) - scrollX;
                float x2 = textLeft + font.MeasureText(displayText[..selEnd]) - scrollX;
                using var selPaint = new SKPaint
                {
                    Color = theme.AccentColor.WithAlpha(90).ToSKColor(),
                    IsAntialias = true
                };
                canvas.DrawRect(new SKRect(x1, rect.Top + 5f, x2, rect.Bottom - 5f), selPaint);
            }
        }

        using (var textPaint = new SKPaint { Color = textColor.ToSKColor(), IsAntialias = true })
            canvas.DrawText(isEmpty ? input.Placeholder : displayText, textLeft - scrollX, baselineY, SKTextAlign.Left, font, textPaint);

        if (input.IsFocused && !input.IsReadOnly)
        {
            float caretX = textLeft + caretOffsetX - scrollX;
            using var caretPaint = new SKPaint { Color = theme.AccentColor.ToSKColor(), StrokeWidth = 1.6f };
            canvas.DrawLine(caretX, rect.Top + 7f, caretX, rect.Bottom - 7f, caretPaint);
        }

        canvas.Restore();

        // Controles auxiliares por tipo de Input
        if (input.InputType == InputType.Password && input.ShowPasswordToggle)
        {
            RectF eyeRect = input.GetPasswordToggleRect();
            DrawVectorIcon(canvas, input.IsPasswordVisible ? "eye-off" : "eye",
                new RectF(eyeRect.CenterX - 7f, eyeRect.CenterY - 7f, 14f, 14f),
                theme.MutedTextColor.ToSKColor());
        }
        else if (input.InputType == InputType.Numeric)
        {
            RectF upRect = input.GetNumericUpRect();
            RectF downRect = input.GetNumericDownRect();
            DrawMiniStepperButton(canvas, upRect, isUp: true, theme);
            DrawMiniStepperButton(canvas, downRect, isUp: false, theme);
        }
        else if (input.InputType == InputType.Date)
        {
            DrawVectorIcon(canvas, "calendar",
                new RectF(rect.Right - 22f, rect.MidY - 7f, 14f, 14f),
                theme.MutedTextColor.ToSKColor());
        }
    }

    private static void DrawMiniStepperButton(SKCanvas canvas, RectF rect, bool isUp, FormigaTheme theme)
    {
        SKRect sk = ToSKRect(rect);
        using var bg = new SKPaint
        {
            Color = theme.IsDark ? new SKColor(52, 56, 66, 220) : new SKColor(236, 240, 247, 230),
            IsAntialias = true
        };
        using var rrect = new SKRoundRect(sk, 3f, 3f);
        canvas.DrawRoundRect(rrect, bg);

        using var stroke = new SKPaint
        {
            Color = theme.MutedTextColor.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.5f,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
            IsAntialias = true
        };
        using var path = new SKPath();
        if (isUp)
        {
            path.MoveTo(sk.MidX - 3.2f, sk.MidY + 1.5f);
            path.LineTo(sk.MidX, sk.MidY - 1.8f);
            path.LineTo(sk.MidX + 3.2f, sk.MidY + 1.5f);
        }
        else
        {
            path.MoveTo(sk.MidX - 3.2f, sk.MidY - 1.5f);
            path.LineTo(sk.MidX, sk.MidY + 1.8f);
            path.LineTo(sk.MidX + 3.2f, sk.MidY - 1.5f);
        }
        canvas.DrawPath(path, stroke);
    }

    private void DrawSlider(SKCanvas canvas, FormigaSlider slider, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(slider);
        FormigaColor accent = slider.AccentColor ?? style?.BackgroundColor ?? theme.AccentColor;
        FormigaColor trackBg = slider.TrackColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#3D424E") : FormigaColor.FromHex("#CBD5E1"));

        float fontSize = slider.FontSize ?? style?.FontSize ?? 12.5f;
        using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        using var boldFont = CreateFont(theme.Typography.FontFamily, fontSize, bold: true);

        // Cabeçalho com rótulo e valor atual (ex: "Nível: 7 / 10")
        if (!string.IsNullOrWhiteSpace(slider.Label) || slider.ShowValue)
        {
            SKFontMetrics m = font.Metrics;
            float baseY = slider.Bounds.Y + 11f - (m.Ascent + m.Descent) * 0.5f;

            if (!string.IsNullOrWhiteSpace(slider.Label))
            {
                using var lblPaint = new SKPaint { Color = theme.TextColor.ToSKColor(), IsAntialias = true };
                canvas.DrawText(slider.Label, slider.Bounds.X, baseY, SKTextAlign.Left, font, lblPaint);
            }

            if (slider.ShowValue)
            {
                string valStr = $"{slider.Value:0.##} / {slider.Max:0.##}";
                using var valPaint = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true };
                canvas.DrawText(valStr, slider.Bounds.Right, baseY, SKTextAlign.Right, boldFont, valPaint);
            }
        }

        // Botões − e +
        if (slider.ShowStepButtons)
        {
            DrawStepCircleButton(canvas, slider.GetDecrementButtonRect(), "−", theme, boldFont);
            DrawStepCircleButton(canvas, slider.GetIncrementButtonRect(), "+", theme, boldFont);
        }

        // Trilha e barra preenchida
        RectF track = slider.GetTrackRect();
        using var trackRRect = new SKRoundRect(ToSKRect(track), 3f, 3f);
        using (var trackPaint = new SKPaint { Color = trackBg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(trackRRect, trackPaint);

        float filledW = track.Width * slider.NormalizedValue;
        if (filledW > 0.5f)
        {
            var filledRect = new SKRect(track.X, track.Y, track.X + filledW, track.Bottom);
            using var filledRRect = new SKRoundRect(filledRect, 3f, 3f);
            using var fillPaint = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true };
            canvas.DrawRoundRect(filledRRect, fillPaint);
        }

        // Marcas de passo (ticks de 1 a 10)
        if (slider.ShowTicks && slider.Step > 0f)
        {
            int count = (int)MathF.Round((slider.Max - slider.Min) / slider.Step);
            if (count > 0 && count <= 20)
            {
                using var tickPaint = new SKPaint
                {
                    Color = theme.MutedTextColor.WithAlpha(140).ToSKColor(),
                    StrokeWidth = 1.2f,
                    IsAntialias = true
                };
                for (int i = 0; i <= count; i++)
                {
                    float tx = track.X + (track.Width * (i / (float)count));
                    canvas.DrawLine(tx, track.Bottom + 3f, tx, track.Bottom + 7.5f, tickPaint);
                }
            }
        }

        // Marcador circular (thumb)
        PointF thumb = slider.GetThumbCenter();
        float thumbR = slider.IsPressed ? 9.5f : 8.5f;

        if (slider.IsFocused)
        {
            using var focusPaint = new SKPaint
            {
                Color = theme.FocusRingColor.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2.2f,
                IsAntialias = true
            };
            canvas.DrawCircle(thumb.X, thumb.Y, thumbR + 3f, focusPaint);
        }

        using (var thumbShadow = new SKPaint
        {
            Color = new SKColor(0, 0, 0, 75),
            IsAntialias = true,
            ImageFilter = SKImageFilter.CreateDropShadowOnly(0, 1.5f, 2.5f, 2.5f, new SKColor(0, 0, 0, 80))
        })
            canvas.DrawCircle(thumb.X, thumb.Y, thumbR, thumbShadow);

        using (var thumbFill = new SKPaint { Color = SKColors.White, IsAntialias = true })
            canvas.DrawCircle(thumb.X, thumb.Y, thumbR, thumbFill);

        using (var thumbStroke = new SKPaint
        {
            Color = accent.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 2.2f,
            IsAntialias = true
        })
            canvas.DrawCircle(thumb.X, thumb.Y, thumbR, thumbStroke);
    }

    private static void DrawStepCircleButton(SKCanvas canvas, RectF rect, string symbol, FormigaTheme theme, SKFont font)
    {
        SKRect sk = ToSKRect(rect);
        using var rrect = new SKRoundRect(sk, 5f, 5f);
        using (var bg = new SKPaint
        {
            Color = theme.IsDark ? new SKColor(52, 56, 66, 235) : new SKColor(235, 240, 248, 240),
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, bg);

        using (var border = new SKPaint
        {
            Color = theme.SurfaceBorderColor.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, border);

        using var txt = new SKPaint { Color = theme.TextColor.ToSKColor(), IsAntialias = true };
        SKFontMetrics m = font.Metrics;
        float baseY = sk.MidY - (m.Ascent + m.Descent) * 0.5f;
        canvas.DrawText(symbol, sk.MidX, baseY, SKTextAlign.Center, font, txt);
    }

    private void DrawRichBox(SKCanvas canvas, FormigaRichBox richBox, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(richBox);
        float radius = richBox.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        SKRect rect = ToSKRect(richBox.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        FormigaColor bg = richBox.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#1F2229") : FormigaColor.White);
        FormigaColor border = richBox.IsFocused
            ? theme.AccentColor
            : (richBox.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor);

        using (var fill = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, fill);

        using (var stroke = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = richBox.IsFocused ? 1.8f : 1.1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, stroke);

        if (richBox.IsFocused)
        {
            SKRect focusRect = new(rect.Left - 2f, rect.Top - 2f, rect.Right + 2f, rect.Bottom + 2f);
            using var focusRRect = new SKRoundRect(focusRect, radius + 2f, radius + 2f);
            using var focusPaint = new SKPaint
            {
                Color = theme.FocusRingColor.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2f,
                IsAntialias = true
            };
            canvas.DrawRoundRect(focusRRect, focusPaint);
        }

        float fontSize = richBox.FontSize ?? style?.FontSize ?? 13.5f;
        using var font = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        SKFontMetrics m = font.Metrics;
        float lineHeight = (m.Descent - m.Ascent) * 1.32f;

        const float padX = 10f;
        const float padY = 8f;
        float contentW = Math.Max(20f, rect.Width - padX * 2f - 12f);
        float contentH = Math.Max(20f, rect.Height - padY * 2f);

        bool isEmpty = string.IsNullOrEmpty(richBox.Text);
        string source = isEmpty ? richBox.Placeholder : richBox.Text;
        List<(string Line, int StartIdx, int EndIdx)> wrapped = FormigaRichBox.WrapLines(source, font, contentW);

        float totalTextH = Math.Max(lineHeight, wrapped.Count * lineHeight);
        richBox.LastTotalTextHeight = totalTextH;
        richBox.LastContentHeight = contentH;
        float maxScroll = Math.Max(0f, totalTextH - contentH);
        float scrollY = Math.Clamp(richBox.ScrollY, 0f, maxScroll);

        FormigaColor textColor = isEmpty
            ? theme.MutedTextColor.WithAlpha(175)
            : (richBox.FontColor ?? style?.ForegroundColor ?? theme.TextColor);

        canvas.Save();
        canvas.ClipRect(new SKRect(rect.Left + padX - 2f, rect.Top + padY - 2f, rect.Right - padX - 4f, rect.Bottom - padY + 2f));

        using var textPaint = new SKPaint { Color = textColor.ToSKColor(), IsAntialias = true };

        for (int i = 0; i < wrapped.Count; i++)
        {
            float lineTop = rect.Top + padY + (i * lineHeight) - scrollY;
            if (lineTop + lineHeight < rect.Top || lineTop > rect.Bottom)
                continue;

            // Destaque de seleção multilinha no RichBox
            if (!isEmpty && richBox.HasSelection)
            {
                int lineStart = wrapped[i].StartIdx;
                int lineEnd = wrapped[i].EndIdx;
                int ovStart = Math.Max(richBox.SelectionStart, lineStart);
                int ovEnd = Math.Min(richBox.SelectionEnd, lineEnd);
                if (ovEnd > ovStart)
                {
                    int localS = Math.Clamp(ovStart - lineStart, 0, wrapped[i].Line.Length);
                    int localE = Math.Clamp(ovEnd - lineStart, localS, wrapped[i].Line.Length);
                    float x1 = rect.Left + padX + font.MeasureText(wrapped[i].Line[..localS]);
                    float x2 = rect.Left + padX + font.MeasureText(wrapped[i].Line[..localE]);
                    using var selPaint = new SKPaint
                    {
                        Color = theme.AccentColor.WithAlpha(90).ToSKColor(),
                        IsAntialias = true
                    };
                    canvas.DrawRect(new SKRect(x1, lineTop, Math.Max(x1 + 4f, x2), lineTop + lineHeight - 2f), selPaint);
                }
            }

            float baselineY = lineTop - m.Ascent;
            canvas.DrawText(wrapped[i].Line, rect.Left + padX, baselineY, SKTextAlign.Left, font, textPaint);

            // Desenha cursor de texto na linha correspondente
            if (richBox.IsFocused && !richBox.IsReadOnly)
            {
                int caret = Math.Clamp(richBox.CaretIndex, 0, richBox.Text.Length);
                bool caretInLine = isEmpty
                    ? i == 0
                    : (caret >= wrapped[i].StartIdx && caret <= wrapped[i].EndIdx
                       && (i == wrapped.Count - 1 || caret < wrapped[i + 1].StartIdx));

                if (caretInLine)
                {
                    int localCol = isEmpty ? 0 : Math.Clamp(caret - wrapped[i].StartIdx, 0, wrapped[i].Line.Length);
                    float caretX = rect.Left + padX + font.MeasureText(wrapped[i].Line[..localCol]);
                    using var caretPaint = new SKPaint { Color = theme.AccentColor.ToSKColor(), StrokeWidth = 1.6f };
                    canvas.DrawLine(caretX, lineTop + 1f, caretX, lineTop + lineHeight - 3f, caretPaint);
                }
            }
        }

        canvas.Restore();

        // Barra de rolagem vertical arrastável quando o texto ultrapassa a altura da caixa
        if (richBox.HasVerticalScrollbar)
        {
            RectF track = richBox.GetVerticalScrollbarTrackRect();
            RectF thumb = richBox.GetVerticalScrollbarThumbRect();
            using var trackPaint = new SKPaint
            {
                Color = theme.IsDark ? new SKColor(32, 35, 42, 180) : new SKColor(232, 236, 244, 200),
                IsAntialias = true
            };
            using var trackRRect = new SKRoundRect(ToSKRect(track), 4f, 4f);
            canvas.DrawRoundRect(trackRRect, trackPaint);

            using var thumbRRect = new SKRoundRect(ToSKRect(thumb), 3f, 3f);
            using var thumbPaint = new SKPaint { Color = theme.MutedTextColor.WithAlpha(180).ToSKColor(), IsAntialias = true };
            canvas.DrawRoundRect(thumbRRect, thumbPaint);
        }
    }

    private void DrawImage(SKCanvas canvas, FormigaImage image, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        SKRect rect = ToSKRect(image.Bounds);
        float radius = image.CornerRadius;
        using var rrect = new SKRoundRect(rect, radius, radius);

        canvas.Save();
        if (radius > 0f)
            canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);
        else
            canvas.ClipRect(rect, SKClipOperation.Intersect, true);

        // Fundo opcional da moldura da imagem
        FormigaColor bg = image.BackgroundColor ?? (theme.IsDark ? FormigaColor.FromHex("#22252C") : FormigaColor.FromHex("#EEF2F7"));
        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRect(rect, bgPaint);

        if (image.SkiaImage is not null)
        {
            SKImage skImg = image.SkiaImage;
            SKRect destRect = ComputeImageDestRect(rect, skImg.Width, skImg.Height, image.ScaleMode);

            canvas.Save();
            if (MathF.Abs(image.RotationDegrees) > 0.01f)
            {
                canvas.Translate(rect.MidX, rect.MidY);
                canvas.RotateDegrees(image.RotationDegrees);
                canvas.Translate(-rect.MidX, -rect.MidY);
            }

            using var imgPaint = new SKPaint
            {
                Color = SKColors.White,
                IsAntialias = true
            };

            canvas.DrawImage(skImg, destRect, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), imgPaint);
            canvas.Restore();
        }
        else
        {
            // Placeholder elegante caso a imagem ainda não tenha sido carregada
            DrawVectorIcon(canvas, "image", new RectF(rect.MidX - 14f, rect.MidY - 20f, 28f, 28f), theme.MutedTextColor.ToSKColor());
            string msg = string.IsNullOrWhiteSpace(image.LoadError) ? "Sem imagem" : image.LoadError!;
            using var font = CreateFont(theme.Typography.FontFamily, 11f, bold: false);
            using var txt = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true };
            canvas.DrawText(msg, rect.MidX, rect.MidY + 22f, SKTextAlign.Center, font, txt);
        }

        canvas.Restore();

        if (image.BorderWidth > 0f)
        {
            FormigaColor border = image.BorderColor ?? theme.SurfaceBorderColor;
            using var borderPaint = new SKPaint
            {
                Color = border.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = image.BorderWidth,
                IsAntialias = true
            };
            canvas.DrawRoundRect(rrect, borderPaint);
        }
    }

    private void DrawCardList(SKCanvas canvas, FormigaCardList list, RenderContext context)
    {
        list.UpdateScrollBounds();
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(list);
        float radius = list.CornerRadius ?? style?.CornerRadius ?? theme.WindowCornerRadius;
        FormigaColor accent = list.AccentColor ?? theme.AccentColor;
        FormigaColor bg = list.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#24272F") : FormigaColor.FromHex("#F5F7FB"));
        FormigaColor border = list.IsDragOver
            ? accent
            : (list.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor);

        SKRect rect = ToSKRect(list.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        if (list.IsDragOver)
        {
            using var hlPaint = new SKPaint { Color = accent.WithAlpha(20).ToSKColor(), IsAntialias = true };
            canvas.DrawRoundRect(rrect, hlPaint);
        }

        // Cabeçalho opcional com título e contador de cards
        float headerH = list.GetHeaderHeight();
        if (headerH > 0f)
        {
            using var headerFont = CreateFont(theme.Typography.FontFamily, 13f, bold: true);
            using var headerTextPaint = new SKPaint { Color = theme.TextColor.ToSKColor(), IsAntialias = true };
            SKFontMetrics hm = headerFont.Metrics;
            float baseY = rect.Top + (headerH * 0.5f) - (hm.Ascent + hm.Descent) * 0.5f;
            canvas.DrawText(list.Title, rect.Left + FormigaCardList.Padding, baseY, SKTextAlign.Left, headerFont, headerTextPaint);

            // Badge com a quantidade de cards
            string countStr = list.Cards.Count.ToString();
            using var badgeFont = CreateFont(theme.Typography.FontFamily, 11f, bold: true);
            float badgeW = Math.Max(22f, badgeFont.MeasureText(countStr) + 12f);
            var badgeRect = new SKRect(rect.Right - FormigaCardList.Padding - badgeW, rect.Top + 6f, rect.Right - FormigaCardList.Padding, rect.Top + headerH - 6f);
            using var badgeRRect = new SKRoundRect(badgeRect, 10f, 10f);
            using var badgeBg = new SKPaint { Color = accent.WithAlpha(35).ToSKColor(), IsAntialias = true };
            using var badgeFg = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true };
            canvas.DrawRoundRect(badgeRRect, badgeBg);
            SKFontMetrics bm = badgeFont.Metrics;
            canvas.DrawText(countStr, badgeRect.MidX, badgeRect.MidY - (bm.Ascent + bm.Descent) * 0.5f, SKTextAlign.Center, badgeFont, badgeFg);

            using var sepPaint = new SKPaint { Color = theme.SurfaceBorderColor.WithAlpha(130).ToSKColor(), StrokeWidth = 1f };
            canvas.DrawLine(rect.Left + 8f, rect.Top + headerH, rect.Right - 8f, rect.Top + headerH, sepPaint);
        }

        RectF contentRect = list.GetContentRect();
        canvas.Save();
        canvas.ClipRect(ToSKRect(contentRect), SKClipOperation.Intersect, true);

        if (list.Cards.Count == 0)
        {
            using var emptyFont = CreateFont(theme.Typography.FontFamily, 12.5f, bold: false);
            using var emptyPaint = new SKPaint { Color = theme.MutedTextColor.WithAlpha(180).ToSKColor(), IsAntialias = true };
            SKFontMetrics em = emptyFont.Metrics;
            float cy = contentRect.CenterY - (em.Ascent + em.Descent) * 0.5f;
            canvas.DrawText(list.EmptyText, contentRect.CenterX, cy, SKTextAlign.Center, emptyFont, emptyPaint);
        }
        else
        {
            using var titleFont = CreateFont(theme.Typography.FontFamily, 13f, bold: true);
            using var subFont = CreateFont(theme.Typography.FontFamily, 11.5f, bold: false);
            using var tagFont = CreateFont(theme.Typography.FontFamily, 10.5f, bold: true);

            for (int i = 0; i < list.Cards.Count; i++)
            {
                RectF cardRect = list.GetCardRect(i);
                if (cardRect.Bottom < contentRect.Y - 10f || cardRect.Y > contentRect.Bottom + 10f)
                    continue;

                bool isDraggingSource = i == list.DraggingCardIndex;
                bool isSelected = i == list.SelectedIndex;
                bool isHovered = i == list.HoveredCardIndex;

                DrawSingleCard(canvas, list.Cards[i], cardRect, theme, accent, titleFont, subFont, tagFont,
                    isSelected, isHovered, isDraggingSource ? 0.35f : 1f);
            }
        }

        // Indicador de inserção durante Drag and Drop
        if (list.DropPreviewIndex >= 0)
        {
            float lineY = Math.Clamp(list.GetDropIndicatorY(list.DropPreviewIndex), contentRect.Y + 2f, contentRect.Bottom - 2f);
            using var indPaint = new SKPaint
            {
                Color = accent.ToSKColor(),
                StrokeWidth = 2.8f,
                StrokeCap = SKStrokeCap.Round,
                IsAntialias = true
            };
            canvas.DrawLine(contentRect.X + 4f, lineY, contentRect.Right - 4f, lineY, indPaint);
            using var dotPaint = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true };
            canvas.DrawCircle(contentRect.X + 4f, lineY, 3.8f, dotPaint);
            canvas.DrawCircle(contentRect.Right - 4f, lineY, 3.8f, dotPaint);
        }

        canvas.Restore();

        // Mini barra de rolagem vertical quando houver excesso de cards
        if (list.HasVerticalScrollbar)
        {
            float trackH = Math.Max(20f, contentRect.Height);
            float totalH = list.MaxScrollY + trackH;
            float thumbH = Math.Clamp(trackH * (trackH / totalH), 22f, trackH);
            float travel = Math.Max(1f, trackH - thumbH);
            float thumbY = contentRect.Y + (list.ScrollY / list.MaxScrollY) * travel;
            var thumbRect = new SKRect(rect.Right - 7f, thumbY, rect.Right - 3f, thumbY + thumbH);
            using var thumbRRect = new SKRoundRect(thumbRect, 2f, 2f);
            using var thumbPaint = new SKPaint { Color = theme.MutedTextColor.WithAlpha(140).ToSKColor(), IsAntialias = true };
            canvas.DrawRoundRect(thumbRRect, thumbPaint);
        }

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = list.IsDragOver ? 2f : (style?.BorderWidth ?? 1.1f),
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);
    }

    private static void DrawSingleCard(
        SKCanvas canvas,
        CardItem card,
        RectF bounds,
        FormigaTheme theme,
        FormigaColor defaultAccent,
        SKFont titleFont,
        SKFont subFont,
        SKFont tagFont,
        bool isSelected,
        bool isHovered,
        float alphaFactor)
    {
        bool useLayer = alphaFactor < 0.99f;
        if (useLayer)
        {
            using var lp = new SKPaint { Color = new SKColor(255, 255, 255, (byte)(alphaFactor * 255f)) };
            canvas.SaveLayer(lp);
        }

        SKRect skRect = ToSKRect(bounds);
        using var rrect = new SKRoundRect(skRect, 7f, 7f);
        FormigaColor cardAccent = card.AccentColor ?? defaultAccent;

        using (var shadowPaint = new SKPaint
        {
            Color = new SKColor(0, 0, 0, theme.IsDark ? (byte)75 : (byte)28),
            IsAntialias = true,
            ImageFilter = SKImageFilter.CreateDropShadowOnly(0f, 2f, 4f, 4f, new SKColor(0, 0, 0, theme.IsDark ? (byte)85 : (byte)32))
        })
            canvas.DrawRoundRect(rrect, shadowPaint);

        FormigaColor cardBg = theme.IsDark
            ? (isHovered ? FormigaColor.FromHex("#383C47") : FormigaColor.FromHex("#2E323C"))
            : (isHovered ? FormigaColor.FromHex("#F8FAFF") : FormigaColor.White);

        using (var fillPaint = new SKPaint { Color = cardBg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, fillPaint);

        // Barra lateral colorida de destaque do card
        var stripeRect = new SKRect(skRect.Left + 1f, skRect.Top + 6f, skRect.Left + 5f, skRect.Bottom - 6f);
        using (var stripeRRect = new SKRoundRect(stripeRect, 2f, 2f))
        using (var stripePaint = new SKPaint { Color = cardAccent.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(stripeRRect, stripePaint);

        // Ícone de alça de arraste (6 pontinhos)
        using (var gripPaint = new SKPaint { Color = theme.MutedTextColor.WithAlpha(155).ToSKColor(), IsAntialias = true })
        {
            float gx = skRect.Left + 13f;
            float gy = skRect.MidY - 6f;
            for (int row = 0; row < 3; row++)
            {
                canvas.DrawCircle(gx, gy + row * 6f, 1.3f, gripPaint);
                canvas.DrawCircle(gx + 4.5f, gy + row * 6f, 1.3f, gripPaint);
            }
        }

        // Tag opcional à direita
        float rightReserved = 10f;
        if (!string.IsNullOrWhiteSpace(card.Tag))
        {
            float tagW = Math.Clamp(tagFont.MeasureText(card.Tag) + 14f, 34f, 92f);
            var tagRect = new SKRect(skRect.Right - tagW - 8f, skRect.Top + 8f, skRect.Right - 8f, skRect.Top + 26f);
            using var tagRRect = new SKRoundRect(tagRect, 8f, 8f);
            using var tagBg = new SKPaint { Color = cardAccent.WithAlpha(34).ToSKColor(), IsAntialias = true };
            using var tagFg = new SKPaint { Color = cardAccent.ToSKColor(), IsAntialias = true };
            canvas.DrawRoundRect(tagRRect, tagBg);
            SKFontMetrics tm = tagFont.Metrics;
            canvas.DrawText(card.Tag, tagRect.MidX, tagRect.MidY - (tm.Ascent + tm.Descent) * 0.5f, SKTextAlign.Center, tagFont, tagFg);
            rightReserved = tagW + 16f;
        }

        // Título e subtítulo recortados dentro da largura disponível
        float textLeft = skRect.Left + 26f;
        float textRight = Math.Max(textLeft + 10f, skRect.Right - rightReserved);
        canvas.Save();
        canvas.ClipRect(new SKRect(textLeft, skRect.Top + 4f, textRight, skRect.Bottom - 4f));

        using var titlePaint = new SKPaint { Color = theme.TextColor.ToSKColor(), IsAntialias = true };
        SKFontMetrics titleM = titleFont.Metrics;
        if (string.IsNullOrWhiteSpace(card.Subtitle))
        {
            float ty = skRect.MidY - (titleM.Ascent + titleM.Descent) * 0.5f;
            canvas.DrawText(card.Title, textLeft, ty, SKTextAlign.Left, titleFont, titlePaint);
        }
        else
        {
            float ty = skRect.Top + 14f - (titleM.Ascent + titleM.Descent) * 0.5f;
            canvas.DrawText(card.Title, textLeft, ty, SKTextAlign.Left, titleFont, titlePaint);

            using var subPaint = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true };
            SKFontMetrics subM = subFont.Metrics;
            float sy = skRect.Bottom - 15f - (subM.Ascent + subM.Descent) * 0.5f;
            canvas.DrawText(card.Subtitle, textLeft, sy, SKTextAlign.Left, subFont, subPaint);
        }

        canvas.Restore();

        FormigaColor borderCol = isSelected ? cardAccent : (isHovered ? cardAccent.WithAlpha(160) : theme.SurfaceBorderColor);
        using (var borderPaint = new SKPaint
        {
            Color = borderCol.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = isSelected ? 1.7f : 1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);

        if (useLayer)
            canvas.Restore();
    }

    private void DrawFilePicker(SKCanvas canvas, FormigaFilePicker picker, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(picker);
        float radius = picker.CornerRadius ?? style?.CornerRadius ?? 10f;
        FormigaColor accent = picker.AccentColor ?? theme.AccentColor;
        bool activeDrop = picker.IsFileDragOver;

        FormigaColor bg = picker.BackgroundColor ?? style?.BackgroundColor
            ?? (activeDrop
                ? accent.WithAlpha(theme.IsDark ? (byte)45 : (byte)28)
                : (theme.IsDark ? FormigaColor.FromHex("#242831") : FormigaColor.FromHex("#F7FAFF")));
        FormigaColor border = activeDrop
            ? accent
            : (picker.IsHovered || picker.IsFocused
                ? accent.WithAlpha(195)
                : (picker.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor));

        SKRect rect = ToSKRect(picker.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        using (var fillPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, fillPaint);

        // Borda tracejada característica de área de recebimento/upload de arquivos
        using (var dashEffect = SKPathEffect.CreateDash(activeDrop ? [8f, 4f] : [6f, 5f], 0f))
        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = activeDrop ? 2.2f : 1.5f,
            PathEffect = dashEffect,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);

        // Ícone vetorial à esquerda
        float iconBox = 36f;
        float iconX = rect.Left + 14f;
        float iconY = rect.MidY - iconBox * 0.5f;
        using (var iconBg = new SKPaint { Color = accent.WithAlpha(28).ToSKColor(), IsAntialias = true })
        using (var iconRRect = new SKRoundRect(new SKRect(iconX, iconY, iconX + iconBox, iconY + iconBox), 8f, 8f))
            canvas.DrawRoundRect(iconRRect, iconBg);

        DrawVectorIcon(
            canvas,
            picker.SelectedFile is not null ? "file" : "upload",
            new RectF(iconX + 7f, iconY + 7f, iconBox - 14f, iconBox - 14f),
            accent.ToSKColor());

        // Botão interno "Abrir arquivo" à direita
        RectF btnRect = picker.GetOpenButtonRect();
        SKRect skBtn = ToSKRect(btnRect);
        using (var btnRRect = new SKRoundRect(skBtn, 6f, 6f))
        using (var btnPaint = new SKPaint
        {
            Color = (picker.IsPressed ? Darken(accent, 0.16f) : (picker.IsHovered ? Lighten(accent, 0.08f) : accent)).ToSKColor(),
            IsAntialias = true
        })
            canvas.DrawRoundRect(btnRRect, btnPaint);

        using (var btnFont = CreateFont(theme.Typography.FontFamily, 12.5f, bold: true))
        using (var btnTextPaint = new SKPaint { Color = SKColors.White, IsAntialias = true })
        {
            SKFontMetrics bm = btnFont.Metrics;
            canvas.DrawText(picker.ButtonText, skBtn.MidX, skBtn.MidY - (bm.Ascent + bm.Descent) * 0.5f, SKTextAlign.Center, btnFont, btnTextPaint);
        }

        // Textos centrais (título + arquivo selecionado ou placeholder)
        float textLeft = iconX + iconBox + 12f;
        float textRight = Math.Max(textLeft + 10f, skBtn.Left - 10f);
        canvas.Save();
        canvas.ClipRect(new SKRect(textLeft, rect.Top + 6f, textRight, rect.Bottom - 6f));

        using var titleFont = CreateFont(theme.Typography.FontFamily, 13f, bold: true);
        using var subFont = CreateFont(theme.Typography.FontFamily, 11.5f, bold: false);
        using var titlePaint = new SKPaint { Color = theme.TextColor.ToSKColor(), IsAntialias = true };
        using var subPaint = new SKPaint
        {
            Color = (activeDrop || picker.SelectedFile is not null ? accent : theme.MutedTextColor).ToSKColor(),
            IsAntialias = true
        };

        string topLine = activeDrop ? "Solte o arquivo aqui!" : picker.Title;
        string bottomLine = !string.IsNullOrWhiteSpace(picker.StatusMessage)
            ? picker.StatusMessage
            : picker.Placeholder;

        SKFontMetrics tm = titleFont.Metrics;
        SKFontMetrics sm = subFont.Metrics;
        canvas.DrawText(topLine, textLeft, rect.MidY - 10f - (tm.Ascent + tm.Descent) * 0.5f, SKTextAlign.Left, titleFont, titlePaint);
        canvas.DrawText(bottomLine, textLeft, rect.MidY + 11f - (sm.Ascent + sm.Descent) * 0.5f, SKTextAlign.Left, subFont, subPaint);
        canvas.Restore();
    }

    private void DrawDragGhost(SKCanvas canvas, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        float w = Math.Clamp(context.DragGhostWidth, 140f, 320f);
        float h = Math.Clamp(context.DragGhostHeight, 40f, 84f);
        var ghostBounds = new RectF(
            context.DragPointer.X - w * 0.5f,
            context.DragPointer.Y - h * 0.5f,
            w,
            h);

        using var titleFont = CreateFont(theme.Typography.FontFamily, 13f, bold: true);
        using var subFont = CreateFont(theme.Typography.FontFamily, 11.5f, bold: false);
        using var tagFont = CreateFont(theme.Typography.FontFamily, 10.5f, bold: true);

        CardItem ghostCard = context.DraggingCard ?? new CardItem(
            context.DraggingItemView is FormigaButton b ? b.Text
            : context.DraggingItemView is FormigaText t ? t.Text
            : context.DraggingItemView?.Name ?? "Item",
            "Solte sobre uma lista",
            "Arrastando");

        DrawSingleCard(canvas, ghostCard, ghostBounds, theme, theme.AccentColor, titleFont, subFont, tagFont,
            isSelected: true, isHovered: true, alphaFactor: 0.88f);
    }

    private static void DrawPageFileDropHighlight(SKCanvas canvas, RectF bounds, FormigaTheme theme)
    {
        using var rrect = new SKRoundRect(ToSKRect(bounds), 10f, 10f);
        using var fill = new SKPaint { Color = theme.AccentColor.WithAlpha(18).ToSKColor(), IsAntialias = true };
        using var dash = SKPathEffect.CreateDash([10f, 6f], 0f);
        using var stroke = new SKPaint
        {
            Color = theme.AccentColor.WithAlpha(210).ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 2.5f,
            PathEffect = dash,
            IsAntialias = true
        };
        canvas.DrawRoundRect(rrect, fill);
        canvas.DrawRoundRect(rrect, stroke);
    }

    private static SKRect ComputeImageDestRect(SKRect container, int imgW, int imgH, ImageScaleMode mode)
    {
        if (imgW <= 0 || imgH <= 0 || mode == ImageScaleMode.Stretch)
            return container;

        if (mode == ImageScaleMode.None)
        {
            float left = container.MidX - imgW * 0.5f;
            float top = container.MidY - imgH * 0.5f;
            return new SKRect(left, top, left + imgW, top + imgH);
        }

        float scaleX = container.Width / imgW;
        float scaleY = container.Height / imgH;
        float scale = mode == ImageScaleMode.Cover ? Math.Max(scaleX, scaleY) : Math.Min(scaleX, scaleY);
        float w = imgW * scale;
        float h = imgH * scale;
        float x = container.MidX - w * 0.5f;
        float y = container.MidY - h * 0.5f;
        return new SKRect(x, y, x + w, y + h);
    }

    /// <summary>Desenha ícones vetoriais nítidos multiplataforma para ToolBar, menus e inputs.</summary>
    private static void DrawVectorIcon(SKCanvas canvas, string iconName, RectF box, SKColor color)
    {
        using var stroke = new SKPaint
        {
            Color = color,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = Math.Max(1.4f, box.Width * 0.1f),
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
            IsAntialias = true
        };
        using var fill = new SKPaint { Color = color, Style = SKPaintStyle.Fill, IsAntialias = true };

        float x = box.X;
        float y = box.Y;
        float w = box.Width;
        float h = box.Height;
        float cx = box.CenterX;
        float cy = box.CenterY;

        switch (iconName.Trim().ToLowerInvariant())
        {
            case "new":
                canvas.DrawRect(x + w * 0.2f, y + h * 0.12f, w * 0.6f, h * 0.76f, stroke);
                canvas.DrawLine(cx, y + h * 0.36f, cx, y + h * 0.66f, stroke);
                canvas.DrawLine(x + w * 0.35f, cy + h * 0.01f, x + w * 0.65f, cy + h * 0.01f, stroke);
                break;

            case "open":
                using (var p = new SKPath())
                {
                    p.MoveTo(x + w * 0.12f, y + h * 0.25f);
                    p.LineTo(x + w * 0.42f, y + h * 0.25f);
                    p.LineTo(x + w * 0.52f, y + h * 0.36f);
                    p.LineTo(x + w * 0.88f, y + h * 0.36f);
                    p.LineTo(x + w * 0.88f, y + h * 0.82f);
                    p.LineTo(x + w * 0.12f, y + h * 0.82f);
                    p.Close();
                    canvas.DrawPath(p, stroke);
                }
                break;

            case "save":
                canvas.DrawRect(x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f, stroke);
                canvas.DrawRect(x + w * 0.3f, y + h * 0.16f, w * 0.38f, h * 0.24f, stroke);
                canvas.DrawRect(x + w * 0.28f, y + h * 0.54f, w * 0.44f, h * 0.3f, stroke);
                break;

            case "controls":
            case "settings":
                canvas.DrawLine(x + w * 0.14f, y + h * 0.28f, x + w * 0.86f, y + h * 0.28f, stroke);
                canvas.DrawCircle(x + w * 0.36f, y + h * 0.28f, w * 0.12f, fill);
                canvas.DrawLine(x + w * 0.14f, y + h * 0.54f, x + w * 0.86f, y + h * 0.54f, stroke);
                canvas.DrawCircle(x + w * 0.68f, y + h * 0.54f, w * 0.12f, fill);
                canvas.DrawLine(x + w * 0.14f, y + h * 0.8f, x + w * 0.86f, y + h * 0.8f, stroke);
                canvas.DrawCircle(x + w * 0.44f, y + h * 0.8f, w * 0.12f, fill);
                break;

            case "theme":
                canvas.DrawCircle(cx, cy, w * 0.35f, stroke);
                using (var half = new SKPath())
                {
                    half.AddArc(new SKRect(cx - w * 0.35f, cy - w * 0.35f, cx + w * 0.35f, cy + w * 0.35f), -90f, 180f);
                    half.Close();
                    canvas.DrawPath(half, fill);
                }
                break;

            case "refresh":
            case "reset":
                using (var arc = new SKPath())
                {
                    arc.AddArc(new SKRect(x + w * 0.18f, y + h * 0.18f, x + w * 0.82f, y + h * 0.82f), 35f, 285f);
                    canvas.DrawPath(arc, stroke);
                }
                canvas.DrawLine(x + w * 0.72f, y + h * 0.18f, x + w * 0.84f, y + h * 0.34f, stroke);
                canvas.DrawLine(x + w * 0.84f, y + h * 0.34f, x + w * 0.64f, y + h * 0.36f, stroke);
                break;

            case "zoom-in":
                canvas.DrawCircle(x + w * 0.44f, y + h * 0.44f, w * 0.28f, stroke);
                canvas.DrawLine(x + w * 0.65f, y + h * 0.65f, x + w * 0.86f, y + h * 0.86f, stroke);
                canvas.DrawLine(x + w * 0.33f, y + h * 0.44f, x + w * 0.55f, y + h * 0.44f, stroke);
                canvas.DrawLine(x + w * 0.44f, y + h * 0.33f, x + w * 0.44f, y + h * 0.55f, stroke);
                break;

            case "zoom-out":
                canvas.DrawCircle(x + w * 0.44f, y + h * 0.44f, w * 0.28f, stroke);
                canvas.DrawLine(x + w * 0.65f, y + h * 0.65f, x + w * 0.86f, y + h * 0.86f, stroke);
                canvas.DrawLine(x + w * 0.33f, y + h * 0.44f, x + w * 0.55f, y + h * 0.44f, stroke);
                break;

            case "image":
                canvas.DrawRect(x + w * 0.14f, y + h * 0.18f, w * 0.72f, h * 0.64f, stroke);
                canvas.DrawCircle(x + w * 0.34f, y + h * 0.36f, w * 0.08f, fill);
                using (var mtn = new SKPath())
                {
                    mtn.MoveTo(x + w * 0.18f, y + h * 0.76f);
                    mtn.LineTo(x + w * 0.44f, y + h * 0.48f);
                    mtn.LineTo(x + w * 0.60f, y + h * 0.64f);
                    mtn.LineTo(x + w * 0.72f, y + h * 0.52f);
                    mtn.LineTo(x + w * 0.84f, y + h * 0.76f);
                    canvas.DrawPath(mtn, stroke);
                }
                break;

            case "info":
                canvas.DrawCircle(cx, cy, w * 0.38f, stroke);
                canvas.DrawCircle(cx, y + h * 0.32f, w * 0.06f, fill);
                canvas.DrawLine(cx, y + h * 0.46f, cx, y + h * 0.72f, stroke);
                break;

            case "check":
                using (var cp = new SKPath())
                {
                    cp.MoveTo(x + w * 0.18f, cy);
                    cp.LineTo(x + w * 0.42f, y + h * 0.74f);
                    cp.LineTo(x + w * 0.84f, y + h * 0.26f);
                    canvas.DrawPath(cp, stroke);
                }
                break;

            case "trash":
                canvas.DrawLine(x + w * 0.2f, y + h * 0.26f, x + w * 0.8f, y + h * 0.26f, stroke);
                canvas.DrawRect(x + w * 0.26f, y + h * 0.26f, w * 0.48f, h * 0.58f, stroke);
                canvas.DrawLine(x + w * 0.42f, y + h * 0.4f, x + w * 0.42f, y + h * 0.72f, stroke);
                canvas.DrawLine(x + w * 0.58f, y + h * 0.4f, x + w * 0.58f, y + h * 0.72f, stroke);
                break;

            case "copy":
                canvas.DrawRect(x + w * 0.32f, y + h * 0.32f, w * 0.5f, h * 0.52f, stroke);
                canvas.DrawRect(x + w * 0.18f, y + h * 0.16f, w * 0.5f, h * 0.52f, stroke);
                break;

            case "eye":
                using (var eye = new SKPath())
                {
                    eye.MoveTo(x + w * 0.1f, cy);
                    eye.QuadTo(cx, y + h * 0.15f, x + w * 0.9f, cy);
                    eye.QuadTo(cx, y + h * 0.85f, x + w * 0.1f, cy);
                    canvas.DrawPath(eye, stroke);
                }
                canvas.DrawCircle(cx, cy, w * 0.13f, fill);
                break;

            case "eye-off":
                using (var eye = new SKPath())
                {
                    eye.MoveTo(x + w * 0.1f, cy);
                    eye.QuadTo(cx, y + h * 0.15f, x + w * 0.9f, cy);
                    eye.QuadTo(cx, y + h * 0.85f, x + w * 0.1f, cy);
                    canvas.DrawPath(eye, stroke);
                }
                canvas.DrawLine(x + w * 0.16f, y + h * 0.84f, x + w * 0.84f, y + h * 0.16f, stroke);
                break;

            case "calendar":
                canvas.DrawRect(x + w * 0.14f, y + h * 0.24f, w * 0.72f, h * 0.62f, stroke);
                canvas.DrawLine(x + w * 0.14f, y + h * 0.44f, x + w * 0.86f, y + h * 0.44f, stroke);
                canvas.DrawLine(x + w * 0.34f, y + h * 0.14f, x + w * 0.34f, y + h * 0.30f, stroke);
                canvas.DrawLine(x + w * 0.66f, y + h * 0.14f, x + w * 0.66f, y + h * 0.30f, stroke);
                break;

            case "upload":
                canvas.DrawLine(cx, y + h * 0.68f, cx, y + h * 0.18f, stroke);
                canvas.DrawLine(cx - w * 0.22f, y + h * 0.38f, cx, y + h * 0.16f, stroke);
                canvas.DrawLine(cx + w * 0.22f, y + h * 0.38f, cx, y + h * 0.16f, stroke);
                canvas.DrawLine(x + w * 0.16f, y + h * 0.82f, x + w * 0.84f, y + h * 0.82f, stroke);
                canvas.DrawLine(x + w * 0.16f, y + h * 0.68f, x + w * 0.16f, y + h * 0.82f, stroke);
                canvas.DrawLine(x + w * 0.84f, y + h * 0.68f, x + w * 0.84f, y + h * 0.82f, stroke);
                break;

            case "file":
                using (var fp = new SKPath())
                {
                    fp.MoveTo(x + w * 0.20f, y + h * 0.14f);
                    fp.LineTo(x + w * 0.58f, y + h * 0.14f);
                    fp.LineTo(x + w * 0.80f, y + h * 0.36f);
                    fp.LineTo(x + w * 0.80f, y + h * 0.86f);
                    fp.LineTo(x + w * 0.20f, y + h * 0.86f);
                    fp.Close();
                    canvas.DrawPath(fp, stroke);
                }
                canvas.DrawLine(x + w * 0.32f, y + h * 0.52f, x + w * 0.68f, y + h * 0.52f, stroke);
                canvas.DrawLine(x + w * 0.32f, y + h * 0.68f, x + w * 0.62f, y + h * 0.68f, stroke);
                break;

            case "list":
                canvas.DrawCircle(x + w * 0.22f, y + h * 0.26f, w * 0.06f, fill);
                canvas.DrawLine(x + w * 0.38f, y + h * 0.26f, x + w * 0.86f, y + h * 0.26f, stroke);
                canvas.DrawCircle(x + w * 0.22f, cy, w * 0.06f, fill);
                canvas.DrawLine(x + w * 0.38f, cy, x + w * 0.86f, cy, stroke);
                canvas.DrawCircle(x + w * 0.22f, y + h * 0.74f, w * 0.06f, fill);
                canvas.DrawLine(x + w * 0.38f, y + h * 0.74f, x + w * 0.86f, y + h * 0.74f, stroke);
                break;

            case "sidebar":
                canvas.DrawRect(x + w * 0.14f, y + h * 0.16f, w * 0.72f, h * 0.68f, stroke);
                canvas.DrawLine(x + w * 0.40f, y + h * 0.16f, x + w * 0.40f, y + h * 0.84f, stroke);
                canvas.DrawLine(x + w * 0.20f, y + h * 0.34f, x + w * 0.33f, y + h * 0.34f, stroke);
                canvas.DrawLine(x + w * 0.20f, y + h * 0.50f, x + w * 0.33f, y + h * 0.50f, stroke);
                break;

            case "tabs":
                canvas.DrawRect(x + w * 0.14f, y + h * 0.34f, w * 0.72f, h * 0.50f, stroke);
                canvas.DrawRect(x + w * 0.14f, y + h * 0.18f, w * 0.28f, h * 0.16f, stroke);
                canvas.DrawRect(x + w * 0.42f, y + h * 0.18f, w * 0.26f, h * 0.16f, stroke);
                break;

            case "table":
                canvas.DrawRect(x + w * 0.14f, y + h * 0.18f, w * 0.72f, h * 0.64f, stroke);
                canvas.DrawLine(x + w * 0.14f, y + h * 0.38f, x + w * 0.86f, y + h * 0.38f, stroke);
                canvas.DrawLine(x + w * 0.14f, y + h * 0.60f, x + w * 0.86f, y + h * 0.60f, stroke);
                canvas.DrawLine(x + w * 0.46f, y + h * 0.18f, x + w * 0.46f, y + h * 0.82f, stroke);
                break;

            default:
                // Fallback: desenha o glifo de texto ou estrela estilizada
                if (iconName.Length <= 2)
                {
                    using var f = new SKFont(SKTypeface.Default, h * 0.82f);
                    SKFontMetrics fm = f.Metrics;
                    float by = cy - (fm.Ascent + fm.Descent) * 0.5f;
                    canvas.DrawText(iconName, cx, by, SKTextAlign.Center, f, fill);
                }
                else
                {
                    canvas.DrawCircle(cx, cy, w * 0.3f, stroke);
                    canvas.DrawCircle(cx, cy, w * 0.1f, fill);
                }
                break;
        }
    }
}
