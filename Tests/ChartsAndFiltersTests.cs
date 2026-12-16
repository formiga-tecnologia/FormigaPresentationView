using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Page;
using SkiaSharp;
using Xunit;

namespace FormigaPresentationView.Tests;

public sealed class ChartsAndFiltersTests
{
    private sealed record SaleRow(string Month, float Amount, float X, string Department);

    private static List<SaleRow> CreateSampleList() =>
    [
        new("Jan", 30f, 1f, "Vendas"),
        new("Fev", 60f, 2f, "Vendas"),
        new("Mar", 45f, 3f, "Marketing"),
        new("Abr", 90f, 4f, "TI"),
        new("Mai", 75f, 5f, "Marketing")
    ];

    [Theory]
    [InlineData(ChartType.Bar)]
    [InlineData(ChartType.Pie)]
    [InlineData(ChartType.Line)]
    [InlineData(ChartType.Scatter)]
    public void FormigaChart_PopulatesFromList_RendersAllFourTypes_AndRespondsToElementClick(ChartType chartType)
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("ChartTest", 720, 480);

        ChartElementEventArgs? clicked = null;
        FormigaChart chart = api.CreateChart(page, new ChartOptions
        {
            Title = $"Teste {chartType}",
            XAxisLabel = "Eixo X",
            YAxisLabel = "Eixo Y",
            ChartType = chartType,
            X = 20,
            Y = 20,
            Width = 640,
            Height = 380,
            OnElementClick = e => clicked = e
        });

        chart.SetDataSource(
            CreateSampleList(),
            r => r.Month,
            r => r.Amount,
            r => r.Department,
            r => r.X);

        Assert.Equal(5, chart.SourceData.Count);
        Assert.Equal(5, chart.FilteredData.Count);

        RenderPage(api, page);

        Assert.Equal(5, chart.HitRegions.Count);

        // Clica no segundo elemento renderizado (Fev / 60)
        ChartElementHitRegion target = chart.HitRegions[1];
        float clickX = target.IsPieSlice
            ? target.Center.X + MathF.Cos((target.PieStartAngleDeg + target.PieSweepAngleDeg * 0.5f) * MathF.PI / 180f) * (target.PieOuterRadius * 0.5f)
            : target.Center.X;
        float clickY = target.IsPieSlice
            ? target.Center.Y + MathF.Sin((target.PieStartAngleDeg + target.PieSweepAngleDeg * 0.5f) * MathF.PI / 180f) * (target.PieOuterRadius * 0.5f)
            : target.Center.Y;

        api.Application.InputManager.HandlePointerDown(page, clickX, clickY);
        api.Application.InputManager.HandlePointerUp(page, clickX, clickY);

        Assert.NotNull(clicked);
        Assert.Equal("Fev", clicked!.Point.Label);
        Assert.Equal(60f, clicked.Point.Value, 1);
        Assert.Equal(chartType, clicked.ChartType);
        Assert.Equal(1, chart.SelectedIndex);
    }

    [Fact]
    public void FormigaChartFilter_InteractivelyFiltersAttachedCharts_ByCategoryMinValueAndReset()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("FilterTest", 800, 540);

        FormigaChart bar = api.CreateChart(page, new ChartOptions
        {
            ChartType = ChartType.Bar,
            X = 20,
            Y = 80,
            Width = 360,
            Height = 320
        });
        bar.SetDataSource(CreateSampleList(), r => r.Month, r => r.Amount, r => r.Department, r => r.X);

        FormigaChart pie = api.CreateChart(page, new ChartOptions
        {
            ChartType = ChartType.Pie,
            X = 400,
            Y = 80,
            Width = 360,
            Height = 320
        });
        pie.SetDataSource(CreateSampleList(), r => r.Month, r => r.Amount, r => r.Department, r => r.X);

        int filterEvents = 0;
        FormigaChartFilter filter = api.CreateChartFilter(page, new ChartFilterOptions
        {
            Title = "Filtro:",
            X = 20,
            Y = 20,
            Width = 740,
            Height = 46,
            TargetCharts = [bar, pie],
            MinValueStep = 25f,
            OnFilterChanged = _ => filterEvents++
        });

        Assert.Equal(["Vendas", "Marketing", "TI"], filter.Categories);
        RenderPage(api, page);

        // Clica no chip "Marketing" -> apenas 2 itens (Mar=45, Mai=75) ficam em ambos os gráficos
        ChartFilterChipRect mktChip = filter.ChipRects.First(c => c.Key == "Marketing");
        api.Application.InputManager.HandlePointerDown(page, mktChip.Bounds.CenterX, mktChip.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, mktChip.Bounds.CenterX, mktChip.Bounds.CenterY);

        Assert.Equal(2, bar.FilteredData.Count);
        Assert.Equal(2, pie.FilteredData.Count);
        Assert.All(bar.FilteredData, p => Assert.Equal("Marketing", p.Category));
        Assert.True(filterEvents >= 1);

        // Aumenta valor mínimo para 50 (clica 2x no botão + de MinValueStep=25 -> MinValue=50) -> resta apenas Mai=75
        ChartFilterChipRect minUp = filter.ChipRects.First(c => c.IsMinStepUp);
        api.Application.InputManager.HandlePointerDown(page, minUp.Bounds.CenterX, minUp.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, minUp.Bounds.CenterX, minUp.Bounds.CenterY);
        api.Application.InputManager.HandlePointerDown(page, minUp.Bounds.CenterX, minUp.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, minUp.Bounds.CenterX, minUp.Bounds.CenterY);

        Assert.Equal(50f, filter.MinValue);
        Assert.Single(bar.FilteredData);
        Assert.Equal("Mai", bar.FilteredData[0].Label);

        // Clica no botão "Limpar" -> restaura todos os 5 pontos
        ChartFilterChipRect resetBtn = filter.ChipRects.First(c => c.IsResetButton);
        api.Application.InputManager.HandlePointerDown(page, resetBtn.Bounds.CenterX, resetBtn.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, resetBtn.Bounds.CenterX, resetBtn.Bounds.CenterY);

        Assert.False(filter.HasActiveFilter);
        Assert.Equal(5, bar.FilteredData.Count);
        Assert.Equal(5, pie.FilteredData.Count);
    }

    [Fact]
    public void FormigaChart_CanBindDirectlyFromFormigaList()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("ListToChart", 640, 420);

        FormigaList list = api.CreateList(page, new ListOptions
        {
            Items =
            [
                new ListItem("Produto A", badge: "Cat1", tag: 100f),
                new ListItem("Produto B", badge: "Cat2", tag: 250f)
            ]
        });

        FormigaChart chart = api.CreateChart(page, new ChartOptions { ChartType = ChartType.Bar });
        chart.BindFromList(list, item => item.Tag is float f ? f : 0f);

        Assert.Equal(2, chart.FilteredData.Count);
        Assert.Equal("Produto B", chart.FilteredData[1].Label);
        Assert.Equal(250f, chart.FilteredData[1].Value, 1);
        Assert.Equal("Cat2", chart.FilteredData[1].Category);
    }

    [Theory]
    [InlineData(ThemePreset.Light)]
    [InlineData(ThemePreset.Dark)]
    [InlineData(ThemePreset.Glass)]
    public void ChartsDashboardPage_RendersAllFourChartsAndFilterAcrossAllThemes(ThemePreset preset)
    {
        using var api = new FormigaAPI();
        api.ThemeApp(preset);

        FormigaPage host = api.CreatePage("Host", 1120, 700);
        FormigaPage dashboard = ChartsDashboardPage.Create(api, host, outside: false);
        api.Application.AnimationEngine.Update(1.0f, api.Application.WindowManager.OpenPages, 0.2f);

        List<FormigaChart> charts = dashboard.EnumerateAllViews().OfType<FormigaChart>().ToList();
        Assert.Equal(4, charts.Count);
        Assert.Contains(charts, c => c.ChartType == ChartType.Bar);
        Assert.Contains(charts, c => c.ChartType == ChartType.Pie);
        Assert.Contains(charts, c => c.ChartType == ChartType.Line);
        Assert.Contains(charts, c => c.ChartType == ChartType.Scatter);
        Assert.Contains(dashboard.EnumerateAllViews(), v => v is FormigaChartFilter);

        byte centerAlpha = RenderPage(api, host);
        Assert.True(centerAlpha > 0);
    }

    private static byte RenderPage(FormigaAPI api, FormigaPage page)
    {
        var info = new SKImageInfo(page.Width, page.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        api.Application.Renderer.RenderRootPage(page, new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            DpiScale = 1f,
            LogicalWidth = page.Width,
            LogicalHeight = page.Height
        });
        using SKPixmap pixmap = surface.PeekPixels();
        return pixmap.GetPixelColor(page.Width / 2, page.Height / 2).Alpha;
    }
}
