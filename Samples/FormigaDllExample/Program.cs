using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

// Exemplo prático consumindo diretamente a DLL FormigaPresentationView.dll
// com os temas genéricos (Light, Dark, Glass) e os novos componentes:
// FormigaSideBar (Esquerda / Direita / Flutuante), FormigaTabGroup (Horizontal / Vertical),
// FormigaList e FormigaTableView (cores de linhas e preenchimento customizáveis).
FormigaAPI.Run(api =>
{
    FormigaPage mainPage = api.CreatePage(new PageOptions
    {
        Title = "FormigaDllExample — Demonstração via FormigaPresentationView.dll",
        Width = 1040,
        Height = 640,
        Resizable = true
    });

    FormigaText statusText = api.CreateText(mainPage, new TextOptions
    {
        Text = FormigaAPI.IsStandaloneBundle
            ? "Modo ativo: DLL Standalone | Tema: Light"
            : "Modo ativo: Biblioteca modular | Tema: Light",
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

    // Painel principal central que se ajusta ao modo da barra lateral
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

    // 1. Agrupamento de Guias (Horizontal ou Vertical)
    var tabTabela = new TabPageItem("Visão de Tabela", icon: "table", badge: "4");
    var tabLista = new TabPageItem("Lista", icon: "list", badge: "5");
    var tabTemas = new TabPageItem("Temas & Janela", icon: "theme");

    tabGroup = api.CreateTabGroup(mainPage, new TabGroupOptions
    {
        Orientation = TabOrientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        Margin = new Thickness(0f, 42f, 0f, 0f),
        Tabs = [tabTabela, tabLista, tabTemas],
        OnTabChanged = (tab, idx) => statusText.Text = $"Guia ativa: {tab.Title} (#{idx + 1})"
    }, mainArea);

    // Controles rápidos acima das guias
    api.CreateButton(mainPage, new ButtonOptions
    {
        Text = "Guias: Horizontal",
        X = 0f,
        Y = 0f,
        Width = 148f,
        Height = 32f,
        OnClick = () =>
        {
            tabGroup.Orientation = TabOrientation.Horizontal;
            statusText.Text = "Agrupamento de Guias alterado para Horizontal.";
        }
    });

    // Move os botões de controle para dentro do mainArea
    FormigaButton btnHoriz = new(new ButtonOptions
    {
        Text = "Guias: Horizontal",
        X = 0f,
        Y = 0f,
        Width = 142f,
        Height = 32f,
        OnClick = () =>
        {
            tabGroup.Orientation = TabOrientation.Horizontal;
            statusText.Text = "Agrupamento de Guias: Horizontal.";
        }
    });
    // Remove o botão solto criado fora antes e adiciona tudo organizado dentro de mainArea
    api.DeleteView(mainPage.Views.OfType<FormigaButton>().First());
    api.AddToPanel(mainArea, btnHoriz);

    api.AddToPanel(mainArea, new FormigaButton(new ButtonOptions
    {
        Text = "Guias: Vertical",
        X = 150f,
        Y = 0f,
        Width = 132f,
        Height = 32f,
        OnClick = () =>
        {
            tabGroup.Orientation = TabOrientation.Vertical;
            statusText.Text = "Agrupamento de Guias: Vertical.";
        }
    }));

    api.AddToPanel(mainArea, new FormigaButton(new ButtonOptions
    {
        Text = "Light",
        X = 294f,
        Y = 0f,
        Width = 76f,
        Height = 32f,
        OnClick = () => { api.ThemeApp(ThemePreset.Light); statusText.Text = "Tema ativo: Light"; }
    }));

    api.AddToPanel(mainArea, new FormigaButton(new ButtonOptions
    {
        Text = "Dark",
        X = 376f,
        Y = 0f,
        Width = 76f,
        Height = 32f,
        OnClick = () => { api.ThemeApp(ThemePreset.Dark); statusText.Text = "Tema ativo: Dark"; }
    }));

    api.AddToPanel(mainArea, new FormigaButton(new ButtonOptions
    {
        Text = "Glass",
        X = 458f,
        Y = 0f,
        Width = 76f,
        Height = 32f,
        OnClick = () => { api.ThemeApp(ThemePreset.Glass); statusText.Text = "Tema ativo: Glass"; }
    }));

    // 2. Visão de Tabela com cores de linhas e preenchimento customizáveis (Guia 1)
    FormigaTableView table = new(new TableViewOptions
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        Margin = new Thickness(0f, 40f, 0f, 0f),
        HeaderFillColor = FormigaColor.FromHex("#1E3A5F"),
        HeaderTextColor = FormigaColor.White,
        RowFillColor = FormigaColor.FromHex("#FFFFFF"),
        AlternateRowFillColor = FormigaColor.FromHex("#F0F6FF"),
        HorizontalLineColor = FormigaColor.FromHex("#93C5FD"),
        VerticalLineColor = FormigaColor.FromHex("#CBD5E1"),
        HeaderLineColor = FormigaColor.FromHex("#0F172A"),
        GridLineThickness = 1.2f,
        Columns =
        [
            new TableColumn("ID", 70f, TextAlignment.Center),
            new TableColumn("Módulo", 180f),
            new TableColumn("Status", 120f, TextAlignment.Center),
            new TableColumn("Progresso", 110f, TextAlignment.Right)
        ],
        Rows =
        [
            new TableRow("01", "Núcleo Skia/SDL3", "Concluído", "100%"),
            new TableRow(
                [new TableCell("02"), new TableCell("Barra Lateral"), new TableCell("Ativo", fillColor: FormigaColor.FromHex("#DCFCE7"), textColor: FormigaColor.FromHex("#166534"), bold: true), new TableCell("100%")],
                fillColor: FormigaColor.FromHex("#F8FAFC")),
            new TableRow("03", "Agrupamento de Guias", "Ativo", "100%"),
            new TableRow(
                [new TableCell("04"), new TableCell("Visão de Tabela"), new TableCell("Destaque", fillColor: FormigaColor.FromHex("#FEF3C7"), textColor: FormigaColor.FromHex("#92400E"), bold: true), new TableCell("100%")],
                gridLineColor: FormigaColor.FromHex("#F59E0B"))
        ],
        OnCellClicked = (row, rIdx, cIdx) => statusText.Text = $"Tabela → Linha {rIdx + 1}, Coluna {cIdx + 1}: {row.Cells[cIdx].Text}"
    });
    api.AddToTab(tabGroup, tabTabela, table);

    api.AddToTab(tabGroup, tabTabela, new FormigaButton(new ButtonOptions
    {
        Text = "Paleta Azul",
        X = 0f,
        Y = 0f,
        Width = 115f,
        Height = 30f,
        OnClick = () =>
        {
            table.HeaderFillColor = FormigaColor.FromHex("#1E3A5F");
            table.RowFillColor = FormigaColor.FromHex("#FFFFFF");
            table.AlternateRowFillColor = FormigaColor.FromHex("#F0F6FF");
            table.HorizontalLineColor = FormigaColor.FromHex("#93C5FD");
            table.VerticalLineColor = FormigaColor.FromHex("#CBD5E1");
            statusText.Text = "Tabela: paleta Azul aplicada.";
        }
    }));

    api.AddToTab(tabGroup, tabTabela, new FormigaButton(new ButtonOptions
    {
        Text = "Paleta Esmeralda",
        X = 123f,
        Y = 0f,
        Width = 138f,
        Height = 30f,
        OnClick = () =>
        {
            table.HeaderFillColor = FormigaColor.FromHex("#065F46");
            table.RowFillColor = FormigaColor.FromHex("#FFFFFF");
            table.AlternateRowFillColor = FormigaColor.FromHex("#ECFDF5");
            table.HorizontalLineColor = FormigaColor.FromHex("#6EE7B7");
            table.VerticalLineColor = FormigaColor.FromHex("#A7F3D0");
            statusText.Text = "Tabela: paleta Esmeralda aplicada.";
        }
    }));

    // 3. Lista (Guia 2)
    FormigaList list = new(new ListOptions
    {
        Title = "Componentes da DLL v1.1",
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        AlternatingRowColors = true,
        Items =
        [
            new ListItem("Lista (FormigaList)", "Seleção simples ou múltipla com rolagem", "list", "Novo"),
            new ListItem("Barra Lateral (FormigaSideBar)", "Fixa na Esquerda, Direita ou Flutuante", "sidebar", "Novo"),
            new ListItem("Guias (FormigaTabGroup)", "Orientação Horizontal ou Vertical", "tabs", "Novo"),
            new ListItem("Tabela (FormigaTableView)", "Cores de linhas e preenchimento customizáveis", "table", "Novo"),
            new ListItem("Temas Genéricos", "Light, Dark e Glass", "theme", "v1.1")
        ],
        SelectedIndex = 0,
        OnItemSelected = (item, idx) => statusText.Text = $"Lista selecionada [{idx + 1}]: {item.Text}"
    });
    api.AddToTab(tabGroup, tabLista, list);

    // 4. Janela Secundária de exemplo (Guia 3)
    api.AddToTab(tabGroup, tabTemas, new FormigaText(new TextOptions
    {
        Text = "Temas genéricos (Light, Dark e Glass) + Janela Interna",
        X = 0f,
        Y = 8f,
        Width = 460f,
        Height = 30f,
        FontSize = 16f,
        Bold = true
    }));

    api.AddToTab(tabGroup, tabTemas, new FormigaButton(new ButtonOptions
    {
        Text = "Abrir Janela Secundária",
        X = 0f,
        Y = 50f,
        Width = 220f,
        Height = 40f,
        OnClick = () =>
        {
            FormigaPage modal = api.CreatePage(new PageOptions
            {
                Title = "Janela Secundária",
                Width = 360,
                Height = 190,
                Parent = mainPage,
                Outside = false
            });

            api.CreateText(modal, new TextOptions
            {
                Text = "FormigaPresentationView.dll v1.1 pronta!",
                Y = -22,
                Width = 320,
                Height = 32,
                FontSize = 15,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            api.CreateButton(modal, new ButtonOptions
            {
                Text = "Fechar",
                Y = 34,
                Width = 110,
                Height = 36,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                OnClick = () => api.DeletePage(modal)
            });
        }
    }));

    // 5. Barra Lateral (Esquerda, Direita ou Flutuante arrastável) — adicionada por último para ficar sobreposta quando Flutuante
    sideBar = api.CreateSideBar(mainPage, new SideBarOptions
    {
        Title = "Barra Lateral",
        DockMode = SideBarDockMode.Left,
        Width = 220f,
        FloatingX = 32f,
        FloatingY = 56f,
        FloatingHeight = 360f,
        BottomOffset = 32f,
        ShowDockControls = true,
        ShowCollapseButton = true,
        SelectedIndex = 0,
        Items =
        [
            new SideBarItem("Tabela", "table", () => tabGroup.SelectTab(0), "Grid"),
            new SideBarItem("Lista", "list", () => tabGroup.SelectTab(1), "5"),
            new SideBarItem("Temas", "theme", () => tabGroup.SelectTab(2)),
            SideBarItem.Separator(),
            new SideBarItem("Fixar Esquerda", "sidebar", () => sideBar!.DockMode = SideBarDockMode.Left),
            new SideBarItem("Modo Flutuante", "open", () => sideBar!.DockMode = SideBarDockMode.Floating),
            new SideBarItem("Fixar Direita", "sidebar", () => sideBar!.DockMode = SideBarDockMode.Right)
        ],
        OnDockModeChanged = mode =>
        {
            SyncMainAreaMargins();
            statusText.Text = $"Barra Lateral alterada para modo: {mode}";
        },
        OnCollapsedChanged = collapsed =>
        {
            SyncMainAreaMargins();
            statusText.Text = collapsed ? "Barra Lateral recolhida." : "Barra Lateral expandida.";
        }
    });

    SyncMainAreaMargins();
}, new FormigaAppConfig
{
    InitialTheme = ThemePreset.Light,
    HideConsoleOnStart = true
});
