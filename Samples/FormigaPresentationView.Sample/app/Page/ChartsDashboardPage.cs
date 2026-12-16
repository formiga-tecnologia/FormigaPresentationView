using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Painel interativo de gráficos (<c>ChartsDashboardPage</c>) alimentado por lista tipada,
/// exibindo simultaneamente gráficos de <b>Barras</b>, <b>Pizza</b>, <b>Linhas</b> e <b>Dispersão</b>
/// conectados ao componente <see cref="FormigaChartFilter"/> em tempo real e com clique interativo
/// em cada barra, fatia ou ponto.
/// </summary>
public static class ChartsDashboardPage
{
    private sealed record MetricRecord(string Label, float Value, float X, string Category, string Series);

    public static FormigaPage Create(FormigaAPI api, FormigaPage? parentPage = null, bool outside = false)
    {
        FormigaPage page = api.CreatePage(new PageOptions
        {
            Title = "Formiga Gráficos Interativos — Barras, Pizza, Linhas, Dispersão e Filtro",
            Width = outside ? 1120 : 960,
            Height = outside ? 700 : 620,
            DisplayMode = WindowDisplayMode.Normal,
            Outside = outside,
            Resize = true,
            Parent = parentPage
        });

        // Fonte de dados baseada em lista C# (preenche eixos X, Y, categoria e série)
        List<MetricRecord> dataset =
        [
            new("Jan", 42f, 1f, "Vendas", "Receita"),
            new("Fev", 68f, 2f, "Vendas", "Receita"),
            new("Mar", 55f, 3f, "Marketing", "Receita"),
            new("Abr", 90f, 4f, "Vendas", "Receita"),
            new("Mai", 74f, 5f, "Marketing", "Receita"),
            new("Jun", 62f, 6f, "Operações", "Receita"),
            new("Jul", 110f, 7f, "TI", "Receita"),
            new("Ago", 84f, 8f, "Operações", "Receita")
        ];

        // Barra de Status no rodapé
        FormigaPanel statusBar = api.CreatePanel(page, new PanelOptions
        {
            Height = 30f,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Bottom,
            CornerRadius = 0f,
            Padding = new Thickness(12f, 4f)
        });

        FormigaText statusText = new(new TextOptions
        {
            Text = "Clique em qualquer barra, fatia ou ponto do gráfico, ou use o componente de Filtro acima!",
            Height = 22f,
            FontSize = 12f,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center
        });
        api.AddToPanel(statusBar, statusText);

        FormigaChartFilter? filter = null;

        void HandleElementClick(ChartElementEventArgs e)
        {
            string pctInfo = e.ChartType == ChartType.Pie ? $" ({e.Percentage:0.0}%)" : string.Empty;
            string msg = $"[{e.ChartType}] {e.Point.Label} | Categoria: {e.Point.Category} | Valor: {e.Point.Value:0.#}{pctInfo}";
            statusText.Text = msg;
            api.ShowToast(page, msg, ToastType.Info, durationSeconds: 2.6f, title: "Elemento selecionado");
        }

        // 1. Componente de Filtro interativo no topo (controla todos os 4 gráficos simultaneamente)
        filter = api.CreateChartFilter(page, new ChartFilterOptions
        {
            Title = "Filtrar dados:",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(12f, 38f, 12f, 0f),
            Height = 44f,
            ShowMinValueControl = true,
            MinValueStep = 20f,
            ShowResetButton = true,
            OnFilterChanged = state =>
            {
                string cats = state.SelectedCategories.Count == 0
                    ? "Todas"
                    : string.Join(", ", state.SelectedCategories);
                string minTxt = state.MinValue.HasValue ? $" | Mín Y: {state.MinValue.Value:0}" : string.Empty;
                statusText.Text = $"Filtro aplicado → Categorias: {cats}{minTxt} ({state.TotalMatchingPoints / 4} itens ativos)";
            }
        });

        // 2. Grade 2×2 responsiva contendo os 4 tipos de gráfico vinculados ao mesmo filtro
        FormigaPanel grid = api.CreatePanel(page, new PanelOptions
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(12f, 90f, 12f, 36f),
            Padding = new Thickness(0f),
            CornerRadius = 0f,
            BackgroundColor = FormigaColor.Transparent,
            BorderColor = FormigaColor.Transparent
        });

        FormigaChart barChart = api.CreateChart(page, new ChartOptions
        {
            Title = "Gráfico de Barras",
            XAxisLabel = "Meses",
            YAxisLabel = "Unidades",
            ChartType = ChartType.Bar,
            OnElementClick = HandleElementClick
        }, grid);
        barChart.SetDataSource(dataset, d => d.Label, d => d.Value, d => d.Category, d => d.X, d => d.Series);
        SetGridSlot(barChart, 0f, 0f, 0.492f, 0.488f);

        FormigaChart pieChart = api.CreateChart(page, new ChartOptions
        {
            Title = "Gráfico de Pizza",
            ChartType = ChartType.Pie,
            OnElementClick = HandleElementClick
        }, grid);
        pieChart.SetDataSource(dataset, d => d.Label, d => d.Value, d => d.Category, d => d.X, d => d.Series);
        SetGridSlot(pieChart, 0.508f, 0f, 0.492f, 0.488f);

        FormigaChart lineChart = api.CreateChart(page, new ChartOptions
        {
            Title = "Gráfico de Linhas",
            XAxisLabel = "Evolução Mensal",
            YAxisLabel = "Valor",
            ChartType = ChartType.Line,
            OnElementClick = HandleElementClick
        }, grid);
        lineChart.SetDataSource(dataset, d => d.Label, d => d.Value, d => d.Category, d => d.X, d => d.Series);
        SetGridSlot(lineChart, 0f, 0.512f, 0.492f, 0.488f);

        FormigaChart scatterChart = api.CreateChart(page, new ChartOptions
        {
            Title = "Gráfico de Dispersão",
            XAxisLabel = "Índice (X)",
            YAxisLabel = "Valor (Y)",
            ChartType = ChartType.Scatter,
            OnElementClick = HandleElementClick
        }, grid);
        scatterChart.SetDataSource(dataset, d => d.Label, d => d.Value, d => d.Category, d => d.X, d => d.Series);
        SetGridSlot(scatterChart, 0.508f, 0.512f, 0.492f, 0.488f);

        // Vincula os 4 gráficos ao componente de filtro
        filter.AttachChart(barChart);
        filter.AttachChart(pieChart);
        filter.AttachChart(lineChart);
        filter.AttachChart(scatterChart);

        // Barra de Menu Superior
        api.CreateMenuBar(page, new MenuBarOptions
        {
            Y = 0f,
            Height = 30f,
            Items =
            [
                new MenuBarItem
                {
                    Text = "Filtros Rápidos",
                    Options =
                    [
                        new MenuOption { Text = "Mostrar Todos", Icon = "reset", OnClick = () => filter.Reset() },
                        new MenuOption { Text = "Somente Vendas", Icon = "controls", OnClick = () => filter.SelectOnlyCategory("Vendas") },
                        new MenuOption { Text = "Somente Marketing", Icon = "controls", OnClick = () => filter.SelectOnlyCategory("Marketing") },
                        new MenuOption { Text = "Valores ≥ 70", Icon = "check", OnClick = () => filter.MinValue = 70f },
                        MenuOption.Separator(),
                        new MenuOption { Text = "Fechar", Icon = "trash", OnClick = () => api.DeletePage(page) }
                    ]
                },
                new MenuBarItem
                {
                    Text = "Tema",
                    Options =
                    [
                        new MenuOption { Text = "Light", Icon = "theme", OnClick = () => api.ThemeApp(ThemePreset.Light) },
                        new MenuOption { Text = "Glass", Icon = "theme", OnClick = () => api.ThemeApp(ThemePreset.Glass) },
                        new MenuOption { Text = "Dark", Icon = "theme", OnClick = () => api.ThemeApp(ThemePreset.Dark) }
                    ]
                }
            ]
        });

        api.Application.WindowManager.RecalculateLayout(page);
        return page;
    }

    private static void SetGridSlot(FormigaView view, float xPct, float yPct, float wPct, float hPct)
    {
        view.Layout.X = 0f;
        view.Layout.Y = 0f;
        view.Layout.XPercent = xPct;
        view.Layout.YPercent = yPct;
        view.Layout.WidthPercent = wPct;
        view.Layout.HeightPercent = hPct;
    }
}
