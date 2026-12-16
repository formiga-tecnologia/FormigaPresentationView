using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.Rendering;

/// <summary>
/// Renderizador 2D multiplataforma baseado em SkiaSharp.
/// Desenha janelas principais, janelas internas (MDI) nos estilos Minimal ou Classic (Glass),
/// bordas arredondadas, sombras, transparências, animações e componentes.
/// </summary>
public sealed partial class SkiaRenderer : IDisposable
{
    private readonly Dictionary<(string Family, bool Bold), SKTypeface> _typefaceCache = new();

    /// <summary>Renderiza uma janela nativa raiz e toda a sua árvore de views e janelas internas.</summary>
    public void RenderRootPage(FormigaPage rootPage, RenderContext context)
    {
        if (rootPage.IsClosed)
            return;

        SKCanvas canvas = context.Canvas;
        FormigaTheme theme = context.Theme;

        canvas.Save();
        if (context.DpiScale > 0.01f && MathF.Abs(context.DpiScale - 1f) > 0.01f)
            canvas.Scale(context.DpiScale);

        // 1. Fundo da janela principal (gradiente suave ou cor customizada)
        DrawPageBackground(canvas, new RectF(0, 0, rootPage.Width, rootPage.Height), rootPage, theme, cornerRadius: 0f);

        // 2. Componentes da janela raiz
        bool drawDevOverlays = context.DevModeEnabled && !rootPage.IsDevToolWindow;
        foreach (FormigaView view in rootPage.Views)
        {
            if (!view.IsDisposed && view.IsVisible)
            {
                DrawView(canvas, view, context);
                if (drawDevOverlays)
                    DrawDevModeOverlay(canvas, view, context);
            }
        }

        // 2.5. Sobreposições (dropdowns de MenuBar, ComboBox e tooltips de ToolBar) da janela raiz
        DrawPageOverlays(canvas, rootPage, context);

        // 3. Janelas secundárias internas (Outside = false) em ordem Z
        foreach (FormigaPage child in rootPage.ChildPages)
        {
            if (child.IsEmbeddedChild && !child.IsClosed)
                DrawEmbeddedWindow(canvas, rootPage, child, context);
        }

        // 4. Menu de contexto flutuante (botão direito do mouse) sempre no topo
        if (rootPage.ActiveContextMenu is { IsOpen: true } activeMenu)
        {
            DrawContextMenu(canvas, activeMenu, context);
        }

        // 5. Fantasma flutuante de Drag and Drop (card ou componente sendo arrastado)
        if (context.DraggingCard is not null || context.DraggingItemView is not null)
        {
            DrawDragGhost(canvas, context);
        }

        // 6. Indicador visual suave quando arquivos do PC estão sendo arrastados sobre a janela
        if (rootPage.IsFileDragHovering)
        {
            DrawPageFileDropHighlight(canvas, new RectF(4f, 4f, rootPage.Width - 8f, rootPage.Height - 8f), theme);
        }

        // 6.5. Toasts de notificação flutuantes (com desaparecimento suave em opacidade)
        if (rootPage.ActiveToasts.Count > 0)
        {
            DrawToasts(canvas, rootPage, context);
        }

        // 7. Borda sutil externa em janelas nativas sem moldura do SO (HideStandartMenu = true)
        if (rootPage.IsNativeWindow && rootPage.HideStandartMenu && rootPage.DisplayMode != WindowDisplayMode.Maximized)
        {
            using var borderPaint = new SKPaint
            {
                Color = theme.SurfaceBorderColor.WithAlpha(190).ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1f,
                IsAntialias = false
            };
            canvas.DrawRect(new SKRect(0.5f, 0.5f, rootPage.Width - 0.5f, rootPage.Height - 0.5f), borderPaint);
        }

        canvas.Restore();
    }

    /// <summary>Calcula os retângulos dos 3 botões de controle da barra de título (Fechar, Minimizar, Maximizar).</summary>
    public static (RectF CloseRect, RectF MinimizeRect, RectF MaximizeRect) GetChromeButtonRects(
        FormigaPage embeddedPage,
        FormigaTheme theme)
    {
        float titleH = theme.TitleBarHeight;
        RectF titleRect = embeddedPage.GetTitleBarRect(titleH);

        if (theme.ChromeStyle == WindowChromeStyle.Minimal)
        {
            float diameter = 12f;
            float y = titleRect.Y + (titleH - diameter) * 0.5f;
            float startX = titleRect.X + 12f;
            float gap = 20f;

            return (
                new RectF(startX, y, diameter, diameter),
                new RectF(startX + gap, y, diameter, diameter),
                new RectF(startX + gap * 2f, y, diameter, diameter));
        }
        else
        {
            // Estilo Classic: botões à direita
            float btnW = 28f;
            float btnH = 20f;
            float y = titleRect.Y + (titleH - btnH) * 0.5f;
            float right = titleRect.Right - 8f;

            var closeRect = new RectF(right - btnW, y, btnW, btnH);
            var maxRect = new RectF(closeRect.X - btnW - 3f, y, btnW, btnH);
            var minRect = new RectF(maxRect.X - btnW - 3f, y, btnW, btnH);

            return (closeRect, minRect, maxRect);
        }
    }

    private void DrawEmbeddedWindow(SKCanvas canvas, FormigaPage parentPage, FormigaPage child, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        float progress = AnimationEngine.EaseOutCubic(child.TransitionProgress);
        float titleH = theme.TitleBarHeight;
        RectF outer = child.GetOuterBounds(titleH);
        float cornerRadius = child.Style?.CornerRadius ?? theme.WindowCornerRadius;

        // Backdrop translúcido opcional sobre a janela pai
        if (child.DimParentBackdrop && child.DisplayMode != WindowDisplayMode.Minimized)
        {
            byte dimAlpha = (byte)(theme.ModalBackdropColor.A * progress);
            using var dimPaint = new SKPaint
            {
                Color = theme.ModalBackdropColor.WithAlpha(dimAlpha).ToSKColor(),
                Style = SKPaintStyle.Fill
            };
            RectF parentClient = parentPage.GetClientRect(titleH);
            canvas.DrawRect(ToSKRect(parentClient), dimPaint);
        }

        canvas.Save();

        // Animação suave de escala e opacidade na abertura
        if (progress < 0.999f)
        {
            float scale = 0.94f + (0.06f * progress);
            canvas.Translate(outer.CenterX, outer.CenterY);
            canvas.Scale(scale);
            canvas.Translate(-outer.CenterX, -outer.CenterY);

            using var layerPaint = new SKPaint { Color = new SKColor(255, 255, 255, (byte)(255 * progress)) };
            canvas.SaveLayer(layerPaint);
        }

        SKRect skOuter = ToSKRect(outer);
        using var windowRRect = new SKRoundRect(skOuter, cornerRadius, cornerRadius);

        // Sombra projetada suave da janela
        ShadowStyle shadow = child.Style?.Shadow ?? theme.WindowShadow;
        using (var shadowPaint = new SKPaint
        {
            Color = shadow.Color.ToSKColor(),
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
            ImageFilter = SKImageFilter.CreateDropShadowOnly(
                shadow.OffsetX, shadow.OffsetY, shadow.BlurRadius * 0.5f, shadow.BlurRadius * 0.5f,
                shadow.Color.ToSKColor())
        })
        {
            canvas.DrawRoundRect(windowRRect, shadowPaint);
        }

        // Recorta conteúdo interno aos cantos arredondados da janela
        canvas.Save();
        canvas.ClipRoundRect(windowRRect, SKClipOperation.Intersect, true);

        // Fundo do corpo da janela interna
        DrawPageBackground(canvas, outer, child, theme, cornerRadius: 0f, isEmbeddedSurface: true);

        // Barra de título (Minimal ou Classic)
        DrawEmbeddedTitleBar(canvas, child, theme);

        // Conteúdo interno da janela (se não minimizada)
        if (child.DisplayMode != WindowDisplayMode.Minimized)
        {
            bool drawDevOverlays = context.DevModeEnabled && !child.IsDevToolWindow;
            foreach (FormigaView view in child.Views)
            {
                if (!view.IsDisposed && view.IsVisible)
                {
                    DrawView(canvas, view, context);
                    if (drawDevOverlays)
                        DrawDevModeOverlay(canvas, view, context);
                }
            }

            // Sobreposições da janela interna (dropdowns de MenuBar, ComboBox e tooltips)
            DrawPageOverlays(canvas, child, context);

            // Suporta janelas filhas aninhadas dentro de janelas filhas
            foreach (FormigaPage grandChild in child.ChildPages)
            {
                if (grandChild.IsEmbeddedChild && !grandChild.IsClosed)
                    DrawEmbeddedWindow(canvas, child, grandChild, context);
            }
        }

        canvas.Restore();

        // Borda nítida ao redor da janela interna
        FormigaColor borderColor = child.Style?.BorderColor ?? theme.SurfaceBorderColor;
        using (var borderPaint = new SKPaint
        {
            Color = borderColor.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = child.Style?.BorderWidth ?? 1.2f,
            IsAntialias = true
        })
        {
            canvas.DrawRoundRect(windowRRect, borderPaint);
        }

        // Alça visual discreta no canto inferior direito quando a janela interna pode ser redimensionada (Resize = true)
        if (child.Resizable && child.DisplayMode == WindowDisplayMode.Normal)
        {
            using var gripPaint = new SKPaint
            {
                Color = theme.MutedTextColor.WithAlpha(150).ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1.3f,
                StrokeCap = SKStrokeCap.Round,
                IsAntialias = true
            };
            float rx = outer.Right - 4f;
            float ry = outer.Bottom - 4f;
            canvas.DrawLine(rx - 9f, ry, rx, ry - 9f, gripPaint);
            canvas.DrawLine(rx - 5.5f, ry, rx, ry - 5.5f, gripPaint);
            canvas.DrawLine(rx - 2f, ry, rx, ry - 2f, gripPaint);
        }

        if (progress < 0.999f)
            canvas.Restore(); // SaveLayer

        canvas.Restore();
    }

    private void DrawEmbeddedTitleBar(SKCanvas canvas, FormigaPage child, FormigaTheme theme)
    {
        float titleH = theme.TitleBarHeight;
        RectF bar = child.GetTitleBarRect(titleH);
        SKRect skBar = ToSKRect(bar);

        using (var barPaint = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(bar.X, bar.Y),
                new SKPoint(bar.X, bar.Bottom),
                new[] { theme.TitleBarStart.ToSKColor(), theme.TitleBarEnd.ToSKColor() },
                SKShaderTileMode.Clamp)
        })
        {
            canvas.DrawRect(skBar, barPaint);
        }

        // Reflexo vítreo superior característico do estilo Classic/Glass
        if (theme.ChromeStyle == WindowChromeStyle.Classic && theme.EnableGlossyHighlight)
        {
            using var glossPaint = new SKPaint
            {
                IsAntialias = true,
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(bar.X, bar.Y),
                    new SKPoint(bar.X, bar.Y + titleH * 0.55f),
                    new[] { new SKColor(255, 255, 255, 130), new SKColor(255, 255, 255, 28) },
                    SKShaderTileMode.Clamp)
            };
            canvas.DrawRect(new SKRect(bar.X, bar.Y, bar.Right, bar.Y + titleH * 0.52f), glossPaint);
        }

        // Linha divisória inferior da barra de título
        using (var sepPaint = new SKPaint
        {
            Color = theme.SurfaceBorderColor.WithAlpha(160).ToSKColor(),
            StrokeWidth = 1f
        })
        {
            canvas.DrawLine(bar.X, bar.Bottom, bar.Right, bar.Bottom, sepPaint);
        }

        var (closeRect, minRect, maxRect) = GetChromeButtonRects(child, theme);

        if (theme.ChromeStyle == WindowChromeStyle.Minimal)
        {
            DrawTrafficLight(canvas, closeRect, FormigaColor.FromHex("#FF5F56"), FormigaColor.FromHex("#E0443E"));
            DrawTrafficLight(canvas, minRect, FormigaColor.FromHex("#FFBD2E"), FormigaColor.FromHex("#DEA123"));
            DrawTrafficLight(canvas, maxRect, FormigaColor.FromHex("#27C93F"), FormigaColor.FromHex("#1AAB29"));
        }
        else
        {
            DrawClassicChromeButton(canvas, minRect, "−", FormigaColor.FromHex("#D6EAF9"), FormigaColor.FromHex("#9EC7E8"), FormigaColor.FromHex("#1A3B5C"));
            DrawClassicChromeButton(canvas, maxRect, "□", FormigaColor.FromHex("#D6EAF9"), FormigaColor.FromHex("#9EC7E8"), FormigaColor.FromHex("#1A3B5C"));
            DrawClassicChromeButton(canvas, closeRect, "×", FormigaColor.FromHex("#F18276"), FormigaColor.FromHex("#C7382A"), FormigaColor.White);
        }

        // Título da janela
        using var font = CreateFont(theme.Typography.FontFamily, theme.Typography.WindowTitleFontSize, bold: true);
        using var textPaint = new SKPaint
        {
            Color = theme.TitleBarTextColor.ToSKColor(),
            IsAntialias = true
        };

        SKFontMetrics metrics = font.Metrics;
        float baselineY = bar.CenterY - (metrics.Ascent + metrics.Descent) * 0.5f;

        if (theme.ChromeStyle == WindowChromeStyle.Minimal)
        {
            canvas.DrawText(child.Title, bar.CenterX, baselineY, SKTextAlign.Center, font, textPaint);
        }
        else
        {
            canvas.DrawText(child.Title, bar.X + 12f, baselineY, SKTextAlign.Left, font, textPaint);
        }
    }

    private static void DrawTrafficLight(SKCanvas canvas, RectF rect, FormigaColor fill, FormigaColor stroke)
    {
        float cx = rect.CenterX;
        float cy = rect.CenterY;
        float r = rect.Width * 0.5f;

        using var fillPaint = new SKPaint { Color = fill.ToSKColor(), IsAntialias = true, Style = SKPaintStyle.Fill };
        using var strokePaint = new SKPaint { Color = stroke.ToSKColor(), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 0.8f };
        canvas.DrawCircle(cx, cy, r, fillPaint);
        canvas.DrawCircle(cx, cy, r, strokePaint);
    }

    private void DrawClassicChromeButton(
        SKCanvas canvas,
        RectF rect,
        string glyph,
        FormigaColor topColor,
        FormigaColor bottomColor,
        FormigaColor glyphColor)
    {
        SKRect skRect = ToSKRect(rect);
        using var rrect = new SKRoundRect(skRect, 3.5f, 3.5f);

        using (var bgPaint = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(rect.X, rect.Y),
                new SKPoint(rect.X, rect.Bottom),
                new[] { topColor.ToSKColor(), bottomColor.ToSKColor() },
                SKShaderTileMode.Clamp)
        })
        {
            canvas.DrawRoundRect(rrect, bgPaint);
        }

        using (var borderPaint = new SKPaint
        {
            Color = new SKColor(60, 100, 140, 175),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 0.9f,
            IsAntialias = true
        })
        {
            canvas.DrawRoundRect(rrect, borderPaint);
        }

        using var font = CreateFont("Segoe UI", 12f, bold: true);
        using var textPaint = new SKPaint { Color = glyphColor.ToSKColor(), IsAntialias = true };
        SKFontMetrics metrics = font.Metrics;
        float baselineY = rect.CenterY - (metrics.Ascent + metrics.Descent) * 0.5f;
        canvas.DrawText(glyph, rect.CenterX, baselineY, SKTextAlign.Center, font, textPaint);
    }

    private static void DrawPageBackground(
        SKCanvas canvas,
        RectF area,
        FormigaPage page,
        FormigaTheme theme,
        float cornerRadius,
        bool isEmbeddedSurface = false)
    {
        SKRect skArea = ToSKRect(area);
        FormigaColor? customBg = page.BackgroundColor ?? page.Style?.BackgroundColor;

        using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };

        if (customBg.HasValue)
        {
            FormigaColor? endColor = page.Style?.BackgroundGradientEnd;
            if (endColor.HasValue)
            {
                paint.Shader = SKShader.CreateLinearGradient(
                    new SKPoint(area.X, area.Y),
                    new SKPoint(area.X, area.Bottom),
                    new[] { customBg.Value.ToSKColor(), endColor.Value.ToSKColor() },
                    SKShaderTileMode.Clamp);
            }
            else
            {
                paint.Color = customBg.Value.ToSKColor();
            }
        }
        else if (isEmbeddedSurface)
        {
            paint.Color = theme.SurfaceColor.ToSKColor();
        }
        else
        {
            paint.Shader = SKShader.CreateLinearGradient(
                new SKPoint(area.X, area.Y),
                new SKPoint(area.X, area.Bottom),
                new[] { theme.WindowBackgroundStart.ToSKColor(), theme.WindowBackgroundEnd.ToSKColor() },
                SKShaderTileMode.Clamp);
        }

        if (cornerRadius > 0f)
        {
            using var rrect = new SKRoundRect(skArea, cornerRadius, cornerRadius);
            canvas.DrawRoundRect(rrect, paint);
        }
        else
        {
            canvas.DrawRect(skArea, paint);
        }
    }

    private void DrawView(SKCanvas canvas, FormigaView view, RenderContext context)
    {
        ViewStyle? resolvedStyle = context.ThemeManager.GetViewStyle(view);
        float effectiveOpacity = view.GetEffectiveOpacity(resolvedStyle);
        if (effectiveOpacity <= 0.001f)
            return;

        bool applyRotation = view is not FormigaImage && MathF.Abs(view.RotationDegrees) > 0.01f;
        bool hasTransform = MathF.Abs(view.RenderOffsetX) > 0.01f
            || MathF.Abs(view.RenderOffsetY) > 0.01f
            || MathF.Abs(view.Scale - 1f) > 0.001f
            || applyRotation;
        bool useOpacityLayer = effectiveOpacity < 0.999f;

        if (hasTransform)
        {
            canvas.Save();
            if (MathF.Abs(view.RenderOffsetX) > 0.01f || MathF.Abs(view.RenderOffsetY) > 0.01f)
                canvas.Translate(view.RenderOffsetX, view.RenderOffsetY);

            if (MathF.Abs(view.Scale - 1f) > 0.001f || applyRotation)
            {
                float cx = view.Bounds.CenterX;
                float cy = view.Bounds.CenterY;
                canvas.Translate(cx, cy);
                if (applyRotation)
                    canvas.RotateDegrees(view.RotationDegrees);
                if (MathF.Abs(view.Scale - 1f) > 0.001f)
                    canvas.Scale(view.Scale);
                canvas.Translate(-cx, -cy);
            }
        }

        if (useOpacityLayer)
        {
            byte alpha = (byte)Math.Clamp(MathF.Round(effectiveOpacity * 255f), 0f, 255f);
            using var layerPaint = new SKPaint { Color = new SKColor(255, 255, 255, alpha) };
            canvas.SaveLayer(layerPaint);
        }

        switch (view)
        {
            case FormigaPanel panel:
                DrawPanel(canvas, panel, context);
                break;
            case FormigaButton button:
                DrawButton(canvas, button, context);
                break;
            case FormigaText text:
                DrawText(canvas, text, context);
                break;
            case FormigaMenuBar menuBar:
                DrawMenuBar(canvas, menuBar, context);
                break;
            case FormigaToolBar toolBar:
                DrawToolBar(canvas, toolBar, context);
                break;
            case FormigaCheckBox checkBox:
                DrawCheckBox(canvas, checkBox, context);
                break;
            case FormigaRadioButton radioButton:
                DrawRadioButton(canvas, radioButton, context);
                break;
            case FormigaComboBox comboBox:
                DrawComboBox(canvas, comboBox, context);
                break;
            case FormigaInput input:
                DrawInput(canvas, input, context);
                break;
            case FormigaSlider slider:
                DrawSlider(canvas, slider, context);
                break;
            case FormigaRichBox richBox:
                DrawRichBox(canvas, richBox, context);
                break;
            case FormigaImage image:
                DrawImage(canvas, image, context);
                break;
            case FormigaCardList cardList:
                DrawCardList(canvas, cardList, context);
                break;
            case FormigaFilePicker filePicker:
                DrawFilePicker(canvas, filePicker, context);
                break;
            case FormigaList list:
                DrawList(canvas, list, context);
                break;
            case FormigaSideBar sideBar:
                DrawSideBar(canvas, sideBar, context);
                break;
            case FormigaTabGroup tabGroup:
                DrawTabGroup(canvas, tabGroup, context);
                break;
            case FormigaTableView tableView:
                DrawTableView(canvas, tableView, context);
                break;
            case FormigaProgressBar progressBar:
                DrawProgressBar(canvas, progressBar, context);
                break;
            case FormigaDateTimePicker dateTimePicker:
                DrawDateTimePicker(canvas, dateTimePicker, context);
                break;
            case FormigaTreeView treeView:
                DrawTreeView(canvas, treeView, context);
                break;
            case FormigaWebBrowser webBrowser:
                DrawWebBrowser(canvas, webBrowser, context);
                break;
            case FormigaChart chart:
                DrawChart(canvas, chart, context);
                break;
            case FormigaChartFilter chartFilter:
                DrawChartFilter(canvas, chartFilter, context);
                break;
        }

        if (useOpacityLayer)
            canvas.Restore();

        if (hasTransform)
            canvas.Restore();
    }

    /// <summary>
    /// Desenha o destaque azul do Modo Desenvolvimento quando o mouse está sobre um componente
    /// ou enquanto o usuário o arrasta, exibindo bordas azuis, alças e etiqueta de coordenadas X/Y.
    /// </summary>
    private void DrawDevModeOverlay(SKCanvas canvas, FormigaView view, RenderContext context)
    {
        bool isDragging = ReferenceEquals(view, context.DevDraggingView);
        bool isHovered = view.IsHovered;
        bool isSelected = ReferenceEquals(view, context.DevSelectedView);

        if (!isHovered && !isDragging && !isSelected)
            return;

        SKRect rect = ToSKRect(view.Bounds);
        float radius = view switch
        {
            FormigaButton b => b.CornerRadius ?? context.Theme.ControlCornerRadius,
            FormigaPanel p => p.CornerRadius ?? context.Theme.WindowCornerRadius,
            _ => 4f
        };

        using var rrect = new SKRoundRect(rect, radius, radius);

        // Preenchimento azul translúcido quando o mouse está em cima ou arrastando
        if (isHovered || isDragging)
        {
            byte fillAlpha = isDragging ? (byte)135 : (byte)95;
            using var blueFill = new SKPaint
            {
                Color = new SKColor(10, 132, 255, fillAlpha),
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };
            canvas.DrawRoundRect(rrect, blueFill);
        }

        // Contorno azul nítido
        using (var blueBorder = new SKPaint
        {
            Color = isDragging ? new SKColor(56, 189, 248, 255) : new SKColor(10, 132, 255, isHovered ? (byte)255 : (byte)165),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = isDragging ? 2.6f : (isHovered ? 2.2f : 1.3f),
            IsAntialias = true
        })
        {
            canvas.DrawRoundRect(rrect, blueBorder);
        }

        // Alças nos 4 cantos + etiqueta flutuante com coordenadas X/Y ao vivo
        if (isHovered || isDragging)
        {
            const float handleRadius = 3.2f;
            using var handlePaint = new SKPaint { Color = new SKColor(255, 255, 255, 245), IsAntialias = true };
            using var handleRing = new SKPaint { Color = new SKColor(10, 132, 255, 255), Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, IsAntialias = true };

            SKPoint[] corners =
            [
                new(rect.Left, rect.Top),
                new(rect.Right, rect.Top),
                new(rect.Left, rect.Bottom),
                new(rect.Right, rect.Bottom)
            ];

            foreach (SKPoint corner in corners)
            {
                canvas.DrawCircle(corner.X, corner.Y, handleRadius, handlePaint);
                canvas.DrawCircle(corner.X, corner.Y, handleRadius, handleRing);
            }

            string tag = $"X:{MathF.Round(view.Layout.X):0}  Y:{MathF.Round(view.Layout.Y):0}";
            using var tagFont = CreateFont(context.Theme.Typography.FontFamily, 11f, bold: true);
            float textWidth = tagFont.MeasureText(tag);
            float badgeW = textWidth + 12f;
            float badgeH = 18f;
            float badgeX = Math.Clamp(rect.Left, 4f, Math.Max(4f, context.LogicalWidth - badgeW - 4f));
            float badgeY = rect.Top >= badgeH + 6f ? rect.Top - badgeH - 4f : rect.Bottom + 4f;

            var badgeRect = new SKRect(badgeX, badgeY, badgeX + badgeW, badgeY + badgeH);
            using var badgeRRect = new SKRoundRect(badgeRect, 4f, 4f);
            using var badgeBg = new SKPaint { Color = new SKColor(10, 95, 210, 235), IsAntialias = true };
            using var badgeText = new SKPaint { Color = SKColors.White, IsAntialias = true };

            canvas.DrawRoundRect(badgeRRect, badgeBg);
            SKFontMetrics metrics = tagFont.Metrics;
            float baselineY = badgeRect.MidY - (metrics.Ascent + metrics.Descent) * 0.5f;
            canvas.DrawText(tag, badgeRect.MidX, baselineY, SKTextAlign.Center, tagFont, badgeText);
        }
    }

    private void DrawPanel(SKCanvas canvas, FormigaPanel panel, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(panel);
        float radius = panel.CornerRadius ?? style?.CornerRadius ?? theme.WindowCornerRadius;
        FormigaColor bg = panel.BackgroundColor ?? style?.BackgroundColor ?? theme.SurfaceColor;
        FormigaColor border = panel.BorderColor ?? style?.BorderColor ?? theme.SurfaceBorderColor;

        SKRect rect = ToSKRect(panel.Bounds);
        using var rrect = new SKRoundRect(rect, radius, radius);

        ShadowStyle? shadow = style?.Shadow ?? theme.ControlShadow;
        if (shadow is not null)
        {
            using var shadowPaint = new SKPaint
            {
                Color = shadow.Color.ToSKColor(),
                IsAntialias = true,
                ImageFilter = SKImageFilter.CreateDropShadowOnly(
                    shadow.OffsetX, shadow.OffsetY, shadow.BlurRadius * 0.5f, shadow.BlurRadius * 0.5f,
                    shadow.Color.ToSKColor())
            };
            canvas.DrawRoundRect(rrect, shadowPaint);
        }

        using (var fillPaint = new SKPaint { Color = bg.ToSKColor(), IsAntialias = true })
            canvas.DrawRoundRect(rrect, fillPaint);

        // Renderiza componentes filhos com recorte de viewport e deslocamento de scroll (Overflow X/Y)
        if (panel.Children.Count > 0)
        {
            canvas.Save();
            if (panel.ClipsContent)
            {
                RectF viewport = panel.GetViewportRect();
                SKRect clipRect = ToSKRect(viewport);
                if (radius > 0f && !panel.HasHorizontalScrollbar && !panel.HasVerticalScrollbar)
                {
                    using var clipRRect = new SKRoundRect(clipRect, radius, radius);
                    canvas.ClipRoundRect(clipRRect, SKClipOperation.Intersect, true);
                }
                else
                {
                    canvas.ClipRect(clipRect, SKClipOperation.Intersect, true);
                }
            }

            if (panel.ScrollX != 0f || panel.ScrollY != 0f)
                canvas.Translate(-panel.ScrollX, -panel.ScrollY);

            bool drawDevOverlays = context.DevModeEnabled && !(panel.OwnerPage?.IsDevToolWindow ?? false);
            foreach (FormigaView child in panel.Children)
            {
                if (!child.IsDisposed && child.IsVisible)
                {
                    DrawView(canvas, child, context);
                    if (drawDevOverlays)
                        DrawDevModeOverlay(canvas, child, context);
                }
            }

            canvas.Restore();
        }

        // Desenha barras de rolagem X e Y quando ativas
        if (panel.HasVerticalScrollbar || panel.HasHorizontalScrollbar)
        {
            DrawPanelScrollbars(canvas, panel, theme);
        }

        using (var borderPaint = new SKPaint
        {
            Color = border.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = style?.BorderWidth ?? 1f,
            IsAntialias = true
        })
            canvas.DrawRoundRect(rrect, borderPaint);
    }

    private void DrawButton(SKCanvas canvas, FormigaButton button, RenderContext context)
    {
        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(button);

        float radius = button.CornerRadius ?? style?.CornerRadius ?? theme.ControlCornerRadius;
        float pressOffset = button.PressProgress * 1.2f;

        RectF bounds = new(
            button.Bounds.X,
            button.Bounds.Y + pressOffset,
            button.Bounds.Width,
            button.Bounds.Height);

        SKRect skRect = ToSKRect(bounds);
        using var rrect = new SKRoundRect(skRect, radius, radius);

        // Cores base, hover e pressed interpoladas suavemente
        FormigaColor baseTop = button.BackgroundColor ?? style?.BackgroundColor ?? theme.ButtonBackgroundStart;
        FormigaColor baseBottom = button.BackgroundColor.HasValue
            ? Darken(button.BackgroundColor.Value, 0.14f)
            : style?.BackgroundGradientEnd ?? theme.ButtonBackgroundEnd;

        FormigaColor hoverTarget = button.HoverColor ?? style?.HoverBackgroundColor
            ?? (button.BackgroundColor.HasValue ? Lighten(button.BackgroundColor.Value, 0.12f) : theme.ButtonHoverColor);
        FormigaColor pressTarget = button.PressedColor ?? style?.PressedBackgroundColor
            ?? (button.BackgroundColor.HasValue ? Darken(button.BackgroundColor.Value, 0.22f) : theme.ButtonPressedColor);

        FormigaColor topColor = FormigaColor.Lerp(baseTop, hoverTarget, button.HoverProgress);
        FormigaColor bottomColor = FormigaColor.Lerp(baseBottom, hoverTarget, button.HoverProgress * 0.65f);

        topColor = FormigaColor.Lerp(topColor, pressTarget, button.PressProgress);
        bottomColor = FormigaColor.Lerp(bottomColor, pressTarget, button.PressProgress);

        if (!button.IsEnabled)
        {
            topColor = topColor.WithAlpha(120);
            bottomColor = bottomColor.WithAlpha(120);
        }

        // Sombra sutil sob o botão
        ShadowStyle shadow = style?.Shadow ?? theme.ControlShadow;
        float shadowScale = Math.Max(0.25f, 1f - button.PressProgress * 0.65f);
        using (var shadowPaint = new SKPaint
        {
            Color = shadow.Color.ToSKColor(),
            IsAntialias = true,
            ImageFilter = SKImageFilter.CreateDropShadowOnly(
                shadow.OffsetX,
                shadow.OffsetY * shadowScale,
                shadow.BlurRadius * 0.45f * shadowScale,
                shadow.BlurRadius * 0.45f * shadowScale,
                shadow.Color.ToSKColor())
        })
        {
            canvas.DrawRoundRect(rrect, shadowPaint);
        }

        // Preenchimento em gradiente
        using (var bgPaint = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(bounds.X, bounds.Y),
                new SKPoint(bounds.X, bounds.Bottom),
                new[] { topColor.ToSKColor(), bottomColor.ToSKColor() },
                SKShaderTileMode.Clamp)
        })
        {
            canvas.DrawRoundRect(rrect, bgPaint);
        }

        // Brilho vítreo superior (estilo Glass / clássico)
        bool glossy = style?.GlossyHighlight ?? theme.EnableGlossyHighlight;
        if (glossy)
        {
            canvas.Save();
            canvas.ClipRoundRect(rrect, SKClipOperation.Intersect, true);
            using var glossPaint = new SKPaint
            {
                IsAntialias = true,
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(bounds.X, bounds.Y),
                    new SKPoint(bounds.X, bounds.Y + bounds.Height * 0.52f),
                    new[] { new SKColor(255, 255, 255, 95), new SKColor(255, 255, 255, 14) },
                    SKShaderTileMode.Clamp)
            };
            canvas.DrawRect(new SKRect(bounds.X, bounds.Y, bounds.Right, bounds.Y + bounds.Height * 0.5f), glossPaint);
            canvas.Restore();
        }

        // Borda do botão
        FormigaColor borderColor = button.BorderColor ?? style?.BorderColor ?? theme.ButtonBorderColor;
        using (var borderPaint = new SKPaint
        {
            Color = borderColor.ToSKColor(),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = style?.BorderWidth ?? 1.1f,
            IsAntialias = true
        })
        {
            canvas.DrawRoundRect(rrect, borderPaint);
        }

        // Anel de foco acessível quando selecionado por teclado/mouse
        if (button.IsFocused)
        {
            FormigaColor focusColor = style?.FocusRingColor ?? theme.FocusRingColor;
            SKRect focusRect = new(bounds.X - 2.5f, bounds.Y - 2.5f, bounds.Right + 2.5f, bounds.Bottom + 2.5f);
            using var focusRRect = new SKRoundRect(focusRect, radius + 2f, radius + 2f);
            using var focusPaint = new SKPaint
            {
                Color = focusColor.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2.2f,
                IsAntialias = true
            };
            canvas.DrawRoundRect(focusRRect, focusPaint);
        }

        // Texto (+ ícone opcional) centralizado
        string label = string.IsNullOrWhiteSpace(button.Icon)
            ? button.Text
            : $"{button.Icon}  {button.Text}";

        float fontSize = button.FontSize ?? style?.FontSize ?? theme.Typography.BodyFontSize;
        string fontFamily = style?.FontFamily ?? theme.Typography.FontFamily;
        bool isBold = style?.FontBold ?? true;
        FormigaColor textColor = button.FontColor ?? style?.ForegroundColor ?? theme.ButtonTextColor;
        if (!button.IsEnabled)
            textColor = textColor.WithAlpha(150);

        using var font = CreateFont(fontFamily, fontSize, isBold);
        using var textPaint = new SKPaint
        {
            Color = textColor.ToSKColor(),
            IsAntialias = true
        };

        SKFontMetrics metrics = font.Metrics;
        float baselineY = bounds.CenterY - (metrics.Ascent + metrics.Descent) * 0.5f;
        canvas.DrawText(label, bounds.CenterX, baselineY, SKTextAlign.Center, font, textPaint);
    }

    private void DrawText(SKCanvas canvas, FormigaText text, RenderContext context)
    {
        if (string.IsNullOrEmpty(text.Text))
            return;

        FormigaTheme theme = context.Theme;
        ViewStyle? style = context.ThemeManager.GetViewStyle(text);

        float fontSize = text.FontSize ?? style?.FontSize ?? theme.Typography.BodyFontSize;
        string fontFamily = text.FontFamily ?? style?.FontFamily ?? theme.Typography.FontFamily;
        bool bold = text.Bold || (style?.FontBold ?? false);
        FormigaColor color = text.FontColor ?? style?.ForegroundColor ?? theme.TextColor;

        using var font = CreateFont(fontFamily, fontSize, bold);
        using var paint = new SKPaint
        {
            Color = color.ToSKColor(),
            IsAntialias = true
        };

        SKTextAlign align = text.TextAlignment switch
        {
            TextAlignment.Center => SKTextAlign.Center,
            TextAlignment.Right => SKTextAlign.Right,
            _ => SKTextAlign.Left
        };

        float x = text.TextAlignment switch
        {
            TextAlignment.Center => text.Bounds.CenterX,
            TextAlignment.Right => text.Bounds.Right,
            _ => text.Bounds.X
        };

        string[] lines = text.Text.Replace("\r\n", "\n").Split('\n');
        SKFontMetrics metrics = font.Metrics;
        float lineHeight = (metrics.Descent - metrics.Ascent) * 1.25f;
        float totalHeight = lineHeight * lines.Length;
        float startY = text.Bounds.CenterY - (totalHeight * 0.5f) - metrics.Ascent;

        for (int i = 0; i < lines.Length; i++)
        {
            canvas.DrawText(lines[i], x, startY + (i * lineHeight), align, font, paint);
        }
    }

    private SKFont CreateFont(string family, float size, bool bold)
    {
        var key = (family, bold);
        if (!_typefaceCache.TryGetValue(key, out SKTypeface? typeface))
        {
            SKFontStyle fontStyle = bold ? SKFontStyle.Bold : SKFontStyle.Normal;
            typeface = SKTypeface.FromFamilyName(family, fontStyle) ?? SKTypeface.Default;
            _typefaceCache[key] = typeface;
        }

        return new SKFont(typeface, size)
        {
            Edging = SKFontEdging.SubpixelAntialias,
            Subpixel = true
        };
    }

    private static SKRect ToSKRect(RectF rect) =>
        new(rect.X, rect.Y, rect.Right, rect.Bottom);

    private static FormigaColor Darken(FormigaColor c, float amount) =>
        new(
            (byte)Math.Clamp(c.R * (1f - amount), 0, 255),
            (byte)Math.Clamp(c.G * (1f - amount), 0, 255),
            (byte)Math.Clamp(c.B * (1f - amount), 0, 255),
            c.A);

    private static FormigaColor Lighten(FormigaColor c, float amount) =>
        new(
            (byte)Math.Clamp(c.R + (255 - c.R) * amount, 0, 255),
            (byte)Math.Clamp(c.G + (255 - c.G) * amount, 0, 255),
            (byte)Math.Clamp(c.B + (255 - c.B) * amount, 0, 255),
            c.A);

    public void Dispose()
    {
        foreach (SKTypeface tf in _typefaceCache.Values)
            tf.Dispose();
        _typefaceCache.Clear();
    }
}
