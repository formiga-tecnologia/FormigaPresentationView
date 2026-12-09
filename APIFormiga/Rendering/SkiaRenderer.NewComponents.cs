using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.Rendering;

public sealed partial class SkiaRenderer
{
    private void DrawList(SKCanvas canvas, FormigaList list, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(list);

        float radius = list.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        FormigaColor bg = list.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#24272F") : FormigaColor.White);
        FormigaColor border = list.IsFocused
            ? theme.AccentColor
            : (list.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor);
        FormigaColor selectedBg = list.SelectedColor ?? theme.AccentColor.WithAlpha(theme.IsDark ? (byte)75 : (byte)36);
        FormigaColor hoverBg = list.HoverColor ?? (theme.IsDark ? new FormigaColor(255, 255, 255, 18) : new FormigaColor(10, 132, 255, 18));
        FormigaColor altBg = list.AlternateRowColor ?? (theme.IsDark ? new FormigaColor(255, 255, 255, 8) : new FormigaColor(15, 23, 42, 8));
        FormigaColor dividerCol = list.DividerColor ?? theme.SurfaceBorderColor.WithAlpha(120);
        FormigaColor baseText = list.TextColor ?? style?.ForegroundColor ?? theme.TextColor;

        SKRect rect = ToSKRect(list.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        canvas.Save();
        canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);

        float headerH = list.GetHeaderHeight();
        if (headerH > 0f)
        {
            SKRect headerRect = new(rect.Left, rect.Top, rect.Right, rect.Top + headerH);
            using (var headerBg = new SKPaint
            {
                Color = (theme.IsDark ? FormigaColor.FromHex("#2F333D") : FormigaColor.FromHex("#F1F4F9")).ToSKColor(),
                IsAntialias = true
            })
                canvas.DrawRect(headerRect, headerBg);

            using var hFont = CreateFont(theme.Typography.FontFamily, 13f, bold: true);
            using var hPaint = new SKPaint { Color = baseText.ToSKColor(), IsAntialias = true };
            SKFontMetrics hm = hFont.Metrics;
            canvas.DrawText(list.Title, headerRect.Left + 12f, headerRect.MidY - (hm.Ascent + hm.Descent) * 0.5f, SKTextAlign.Left, hFont, hPaint);

            using var sepPaint = new SKPaint { Color = dividerCol.ToSKColor(), StrokeWidth = 1f };
            canvas.DrawLine(headerRect.Left, headerRect.Bottom, headerRect.Right, headerRect.Bottom, sepPaint);
        }

        RectF content = list.GetContentRect();
        canvas.Save();
        canvas.ClipRect(ToSKRect(content), SKClipOperation.Intersect, true);

        float fontSize = list.FontSize ?? style?.FontSize ?? 13.5f;
        using var itemFont = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        using var itemBoldFont = CreateFont(theme.Typography.FontFamily, fontSize, bold: true);
        using var subFont = CreateFont(theme.Typography.FontFamily, Math.Max(10.5f, fontSize - 2f), bold: false);
        using var badgeFont = CreateFont(theme.Typography.FontFamily, 10.5f, bold: true);

        if (list.Items.Count == 0)
        {
            using var emptyPaint = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true };
            SKFontMetrics em = itemFont.Metrics;
            canvas.DrawText(
                list.EmptyText,
                content.CenterX,
                content.CenterY - (em.Ascent + em.Descent) * 0.5f,
                SKTextAlign.Center,
                itemFont,
                emptyPaint);
        }
        else
        {
            for (int i = 0; i < list.Items.Count; i++)
            {
                RectF itemRect = list.GetItemRect(i);
                if (itemRect.Bottom < content.Y - 2f || itemRect.Y > content.Bottom + 2f)
                    continue;

                ListItem item = list.Items[i];
                SKRect skItem = ToSKRect(itemRect);

                if (item.BackgroundColor.HasValue)
                {
                    using var customBg = new SKPaint { Color = item.BackgroundColor.Value.ToSKColor() };
                    canvas.DrawRect(skItem, customBg);
                }
                else if (list.AlternatingRowColors && (i % 2 == 1))
                {
                    using var altPaint = new SKPaint { Color = altBg.ToSKColor() };
                    canvas.DrawRect(skItem, altPaint);
                }

                if (item.IsSelected)
                {
                    using var selPaint = new SKPaint { Color = selectedBg.ToSKColor(), IsAntialias = true };
                    canvas.DrawRect(skItem, selPaint);

                    using var barPaint = new SKPaint { Color = theme.AccentColor.ToSKColor(), IsAntialias = true };
                    canvas.DrawRect(new SKRect(skItem.Left, skItem.Top + 3f, skItem.Left + 3.5f, skItem.Bottom - 3f), barPaint);
                }
                else if (list.HoveredItemIndex == i && item.IsEnabled)
                {
                    using var hovPaint = new SKPaint { Color = hoverBg.ToSKColor(), IsAntialias = true };
                    canvas.DrawRect(skItem, hovPaint);
                }

                FormigaColor fg = item.TextColor ?? baseText;
                if (!item.IsEnabled)
                    fg = fg.WithAlpha(110);

                float textLeft = skItem.Left + 12f;
                if (list.SelectionMode == ListSelectionMode.Multiple)
                {
                    float cbSize = 14f;
                    var cbRect = new SKRect(textLeft, skItem.MidY - cbSize * 0.5f, textLeft + cbSize, skItem.MidY + cbSize * 0.5f);
                    using var cbRRect = new SKRoundRect(cbRect, 3f, 3f);
                    if (item.IsSelected)
                    {
                        using var fill = new SKPaint { Color = theme.AccentColor.ToSKColor(), IsAntialias = true };
                        canvas.DrawRoundRect(cbRRect, fill);
                        DrawVectorIcon(canvas, "check", new RectF(cbRect.Left + 2f, cbRect.Top + 2f, cbSize - 4f, cbSize - 4f), SKColors.White);
                    }
                    else
                    {
                        using var stroke = new SKPaint { Color = theme.SurfaceBorderColor.ToSKColor(), Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, IsAntialias = true };
                        canvas.DrawRoundRect(cbRRect, stroke);
                    }
                    textLeft += cbSize + 9f;
                }

                if (!string.IsNullOrWhiteSpace(item.Icon))
                {
                    DrawVectorIcon(
                        canvas,
                        item.Icon,
                        new RectF(textLeft, skItem.MidY - 8f, 16f, 16f),
                        (item.IsSelected ? theme.AccentColor : fg).ToSKColor());
                    textLeft += 24f;
                }

                float rightPad = 10f;
                if (!string.IsNullOrWhiteSpace(item.Badge))
                {
                    float bw = Math.Clamp(badgeFont.MeasureText(item.Badge) + 14f, 28f, 96f);
                    var bRect = new SKRect(skItem.Right - bw - 10f, skItem.MidY - 10f, skItem.Right - 10f, skItem.MidY + 10f);
                    using var bRRect = new SKRoundRect(bRect, 10f, 10f);
                    using var bBg = new SKPaint { Color = theme.AccentColor.WithAlpha(34).ToSKColor(), IsAntialias = true };
                    using var bFg = new SKPaint { Color = theme.AccentColor.ToSKColor(), IsAntialias = true };
                    canvas.DrawRoundRect(bRRect, bBg);
                    SKFontMetrics bm = badgeFont.Metrics;
                    canvas.DrawText(item.Badge, bRect.MidX, bRect.MidY - (bm.Ascent + bm.Descent) * 0.5f, SKTextAlign.Center, badgeFont, bFg);
                    rightPad = bw + 18f;
                }

                canvas.Save();
                canvas.ClipRect(new SKRect(textLeft, skItem.Top + 2f, Math.Max(textLeft + 8f, skItem.Right - rightPad), skItem.Bottom - 2f));

                SKFont activeFont = item.IsSelected ? itemBoldFont : itemFont;
                using var fgPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
                SKFontMetrics fm = activeFont.Metrics;

                if (string.IsNullOrWhiteSpace(item.Subtitle))
                {
                    canvas.DrawText(item.Text, textLeft, skItem.MidY - (fm.Ascent + fm.Descent) * 0.5f, SKTextAlign.Left, activeFont, fgPaint);
                }
                else
                {
                    float topY = skItem.MidY - 7f - (fm.Ascent + fm.Descent) * 0.5f;
                    canvas.DrawText(item.Text, textLeft, topY, SKTextAlign.Left, activeFont, fgPaint);

                    using var subPaint = new SKPaint { Color = theme.MutedTextColor.ToSKColor(), IsAntialias = true };
                    SKFontMetrics sm = subFont.Metrics;
                    float subY = skItem.MidY + 9f - (sm.Ascent + sm.Descent) * 0.5f;
                    canvas.DrawText(item.Subtitle, textLeft, subY, SKTextAlign.Left, subFont, subPaint);
                }

                canvas.Restore();

                if (list.ShowDividers && i < list.Items.Count - 1)
                {
                    using var divPaint = new SKPaint { Color = dividerCol.ToSKColor(), StrokeWidth = 1f };
                    canvas.DrawLine(skItem.Left + 8f, skItem.Bottom - 0.5f, skItem.Right - 8f, skItem.Bottom - 0.5f, divPaint);
                }
            }
        }

        canvas.Restore();

        if (list.HasVerticalScrollbar)
        {
            DrawSimpleScrollbar(canvas, list.GetVerticalScrollbarTrackRect(), list.GetVerticalScrollbarThumbRect(), list.IsVerticalScrollbarHovered, theme, isHorizontal: false);
        }

        canvas.Restore();

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = list.IsFocused ? 1.6f : (style?.BorderWidth ?? 1.1f),
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);
    }

    private void DrawSideBar(SKCanvas canvas, FormigaSideBar sideBar, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(sideBar);

        bool isFloating = sideBar.DockMode == SideBarDockMode.Floating;
        float radius = sideBar.CornerRadius ?? style?.CornerRadius ?? (isFloating ? 12f : 0f);
        FormigaColor bg = sideBar.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#22252C") : FormigaColor.FromHex("#F6F8FC"));
        FormigaColor headerBg = sideBar.HeaderBackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#2C303A") : FormigaColor.FromHex("#EBF0F7"));
        FormigaColor border = sideBar.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor;
        FormigaColor accent = sideBar.AccentColor ?? theme.AccentColor;
        FormigaColor baseText = sideBar.TextColor ?? style?.ForegroundColor ?? theme.TextColor;

        SKRect rect = ToSKRect(sideBar.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        if (isFloating)
        {
            using var shadowPaint = new SKPaint
            {
                Color = new SKColor(0, 0, 0, theme.IsDark ? (byte)150 : (byte)80),
                IsAntialias = true,
                ImageFilter = SKImageFilter.CreateDropShadowOnly(0f, 8f, 14f, 14f, new SKColor(0, 0, 0, theme.IsDark ? (byte)160 : (byte)85))
            };
            canvas.DrawRoundRect(rrect, shadowPaint);
        }

        using (var fillPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, fillPaint);

        canvas.Save();
        canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);

        // Cabeçalho com título, controles de fixação (Esquerda / Flutuante / Direita) e botão recolher
        if (sideBar.ShowHeader)
        {
            RectF header = sideBar.GetHeaderRect();
            SKRect skHeader = ToSKRect(header);
            using (var hBg = new SKPaint { Color = headerBg.ToSKColor(), IsAntialias = true })
                canvas.DrawRect(skHeader, hBg);

            using (var sep = new SKPaint { Color = border.WithAlpha(160).ToSKColor(), StrokeWidth = 1f })
                canvas.DrawLine(skHeader.Left, skHeader.Bottom, skHeader.Right, skHeader.Bottom, sep);

            var (leftBtn, floatBtn, rightBtn, collapseBtn) = sideBar.GetHeaderActionRects();

            if (!sideBar.IsCollapsed)
            {
                float titleRight = leftBtn.Width > 0 ? leftBtn.X - 6f
                    : (collapseBtn.Width > 0 ? collapseBtn.X - 6f : skHeader.Right - 10f);

                canvas.Save();
                canvas.ClipRect(new SKRect(skHeader.Left + 8f, skHeader.Top, Math.Max(skHeader.Left + 16f, titleRight), skHeader.Bottom));
                using var titleFont = CreateFont(theme.Typography.FontFamily, 13f, bold: true);
                using var titlePaint = new SKPaint { Color = baseText.ToSKColor(), IsAntialias = true };
                SKFontMetrics tm = titleFont.Metrics;
                float textX = isFloating ? skHeader.Left + 18f : skHeader.Left + 12f;

                if (isFloating)
                {
                    using var gripPaint = new SKPaint { Color = theme.MutedTextColor.WithAlpha(170).ToSKColor(), IsAntialias = true };
                    for (int r = 0; r < 3; r++)
                    {
                        canvas.DrawCircle(skHeader.Left + 9f, skHeader.MidY - 5f + r * 5f, 1.2f, gripPaint);
                        canvas.DrawCircle(skHeader.Left + 13f, skHeader.MidY - 5f + r * 5f, 1.2f, gripPaint);
                    }
                }

                canvas.DrawText(sideBar.Title, textX, skHeader.MidY - (tm.Ascent + tm.Descent) * 0.5f, SKTextAlign.Left, titleFont, titlePaint);
                canvas.Restore();
            }

            if (leftBtn.Width > 0)
                DrawSideBarHeaderButton(canvas, leftBtn, SideBarHeaderAction.DockLeft,
                    sideBar.DockMode == SideBarDockMode.Left,
                    sideBar.HoveredHeaderAction == SideBarHeaderAction.DockLeft, accent, baseText, theme);

            if (floatBtn.Width > 0)
                DrawSideBarHeaderButton(canvas, floatBtn, SideBarHeaderAction.DockFloating,
                    sideBar.DockMode == SideBarDockMode.Floating,
                    sideBar.HoveredHeaderAction == SideBarHeaderAction.DockFloating, accent, baseText, theme);

            if (rightBtn.Width > 0)
                DrawSideBarHeaderButton(canvas, rightBtn, SideBarHeaderAction.DockRight,
                    sideBar.DockMode == SideBarDockMode.Right,
                    sideBar.HoveredHeaderAction == SideBarHeaderAction.DockRight, accent, baseText, theme);

            if (collapseBtn.Width > 0)
                DrawSideBarHeaderButton(canvas, collapseBtn, SideBarHeaderAction.ToggleCollapse,
                    sideBar.IsCollapsed,
                    sideBar.HoveredHeaderAction == SideBarHeaderAction.ToggleCollapse, accent, baseText, theme);
        }

        // Itens de navegação da barra lateral
        RectF vp = sideBar.GetItemsViewportRect();
        canvas.Save();
        canvas.ClipRect(ToSKRect(vp), SKClipOperation.Intersect, true);

        using var itemFont = CreateFont(theme.Typography.FontFamily, 13f, bold: false);
        using var itemBoldFont = CreateFont(theme.Typography.FontFamily, 13f, bold: true);
        using var badgeFont = CreateFont(theme.Typography.FontFamily, 10f, bold: true);

        for (int i = 0; i < sideBar.Items.Count; i++)
        {
            SideBarItem item = sideBar.Items[i];
            RectF itemRect = sideBar.GetItemRect(i);
            if (itemRect.Bottom < vp.Y - 2f || itemRect.Y > vp.Bottom + 2f)
                continue;

            if (item.IsSeparator)
            {
                using var sepPaint = new SKPaint { Color = border.WithAlpha(140).ToSKColor(), StrokeWidth = 1f };
                canvas.DrawLine(itemRect.X + 4f, itemRect.CenterY, itemRect.Right - 4f, itemRect.CenterY, sepPaint);
                continue;
            }

            bool isSelected = i == sideBar.SelectedIndex;
            bool isHovered = i == sideBar.HoveredItemIndex && item.IsEnabled;
            SKRect skItem = ToSKRect(itemRect);
            using var itemRRect = new SKRoundRect(skItem, 7f, 7f);

            if (isSelected)
            {
                using var selFill = new SKPaint { Color = accent.WithAlpha(theme.IsDark ? (byte)65 : (byte)32).ToSKColor(), IsAntialias = true };
                canvas.DrawRoundRect(itemRRect, selFill);
                using var indicator = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true };
                float barX = sideBar.DockMode == SideBarDockMode.Right ? skItem.Right - 3.5f : skItem.Left;
                canvas.DrawRoundRect(new SKRoundRect(new SKRect(barX, skItem.Top + 5f, barX + 3.5f, skItem.Bottom - 5f), 2f, 2f), indicator);
            }
            else if (isHovered)
            {
                using var hovFill = new SKPaint
                {
                    Color = (theme.IsDark ? new FormigaColor(255, 255, 255, 16) : new FormigaColor(15, 23, 42, 14)).ToSKColor(),
                    IsAntialias = true
                };
                canvas.DrawRoundRect(itemRRect, hovFill);
            }

            FormigaColor fg = isSelected ? accent : baseText;
            if (!item.IsEnabled)
                fg = fg.WithAlpha(100);

            if (sideBar.IsCollapsed)
            {
                if (!string.IsNullOrWhiteSpace(item.Icon))
                {
                    DrawVectorIcon(canvas, item.Icon, new RectF(skItem.MidX - 8f, skItem.MidY - 8f, 16f, 16f), fg.ToSKColor());
                }
                else
                {
                    string initial = string.IsNullOrWhiteSpace(item.Text) ? "•" : item.Text.Trim()[..1].ToUpperInvariant();
                    using var fgPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
                    SKFontMetrics fm = itemBoldFont.Metrics;
                    canvas.DrawText(initial, skItem.MidX, skItem.MidY - (fm.Ascent + fm.Descent) * 0.5f, SKTextAlign.Center, itemBoldFont, fgPaint);
                }
            }
            else
            {
                float textX = skItem.Left + 12f;
                if (!string.IsNullOrWhiteSpace(item.Icon))
                {
                    DrawVectorIcon(canvas, item.Icon, new RectF(textX, skItem.MidY - 8f, 16f, 16f), fg.ToSKColor());
                    textX += 24f;
                }

                float rightPad = 10f;
                if (!string.IsNullOrWhiteSpace(item.Badge))
                {
                    float bw = Math.Clamp(badgeFont.MeasureText(item.Badge) + 12f, 24f, 70f);
                    var bRect = new SKRect(skItem.Right - bw - 8f, skItem.MidY - 9f, skItem.Right - 8f, skItem.MidY + 9f);
                    using var bRRect = new SKRoundRect(bRect, 9f, 9f);
                    using var bBg = new SKPaint { Color = accent.WithAlpha(36).ToSKColor(), IsAntialias = true };
                    using var bFg = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true };
                    canvas.DrawRoundRect(bRRect, bBg);
                    SKFontMetrics bm = badgeFont.Metrics;
                    canvas.DrawText(item.Badge, bRect.MidX, bRect.MidY - (bm.Ascent + bm.Descent) * 0.5f, SKTextAlign.Center, badgeFont, bFg);
                    rightPad = bw + 14f;
                }

                canvas.Save();
                canvas.ClipRect(new SKRect(textX, skItem.Top, Math.Max(textX + 8f, skItem.Right - rightPad), skItem.Bottom));
                SKFont f = isSelected ? itemBoldFont : itemFont;
                using var fgPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
                SKFontMetrics fm = f.Metrics;
                canvas.DrawText(item.Text, textX, skItem.MidY - (fm.Ascent + fm.Descent) * 0.5f, SKTextAlign.Left, f, fgPaint);
                canvas.Restore();
            }
        }

        // Renderiza componentes filhos hospedados na barra lateral (quando expandida)
        if (!sideBar.IsCollapsed && sideBar.Children.Count > 0)
        {
            bool drawDevOverlays = context.DevModeEnabled && !(sideBar.OwnerPage?.IsDevToolWindow ?? false);
            foreach (FormigaView child in sideBar.Children)
            {
                if (!child.IsDisposed && child.IsVisible)
                {
                    DrawView(canvas, child, context);
                    if (drawDevOverlays)
                        DrawDevModeOverlay(canvas, child, context);
                }
            }
        }

        canvas.Restore();
        canvas.Restore();

        // Borda da barra lateral
        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = isFloating ? 1.2f : 1f,
            IsAntialias = true
        })
        {
            if (isFloating || radius > 0f)
            {
                canvas.DrawRoundRect(rrect, borderPaint);
            }
            else if (sideBar.DockMode == SideBarDockMode.Left)
            {
                canvas.DrawLine(rect.Right - 0.5f, rect.Top, rect.Right - 0.5f, rect.Bottom, borderPaint);
            }
            else
            {
                canvas.DrawLine(rect.Left + 0.5f, rect.Top, rect.Left + 0.5f, rect.Bottom, borderPaint);
            }
        }
    }

    private static void DrawSideBarHeaderButton(
        SKCanvas canvas,
        RectF rect,
        SideBarHeaderAction action,
        bool isActive,
        bool isHovered,
        FormigaColor accent,
        FormigaColor baseText,
        FormigaTheme theme)
    {
        SKRect skRect = ToSKRect(rect);
        using var rrect = new SKRoundRect(skRect, 4.5f, 4.5f);

        if (isActive)
        {
            using var bg = new SKPaint { Color = accent.WithAlpha(42).ToSKColor(), IsAntialias = true };
            canvas.DrawRoundRect(rrect, bg);
        }
        else if (isHovered)
        {
            using var bg = new SKPaint
            {
                Color = (theme.IsDark ? new FormigaColor(255, 255, 255, 24) : new FormigaColor(0, 0, 0, 18)).ToSKColor(),
                IsAntialias = true
            };
            canvas.DrawRoundRect(rrect, bg);
        }

        SKColor fg = (isActive ? accent : baseText.WithAlpha(205)).ToSKColor();
        using var stroke = new SKPaint { Color = fg, Style = SKPaintStyle.Stroke, StrokeWidth = 1.3f, IsAntialias = true };
        using var fill = new SKPaint { Color = fg, Style = SKPaintStyle.Fill, IsAntialias = true };

        float x = rect.X + 4f;
        float y = rect.Y + 5f;
        float w = rect.Width - 8f;
        float h = rect.Height - 10f;

        switch (action)
        {
            case SideBarHeaderAction.DockLeft:
                canvas.DrawRect(x, y, w, h, stroke);
                canvas.DrawRect(x, y, w * 0.36f, h, fill);
                break;

            case SideBarHeaderAction.DockFloating:
                canvas.DrawRect(x + 2f, y + 1.5f, w - 4f, h - 3f, stroke);
                canvas.DrawRect(x + 2f, y + 1.5f, w - 4f, 3f, fill);
                break;

            case SideBarHeaderAction.DockRight:
                canvas.DrawRect(x, y, w, h, stroke);
                canvas.DrawRect(x + w * 0.64f, y, w * 0.36f, h, fill);
                break;

            case SideBarHeaderAction.ToggleCollapse:
                canvas.DrawLine(x + 1f, y + 2f, x + w - 1f, y + 2f, stroke);
                canvas.DrawLine(x + 1f, y + h * 0.5f, x + w - 1f, y + h * 0.5f, stroke);
                canvas.DrawLine(x + 1f, y + h - 2f, x + w - 1f, y + h - 2f, stroke);
                break;
        }
    }

    private void DrawTabGroup(SKCanvas canvas, FormigaTabGroup tabGroup, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(tabGroup);

        float radius = tabGroup.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        FormigaColor bg = tabGroup.BackgroundColor ?? style?.BackgroundColor ?? theme.SurfaceColor;
        FormigaColor stripBg = tabGroup.TabStripBackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#24272F") : FormigaColor.FromHex("#EBF0F7"));
        FormigaColor activeTabBg = tabGroup.ActiveTabColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#323642") : FormigaColor.White);
        FormigaColor inactiveTabBg = tabGroup.InactiveTabColor ?? FormigaColor.Transparent;
        FormigaColor border = tabGroup.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor;
        FormigaColor accent = tabGroup.AccentColor ?? theme.AccentColor;
        FormigaColor baseText = tabGroup.TextColor ?? style?.ForegroundColor ?? theme.TextColor;

        SKRect rect = ToSKRect(tabGroup.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        canvas.Save();
        canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);

        // Faixa de guias (Horizontal no topo ou Vertical à esquerda)
        RectF strip = tabGroup.GetTabStripRect();
        SKRect skStrip = ToSKRect(strip);
        using (var stripPaint = new SKPaint { Color = stripBg.ToSKColor(), IsAntialias = true })
            canvas.DrawRect(skStrip, stripPaint);

        using (var sepPaint = new SKPaint { Color = border.WithAlpha(180).ToSKColor(), StrokeWidth = 1f })
        {
            if (tabGroup.Orientation == TabOrientation.Vertical)
                canvas.DrawLine(skStrip.Right - 0.5f, skStrip.Top, skStrip.Right - 0.5f, skStrip.Bottom, sepPaint);
            else
                canvas.DrawLine(skStrip.Left, skStrip.Bottom - 0.5f, skStrip.Right, skStrip.Bottom - 0.5f, sepPaint);
        }

        float fontSize = tabGroup.FontSize ?? style?.FontSize ?? 13f;
        using var tabFont = CreateFont(theme.Typography.FontFamily, fontSize, bold: false);
        using var activeFont = CreateFont(theme.Typography.FontFamily, fontSize, bold: true);
        using var badgeFont = CreateFont(theme.Typography.FontFamily, 10f, bold: true);

        canvas.Save();
        canvas.ClipRect(skStrip, SKClipOperation.Intersect, true);

        for (int i = 0; i < tabGroup.Tabs.Count; i++)
        {
            TabPageItem tab = tabGroup.Tabs[i];
            RectF tabRect = tabGroup.GetTabHeaderRect(i);
            SKRect skTab = ToSKRect(tabRect);
            bool isActive = i == tabGroup.SelectedIndex;
            bool isHovered = i == tabGroup.HoveredTabIndex && tab.IsEnabled;

            using var tabRRect = new SKRoundRect(skTab, 6f, 6f);

            if (isActive)
            {
                using var fill = new SKPaint { Color = activeTabBg.ToSKColor(), IsAntialias = true };
                canvas.DrawRoundRect(tabRRect, fill);

                using var tabBorder = new SKPaint
                {
                    Color = border.WithAlpha(160).ToSKColor(),
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 1f,
                    IsAntialias = true
                };
                canvas.DrawRoundRect(tabRRect, tabBorder);

                using var indicator = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true };
                if (tabGroup.Orientation == TabOrientation.Vertical)
                    canvas.DrawRoundRect(new SKRoundRect(new SKRect(skTab.Left + 1f, skTab.Top + 5f, skTab.Left + 4.5f, skTab.Bottom - 5f), 2f, 2f), indicator);
                else
                    canvas.DrawRoundRect(new SKRoundRect(new SKRect(skTab.Left + 6f, skTab.Bottom - 3.5f, skTab.Right - 6f, skTab.Bottom - 0.5f), 2f, 2f), indicator);
            }
            else if (isHovered)
            {
                using var hovFill = new SKPaint
                {
                    Color = (theme.IsDark ? new FormigaColor(255, 255, 255, 18) : new FormigaColor(15, 23, 42, 14)).ToSKColor(),
                    IsAntialias = true
                };
                canvas.DrawRoundRect(tabRRect, hovFill);
            }
            else if (inactiveTabBg.A > 0)
            {
                using var inFill = new SKPaint { Color = inactiveTabBg.ToSKColor(), IsAntialias = true };
                canvas.DrawRoundRect(tabRRect, inFill);
            }

            FormigaColor fg = isActive ? accent : baseText;
            if (!tab.IsEnabled)
                fg = fg.WithAlpha(105);

            float textLeft = skTab.Left + (tabGroup.Orientation == TabOrientation.Vertical ? 12f : 10f);
            float textRight = skTab.Right - 8f;

            if (!string.IsNullOrWhiteSpace(tab.Icon))
            {
                DrawVectorIcon(canvas, tab.Icon, new RectF(textLeft, skTab.MidY - 7f, 14f, 14f), fg.ToSKColor());
                textLeft += 20f;
            }

            if (tab.CanClose)
            {
                RectF closeRect = tabGroup.GetTabCloseButtonRect(i);
                bool closeHover = tabGroup.HoveredCloseTabIndex == i;
                if (closeHover)
                {
                    using var cBg = new SKPaint { Color = new SKColor(232, 17, 35, 220), IsAntialias = true };
                    canvas.DrawCircle(closeRect.CenterX, closeRect.CenterY, closeRect.Width * 0.5f, cBg);
                }

                using var xPaint = new SKPaint
                {
                    Color = closeHover ? SKColors.White : theme.MutedTextColor.ToSKColor(),
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 1.4f,
                    StrokeCap = SKStrokeCap.Round,
                    IsAntialias = true
                };
                float cx = closeRect.CenterX;
                float cy = closeRect.CenterY;
                canvas.DrawLine(cx - 3.2f, cy - 3.2f, cx + 3.2f, cy + 3.2f, xPaint);
                canvas.DrawLine(cx + 3.2f, cy - 3.2f, cx - 3.2f, cy + 3.2f, xPaint);
                textRight = closeRect.X - 4f;
            }

            if (!string.IsNullOrWhiteSpace(tab.Badge) && textRight - textLeft > 42f)
            {
                float bw = Math.Clamp(badgeFont.MeasureText(tab.Badge) + 10f, 20f, 54f);
                var bRect = new SKRect(textRight - bw, skTab.MidY - 8.5f, textRight, skTab.MidY + 8.5f);
                using var bRRect = new SKRoundRect(bRect, 8.5f, 8.5f);
                using var bBg = new SKPaint { Color = accent.WithAlpha(34).ToSKColor(), IsAntialias = true };
                using var bFg = new SKPaint { Color = accent.ToSKColor(), IsAntialias = true };
                canvas.DrawRoundRect(bRRect, bBg);
                SKFontMetrics bm = badgeFont.Metrics;
                canvas.DrawText(tab.Badge, bRect.MidX, bRect.MidY - (bm.Ascent + bm.Descent) * 0.5f, SKTextAlign.Center, badgeFont, bFg);
                textRight = bRect.Left - 5f;
            }

            canvas.Save();
            canvas.ClipRect(new SKRect(textLeft, skTab.Top, Math.Max(textLeft + 6f, textRight), skTab.Bottom));
            SKFont font = isActive ? activeFont : tabFont;
            using var fgPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
            SKFontMetrics fm = font.Metrics;
            canvas.DrawText(tab.Title, textLeft, skTab.MidY - (fm.Ascent + fm.Descent) * 0.5f, SKTextAlign.Left, font, fgPaint);
            canvas.Restore();
        }

        canvas.Restore();

        // Conteúdo da guia selecionada
        if (tabGroup.SelectedTab is { ContentPanel: { IsDisposed: false, IsVisible: true } activePanel })
        {
            DrawPanel(canvas, activePanel, context);
        }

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

    private void DrawTableView(SKCanvas canvas, FormigaTableView table, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(table);

        float radius = table.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        FormigaColor bg = table.BackgroundColor ?? style?.BackgroundColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#22252C") : FormigaColor.White);
        FormigaColor border = table.IsFocused
            ? theme.AccentColor
            : (table.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor);

        FormigaColor defaultGridLine = table.GridLineColor ?? theme.SurfaceBorderColor.WithAlpha(165);
        FormigaColor hLineCol = table.HorizontalLineColor ?? defaultGridLine;
        FormigaColor vLineCol = table.VerticalLineColor ?? defaultGridLine;
        FormigaColor headerLineCol = table.HeaderLineColor ?? hLineCol;

        FormigaColor defaultHeaderFill = table.HeaderFillColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#2F3440") : FormigaColor.FromHex("#EAF0F8"));
        FormigaColor defaultHeaderText = table.HeaderTextColor ?? theme.TextColor;
        FormigaColor defaultRowFill = table.RowFillColor ?? bg;
        FormigaColor defaultAltFill = table.AlternateRowFillColor
            ?? (theme.IsDark ? FormigaColor.FromHex("#282C35") : FormigaColor.FromHex("#F6F9FD"));
        FormigaColor selectedFill = table.SelectedRowFillColor ?? theme.AccentColor.WithAlpha(theme.IsDark ? (byte)85 : (byte)42);
        FormigaColor selectedText = table.SelectedRowTextColor ?? theme.TextColor;
        FormigaColor hoverFill = table.HoverRowFillColor
            ?? (theme.IsDark ? new FormigaColor(255, 255, 255, 16) : new FormigaColor(10, 132, 255, 18));
        FormigaColor baseText = table.TextColor ?? style?.ForegroundColor ?? theme.TextColor;

        SKRect rect = ToSKRect(table.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        using (var bgPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, bgPaint);

        canvas.Save();
        canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);

        float[] colWidths = table.ComputeColumnWidths();
        RectF vp = table.GetViewportRect();
        RectF headerRect = table.GetHeaderRect();
        RectF bodyRect = table.GetBodyRect();

        float bodyFontSize = table.FontSize ?? style?.FontSize ?? 13f;
        float headerFontSize = table.HeaderFontSize ?? Math.Max(12f, bodyFontSize);
        using var cellFont = CreateFont(theme.Typography.FontFamily, bodyFontSize, bold: false);
        using var cellBoldFont = CreateFont(theme.Typography.FontFamily, bodyFontSize, bold: true);
        using var headerFont = CreateFont(theme.Typography.FontFamily, headerFontSize, bold: true);

        bool drawHorizontal = table.GridLines is TableGridLinesVisibility.Both or TableGridLinesVisibility.Horizontal;
        bool drawVertical = table.GridLines is TableGridLinesVisibility.Both or TableGridLinesVisibility.Vertical;

        // 1. Cabeçalho da Tabela
        if (table.ShowHeader && headerRect.Height > 0f)
        {
            canvas.Save();
            canvas.ClipRect(ToSKRect(headerRect), SKClipOperation.Intersect, true);

            using (var hBg = new SKPaint { Color = defaultHeaderFill.ToSKColor() })
                canvas.DrawRect(ToSKRect(headerRect), hBg);

            float colX = headerRect.X - table.ScrollX;
            for (int c = 0; c < table.Columns.Count; c++)
            {
                TableColumn col = table.Columns[c];
                float colW = colWidths[c];
                SKRect cellRect = new(colX, headerRect.Y, colX + colW, headerRect.Bottom);

                if (col.HeaderFillColor.HasValue)
                {
                    using var colFill = new SKPaint { Color = col.HeaderFillColor.Value.ToSKColor() };
                    canvas.DrawRect(cellRect, colFill);
                }

                if (table.HoveredHeaderIndex == c && table.AllowColumnSort && col.Sortable)
                {
                    using var hov = new SKPaint
                    {
                        Color = (theme.IsDark ? new FormigaColor(255, 255, 255, 18) : new FormigaColor(0, 0, 0, 12)).ToSKColor()
                    };
                    canvas.DrawRect(cellRect, hov);
                }

                string title = col.Header;
                if (table.SortColumnIndex == c)
                    title += table.SortAscending ? " ▲" : " ▼";

                canvas.Save();
                canvas.ClipRect(new SKRect(cellRect.Left + 8f, cellRect.Top, Math.Max(cellRect.Left + 10f, cellRect.Right - 8f), cellRect.Bottom));
                using var fgPaint = new SKPaint { Color = (col.HeaderTextColor ?? defaultHeaderText).ToSKColor(), IsAntialias = true };
                SKFontMetrics hm = headerFont.Metrics;
                float baselineY = cellRect.MidY - (hm.Ascent + hm.Descent) * 0.5f;
                var (tx, align) = ResolveCellTextPosition(cellRect, col.Alignment);
                canvas.DrawText(title, tx, baselineY, align, headerFont, fgPaint);
                canvas.Restore();

                if (drawVertical && c < table.Columns.Count - 1)
                {
                    using var vPaint = new SKPaint { Color = vLineCol.ToSKColor(), StrokeWidth = table.GridLineThickness };
                    canvas.DrawLine(cellRect.Right, cellRect.Top, cellRect.Right, cellRect.Bottom, vPaint);
                }

                colX += colW;
            }

            using (var headerSep = new SKPaint { Color = headerLineCol.ToSKColor(), StrokeWidth = Math.Max(1f, table.GridLineThickness) })
                canvas.DrawLine(headerRect.X, headerRect.Bottom - 0.5f, headerRect.Right, headerRect.Bottom - 0.5f, headerSep);

            canvas.Restore();
        }

        // 2. Corpo da Tabela (Linhas, Células e Linhas de Grade Customizáveis)
        canvas.Save();
        canvas.ClipRect(ToSKRect(bodyRect), SKClipOperation.Intersect, true);

        float totalColsW = Math.Max(bodyRect.Width, table.GetTotalColumnsWidth());

        for (int r = 0; r < table.Rows.Count; r++)
        {
            float rowY = bodyRect.Y + r * table.RowHeight - table.ScrollY;
            if (rowY + table.RowHeight < bodyRect.Y - 2f || rowY > bodyRect.Bottom + 2f)
                continue;

            TableRow row = table.Rows[r];
            SKRect rowRect = new(bodyRect.X, rowY, bodyRect.Right, rowY + table.RowHeight);
            bool isSelected = r == table.SelectedRowIndex;
            bool isHovered = r == table.HoveredRowIndex;

            // Cor de preenchimento da linha (seleção > cor da linha > zebrado > padrão)
            FormigaColor rowBg = row.FillColor
                ?? (table.UseAlternatingRowColors && (r % 2 == 1) ? defaultAltFill : defaultRowFill);

            using (var rowFill = new SKPaint { Color = rowBg.ToSKColor() })
                canvas.DrawRect(rowRect, rowFill);

            if (isSelected)
            {
                using var selFill = new SKPaint { Color = selectedFill.ToSKColor() };
                canvas.DrawRect(rowRect, selFill);
            }
            else if (isHovered)
            {
                using var hovFill = new SKPaint { Color = hoverFill.ToSKColor() };
                canvas.DrawRect(rowRect, hovFill);
            }

            // Células
            float colX = bodyRect.X - table.ScrollX;
            for (int c = 0; c < table.Columns.Count; c++)
            {
                float colW = colWidths[c];
                SKRect cellRect = new(colX, rowY, colX + colW, rowY + table.RowHeight);
                TableCell? cell = c < row.Cells.Count ? row.Cells[c] : null;

                if (cell?.FillColor is FormigaColor cellFillCol)
                {
                    using var cFill = new SKPaint { Color = cellFillCol.ToSKColor() };
                    canvas.DrawRect(cellRect, cFill);
                    if (isSelected)
                    {
                        using var selTint = new SKPaint { Color = selectedFill.WithAlpha(90).ToSKColor() };
                        canvas.DrawRect(cellRect, selTint);
                    }
                }

                if (cell is not null && !string.IsNullOrEmpty(cell.Text))
                {
                    FormigaColor fg = cell.TextColor ?? row.TextColor ?? (isSelected ? selectedText : baseText);
                    SKFont font = cell.Bold ? cellBoldFont : cellFont;
                    TextAlignment cellAlign = cell.Alignment ?? table.Columns[c].Alignment;

                    canvas.Save();
                    canvas.ClipRect(new SKRect(cellRect.Left + 8f, cellRect.Top, Math.Max(cellRect.Left + 10f, cellRect.Right - 8f), cellRect.Bottom));
                    using var fgPaint = new SKPaint { Color = fg.ToSKColor(), IsAntialias = true };
                    SKFontMetrics cm = font.Metrics;
                    float baselineY = cellRect.MidY - (cm.Ascent + cm.Descent) * 0.5f;
                    var (tx, skAlign) = ResolveCellTextPosition(cellRect, cellAlign);
                    canvas.DrawText(cell.Text, tx, baselineY, skAlign, font, fgPaint);
                    canvas.Restore();
                }

                colX += colW;
            }

            // Linha horizontal da grade (suporta cor customizada por linha ou global)
            if (drawHorizontal)
            {
                FormigaColor lineCol = row.GridLineColor ?? hLineCol;
                using var hPaint = new SKPaint { Color = lineCol.ToSKColor(), StrokeWidth = table.GridLineThickness };
                canvas.DrawLine(bodyRect.X, rowRect.Bottom - 0.5f, bodyRect.X + totalColsW, rowRect.Bottom - 0.5f, hPaint);
            }
        }

        // Linhas verticais contínuas entre colunas
        if (drawVertical && table.Columns.Count > 1)
        {
            float colX = bodyRect.X - table.ScrollX;
            using var vPaint = new SKPaint { Color = vLineCol.ToSKColor(), StrokeWidth = table.GridLineThickness };
            for (int c = 0; c < table.Columns.Count - 1; c++)
            {
                colX += colWidths[c];
                canvas.DrawLine(colX, bodyRect.Y, colX, bodyRect.Bottom, vPaint);
            }
        }

        canvas.Restore();

        // 3. Barras de rolagem X e Y
        if (table.HasVerticalScrollbar)
            DrawSimpleScrollbar(canvas, table.GetVerticalScrollbarTrackRect(), table.GetVerticalScrollbarThumbRect(), table.IsVerticalScrollbarHovered, theme, isHorizontal: false);

        if (table.HasHorizontalScrollbar)
            DrawSimpleScrollbar(canvas, table.GetHorizontalScrollbarTrackRect(), table.GetHorizontalScrollbarThumbRect(), table.IsHorizontalScrollbarHovered, theme, isHorizontal: true);

        canvas.Restore();

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = table.IsFocused ? 1.6f : (style?.BorderWidth ?? 1.1f),
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);
    }

    private static (float X, SKTextAlign Align) ResolveCellTextPosition(SKRect cellRect, TextAlignment alignment) =>
        alignment switch
        {
            TextAlignment.Center => (cellRect.MidX, SKTextAlign.Center),
            TextAlignment.Right => (cellRect.Right - 10f, SKTextAlign.Right),
            _ => (cellRect.Left + 10f, SKTextAlign.Left)
        };

    private static void DrawSimpleScrollbar(
        SKCanvas canvas,
        RectF track,
        RectF thumb,
        bool isHovered,
        FormigaTheme theme,
        bool isHorizontal)
    {
        SKColor trackBg = theme.IsDark
            ? new SKColor(28, 30, 36, 210)
            : new SKColor(228, 233, 241, 215);
        SKColor thumbColor = isHovered
            ? theme.AccentColor.WithAlpha(220).ToSKColor()
            : (theme.IsDark ? new SKColor(125, 134, 150, 180) : new SKColor(148, 160, 178, 185));

        using (var trackPaint = new SKPaint { Color = trackBg, IsAntialias = true })
            canvas.DrawRect(ToSKRect(track), trackPaint);

        float r = (isHorizontal ? thumb.Height : thumb.Width) * 0.5f;
        using var thumbRRect = new SKRoundRect(ToSKRect(thumb), r, r);
        using var thumbPaint = new SKPaint { Color = thumbColor, IsAntialias = true };
        canvas.DrawRoundRect(thumbRRect, thumbPaint);
    }
}
