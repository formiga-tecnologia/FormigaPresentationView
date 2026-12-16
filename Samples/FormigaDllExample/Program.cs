using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

// Exemplo prático consumindo diretamente a DLL FormigaPresentationView.dll (v1.2.0)
// com SplashScreen de inicialização, ProgressBar (Automática e Percentual), DateTimePicker,
// Toast temporizado com fade-out em opacidade, WebBrowser embarcado e TreeView multinível.
FormigaAPI.Run(api =>
{
    // 1. Tela de Inicialização (SplashScreen) automática antes da janela principal
    api.ShowSplashScreen(new SplashScreenOptions
    {
        Title = "FormigaDllExample",
        Subtitle = "Iniciando demonstração via FormigaPresentationView.dll",
        VersionText = "v1.3.0",
        StatusText = "Carregando gráficos e componentes...",
        DurationSeconds = 1.6f,
        AutoAdvance = true,
        AutoCloseOnComplete = true
    });

    FormigaPage mainPage = api.CreatePage(new PageOptions
    {
        Title = "FormigaDllExample v1.3 — Demonstração via FormigaPresentationView.dll",
        Width = 1080,
        Height = 660,
        Resizable = true
    });

    FormigaText statusText = api.CreateText(mainPage, new TextOptions
    {
        Text = FormigaAPI.IsStandaloneBundle
            ? "Modo ativo: DLL Standalone v1.3 | Tema: Light"
            : "Modo ativo: Biblioteca modular v1.3 | Tema: Light",
        X = 16f,
        Y = 0f,
        Height = 28f,
        FontSize = 12.5f,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Bottom,
        Margin = new Thickness(12f, 0f, 12f, 4f)
    });

    FormigaTabGroup? tabGroup = null;
    FormigaSideBar? sideBar = null;

    FormigaPanel mainArea = api.CreatePanel(mainPage, new PanelOptions
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        Margin = new Thickness(232f, 12f, 12f, 36f),
        Padding = new Thickness(12f),
        CornerRadius = 10f
    });

    void SyncMainAreaMargins()
    {
        if (sideBar is null) return;
        float sbW = sideBar.EffectiveWidth + 12f;
        mainArea.Layout.Margin = sideBar.DockMode switch
        {
            SideBarDockMode.Left => new Thickness(sbW, 12f, 12f, 36f),
            SideBarDockMode.Right => new Thickness(12f, 12f, sbW, 36f),
            _ => new Thickness(12f, 12f, 12f, 36f)
        };
        api.Application.WindowManager.RecalculateLayout(mainPage);
    }

    // Guias principais (Horizontal ou Vertical)
    var tabGraficos = new TabPageItem("Gráficos & Filtro", icon: "controls", badge: "4x");
    var tabControles = new TabPageItem("Progresso, Data & Toast", icon: "calendar");
    var tabWeb = new TabPageItem("WebBrowser", icon: "open", badge: "Web");
    var tabTree = new TabPageItem("TreeView & Tabela", icon: "list");

    tabGroup = api.CreateTabGroup(mainPage, new TabGroupOptions
    {
        Orientation = TabOrientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        Margin = new Thickness(0f, 40f, 0f, 0f),
        Tabs = [tabGraficos, tabControles, tabWeb, tabTree],
        OnTabChanged = (tab, idx) => statusText.Text = $"Guia ativa: {tab.Title} (#{idx + 1})"
    }, mainArea);

    // ============================================================
    // GUIA 0: Gráficos Interativos (Barras, Pizza, Linhas, Dispersão) + Filtro
    // ============================================================
    var dadosLista = new List<(string Mes, float Valor, float X, string Area)>
    {
        ("Jan", 45f, 1f, "Vendas"),
        ("Fev", 72f, 2f, "Vendas"),
        ("Mar", 58f, 3f, "Marketing"),
        ("Abr", 95f, 4f, "Vendas"),
        ("Mai", 64f, 5f, "Marketing"),
        ("Jun", 88f, 6f, "TI"),
        ("Jul", 52f, 7f, "Operações")
    };

    var chart = new FormigaChart(new ChartOptions
    {
        Title = "Desempenho por Área (Clique em qualquer elemento)",
        XAxisLabel = "Período",
        YAxisLabel = "Resultado",
        ChartType = ChartType.Bar,
        X = 0f,
        Y = 92f,
        Width = 740f,
        Height = 360f,
        OnElementClick = e =>
        {
            string info = $"Elemento clicado: {e.Point.Label} ({e.Point.Category}) = {e.Point.Value:0.#}";
            statusText.Text = info;
            api.ShowToast(mainPage, info, ToastType.Info, 2.5f, $"Gráfico ({e.ChartType})");
        }
    });
    chart.SetDataSource(dadosLista, d => d.Mes, d => d.Valor, d => d.Area, d => d.X);

    var chartFilter = new FormigaChartFilter(new ChartFilterOptions
    {
        Title = "Filtro:",
        X = 0f,
        Y = 0f,
        Width = 740f,
        Height = 42f,
        TargetCharts = [chart],
        MinValueStep = 20f,
        OnFilterChanged = st => statusText.Text = $"Filtro ativo: {st.TotalMatchingPoints}/{st.TotalSourcePoints} registros exibidos."
    });

    api.AddToTab(tabGroup, tabGraficos, chartFilter);
    api.AddToTab(tabGroup, tabGraficos, chart);

    api.AddToTab(tabGroup, tabGraficos, new FormigaButton(new ButtonOptions
    {
        Text = "Barras",
        X = 0f,
        Y = 50f,
        Width = 100f,
        Height = 32f,
        OnClick = () => { chart.ChartType = ChartType.Bar; statusText.Text = "Tipo: Gráfico de Barras"; }
    }));

    api.AddToTab(tabGroup, tabGraficos, new FormigaButton(new ButtonOptions
    {
        Text = "Pizza",
        X = 108f,
        Y = 50f,
        Width = 100f,
        Height = 32f,
        OnClick = () => { chart.ChartType = ChartType.Pie; statusText.Text = "Tipo: Gráfico de Pizza"; }
    }));

    api.AddToTab(tabGroup, tabGraficos, new FormigaButton(new ButtonOptions
    {
        Text = "Linhas",
        X = 216f,
        Y = 50f,
        Width = 100f,
        Height = 32f,
        OnClick = () => { chart.ChartType = ChartType.Line; statusText.Text = "Tipo: Gráfico de Linhas"; }
    }));

    api.AddToTab(tabGroup, tabGraficos, new FormigaButton(new ButtonOptions
    {
        Text = "Dispersão",
        X = 324f,
        Y = 50f,
        Width = 112f,
        Height = 32f,
        OnClick = () => { chart.ChartType = ChartType.Scatter; statusText.Text = "Tipo: Gráfico de Dispersão"; }
    }));

    // Barra superior de atalhos rápidos
    api.AddToPanel(mainArea, new FormigaButton(new ButtonOptions
    {
        Text = "Guias H/V",
        X = 0f,
        Y = 0f,
        Width = 96f,
        Height = 32f,
        OnClick = () =>
        {
            tabGroup.Orientation = tabGroup.Orientation == TabOrientation.Horizontal
                ? TabOrientation.Vertical
                : TabOrientation.Horizontal;
            statusText.Text = $"Orientação das Guias: {tabGroup.Orientation}";
        }
    }));

    api.AddToPanel(mainArea, new FormigaButton(new ButtonOptions
    {
        Text = "Light",
        X = 104f,
        Y = 0f,
        Width = 68f,
        Height = 32f,
        OnClick = () => { api.ThemeApp(ThemePreset.Light); statusText.Text = "Tema ativo: Light"; }
    }));

    api.AddToPanel(mainArea, new FormigaButton(new ButtonOptions
    {
        Text = "Dark",
        X = 178f,
        Y = 0f,
        Width = 68f,
        Height = 32f,
        OnClick = () => { api.ThemeApp(ThemePreset.Dark); statusText.Text = "Tema ativo: Dark"; }
    }));

    api.AddToPanel(mainArea, new FormigaButton(new ButtonOptions
    {
        Text = "Glass",
        X = 252f,
        Y = 0f,
        Width = 68f,
        Height = 32f,
        OnClick = () => { api.ThemeApp(ThemePreset.Glass); statusText.Text = "Tema ativo: Glass"; }
    }));

    api.AddToPanel(mainArea, new FormigaButton(new ButtonOptions
    {
        Text = "Exibir Toast",
        X = 330f,
        Y = 0f,
        Width = 114f,
        Height = 32f,
        OnClick = () => api.ShowToast(mainPage, "Notificação exibida por 3s com desaparecimento suave!", ToastType.Success, durationSeconds: 3.0f)
    }));

    // ============================================================
    // GUIA 1: Barra de Progresso (Percentual + Automática), DateTimePicker e Toast
    // ============================================================
    api.AddToTab(tabGroup, tabControles, new FormigaText(new TextOptions
    {
        Text = "Barra de Progresso por Percentual (0% → 100%):",
        X = 0f,
        Y = 4f,
        Width = 420f,
        Height = 24f,
        FontSize = 13.5f,
        Bold = true
    }));

    var manualProgress = new FormigaProgressBar(new ProgressBarOptions
    {
        Mode = ProgressBarMode.Determinate,
        Value = 35f,
        X = 0f,
        Y = 32f,
        Width = 420f,
        Height = 26f,
        Label = "Importação",
        ShowPercentage = true,
        OnCompleted = () => api.ShowToast(mainPage, "Barra por percentual atingiu 100%!", ToastType.Success, 3.0f, "Concluído")
    });
    api.AddToTab(tabGroup, tabControles, manualProgress);

    api.AddToTab(tabGroup, tabControles, new FormigaButton(new ButtonOptions
    {
        Text = "+20%",
        X = 432f,
        Y = 30f,
        Width = 72f,
        Height = 30f,
        OnClick = () => manualProgress.Increment(20f)
    }));

    api.AddToTab(tabGroup, tabControles, new FormigaButton(new ButtonOptions
    {
        Text = "Zerar",
        X = 510f,
        Y = 30f,
        Width = 72f,
        Height = 30f,
        OnClick = () => manualProgress.Reset()
    }));

    api.AddToTab(tabGroup, tabControles, new FormigaText(new TextOptions
    {
        Text = "Barra de Progresso Automática (sobe sozinha até 100%):",
        X = 0f,
        Y = 74f,
        Width = 420f,
        Height = 24f,
        FontSize = 13.5f,
        Bold = true
    }));

    var autoProgress = new FormigaProgressBar(new ProgressBarOptions
    {
        Mode = ProgressBarMode.Automatic,
        AutoDurationSeconds = 4.0f,
        AutoLoop = true,
        AutoStart = true,
        ShowStripes = true,
        X = 0f,
        Y = 102f,
        Width = 420f,
        Height = 26f,
        Label = "Sincronizando",
        FillColor = FormigaColor.FromHex("#10B981")
    });
    api.AddToTab(tabGroup, tabControles, autoProgress);

    api.AddToTab(tabGroup, tabControles, new FormigaText(new TextOptions
    {
        Text = "DateTimePicker (Data e Hora):",
        X = 0f,
        Y = 148f,
        Width = 260f,
        Height = 24f,
        FontSize = 13.5f,
        Bold = true
    }));

    var dtPicker = new FormigaDateTimePicker(new DateTimePickerOptions
    {
        Mode = DateTimePickerMode.DateTime,
        Value = DateTime.Now,
        X = 0f,
        Y = 176f,
        Width = 240f,
        Height = 36f,
        OnValueChanged = dt => statusText.Text = $"Data/Hora selecionada: {dt:dd/MM/yyyy HH:mm}"
    });
    api.AddToTab(tabGroup, tabControles, dtPicker);

    api.AddToTab(tabGroup, tabControles, new FormigaButton(new ButtonOptions
    {
        Text = "Toast Aviso (2.5s)",
        X = 256f,
        Y = 176f,
        Width = 156f,
        Height = 36f,
        OnClick = () => api.ShowToast(mainPage, "Esta notificação desaparece suavemente em opacidade.", ToastType.Warning, 2.5f, "Aviso")
    }));

    // ============================================================
    // GUIA 2: WebBrowser embarcado (tamanho e posição customizáveis)
    // ============================================================
    var webBrowser = new FormigaWebBrowser(new WebBrowserOptions
    {
        X = 0f,
        Y = 38f,
        Width = 740f,
        Height = 420f,
        HtmlContent = """
            <html>
              <head><title>Portal Formiga WebBrowser</title></head>
              <body>
                <h1>WebBrowser rodando dentro da DLL!</h1>
                <p>Você pode posicionar este componente em qualquer coordenada (X, Y) e definir o tamanho exato (Width, Height) dentro da sua aplicação.</p>
                <h2>Recursos disponíveis</h2>
                <li>Navegação HTTP / HTTPS pela barra de endereço superior</li>
                <li>Botões Voltar, Avançar, Recarregar e abrir no navegador externo</li>
                <li>Links clicáveis e rolagem vertical integrada</li>
                <hr/>
                <a href="https://example.com">Navegar para https://example.com</a>
              </body>
            </html>
            """,
        OnNavigated = url => statusText.Text = $"WebBrowser navegou para: {url}"
    });
    api.AddToTab(tabGroup, tabWeb, webBrowser);

    api.AddToTab(tabGroup, tabWeb, new FormigaButton(new ButtonOptions
    {
        Text = "Compacto (500×280)",
        X = 0f,
        Y = 0f,
        Width = 152f,
        Height = 30f,
        OnClick = () =>
        {
            webBrowser.Layout.Width = 500f;
            webBrowser.Layout.Height = 280f;
            api.Application.WindowManager.RecalculateLayout(mainPage);
            statusText.Text = "WebBrowser redimensionado para 500×280.";
        }
    }));

    api.AddToTab(tabGroup, tabWeb, new FormigaButton(new ButtonOptions
    {
        Text = "Amplo (740×420)",
        X = 160f,
        Y = 0f,
        Width = 140f,
        Height = 30f,
        OnClick = () =>
        {
            webBrowser.Layout.Width = 740f;
            webBrowser.Layout.Height = 420f;
            api.Application.WindowManager.RecalculateLayout(mainPage);
            statusText.Text = "WebBrowser redimensionado para 740×420.";
        }
    }));

    // ============================================================
    // GUIA 3: TreeView multinível + Visão de Tabela
    // ============================================================
    var rootSol = new TreeNode("FormigaPresentationView", "open", isExpanded: true, badge: "v1.2");
    var apiNode = rootSol.AddChild("APIFormiga", "open", isExpanded: true);
    var compNode = apiNode.AddChild("Components", "open", isExpanded: true);
    compNode.AddChild("FormigaProgressBar.cs", "file");
    compNode.AddChild("FormigaSplashScreen.cs", "file");
    compNode.AddChild("FormigaDateTimePicker.cs", "file");
    compNode.AddChild("FormigaToast.cs", "file");
    compNode.AddChild("FormigaWebBrowser.cs", "file");
    compNode.AddChild("FormigaTreeView.cs", "file");
    var samplesNode = rootSol.AddChild("Samples", "open", isExpanded: false);
    samplesNode.AddChild("FormigaDllExample", "controls");
    samplesNode.AddChild("FormigaPresentationView.Sample", "controls");

    var tree = new FormigaTreeView(new TreeViewOptions
    {
        Title = "TreeView (Clique para encolher/revelar)",
        X = 0f,
        Y = 0f,
        Width = 310f,
        Height = 430f,
        Nodes = [rootSol],
        OnNodeSelected = n => statusText.Text = $"TreeView → Nó: {n.Text}"
    });
    api.AddToTab(tabGroup, tabTree, tree);

    var table = new FormigaTableView(new TableViewOptions
    {
        X = 324f,
        Y = 0f,
        Width = 420f,
        Height = 430f,
        HeaderFillColor = FormigaColor.FromHex("#1E3A5F"),
        HeaderTextColor = FormigaColor.White,
        RowFillColor = FormigaColor.White,
        AlternateRowFillColor = FormigaColor.FromHex("#F0F6FF"),
        HorizontalLineColor = FormigaColor.FromHex("#93C5FD"),
        VerticalLineColor = FormigaColor.FromHex("#CBD5E1"),
        Columns =
        [
            new TableColumn("Componente", 170f),
            new TableColumn("Versão", 80f, TextAlignment.Center),
            new TableColumn("Status", 120f, TextAlignment.Center)
        ],
        Rows =
        [
            new TableRow("ProgressBar", "1.2", "Ativo"),
            new TableRow("SplashScreen", "1.2", "Ativo"),
            new TableRow("DateTimePicker", "1.2", "Ativo"),
            new TableRow("Toast", "1.2", "Ativo"),
            new TableRow("WebBrowser", "1.2", "Ativo"),
            new TableRow("TreeView", "1.2", "Ativo")
        ]
    });
    api.AddToTab(tabGroup, tabTree, table);

    // Barra Lateral (Esquerda / Direita / Flutuante)
    sideBar = api.CreateSideBar(mainPage, new SideBarOptions
    {
        Title = "Menu v1.3",
        DockMode = SideBarDockMode.Left,
        Width = 220f,
        BottomOffset = 32f,
        SelectedIndex = 0,
        Items =
        [
            new SideBarItem("Gráficos & Filtro", "controls", () => tabGroup.SelectTab(0), "4x"),
            new SideBarItem("Progresso & Toast", "calendar", () => tabGroup.SelectTab(1)),
            new SideBarItem("WebBrowser", "open", () => tabGroup.SelectTab(2)),
            new SideBarItem("TreeView & Tabela", "list", () => tabGroup.SelectTab(3)),
            SideBarItem.Separator(),
            new SideBarItem("Fixar Esquerda", "sidebar", () => sideBar!.DockMode = SideBarDockMode.Left),
            new SideBarItem("Modo Flutuante", "open", () => sideBar!.DockMode = SideBarDockMode.Floating),
            new SideBarItem("Fixar Direita", "sidebar", () => sideBar!.DockMode = SideBarDockMode.Right)
        ],
        OnDockModeChanged = mode =>
        {
            SyncMainAreaMargins();
            statusText.Text = $"Barra Lateral: {mode}";
        },
        OnCollapsedChanged = _ => SyncMainAreaMargins()
    });

    SyncMainAreaMargins();
}, new FormigaAppConfig
{
    InitialTheme = ThemePreset.Light,
    HideConsoleOnStart = true
});
