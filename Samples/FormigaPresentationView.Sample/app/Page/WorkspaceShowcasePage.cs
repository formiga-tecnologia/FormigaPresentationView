using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Página demonstrativa dos novos componentes do FormigaPresentationView:
/// <see cref="FormigaSideBar"/> (Esquerda, Direita ou Flutuante),
/// <see cref="FormigaTabGroup"/> (Horizontal ou Vertical),
/// <see cref="FormigaList"/> e <see cref="FormigaTableView"/> (cores de linhas e preenchimento customizáveis).
/// </summary>
public static class WorkspaceShowcasePage
{
    public static FormigaPage Create(FormigaAPI api, FormigaPage? parentPage = null, bool outside = false)
    {
        FormigaPage page = api.CreatePage(new PageOptions
        {
            Title = "Formiga Workspace — Lista, Barra Lateral, Guias e Tabela",
            Width = outside ? 1040 : 920,
            Height = outside ? 660 : 580,
            DisplayMode = WindowDisplayMode.Normal,
            Outside = outside,
            Resize = true,
            Parent = parentPage
        });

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
            Text = "Use a barra lateral (Esquerda, Direita ou Flutuante), alterne Guias Horizontal/Vertical e personalize a Tabela.",
            Height = 22f,
            FontSize = 12f,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center
        });
        api.AddToPanel(statusBar, statusText);

        FormigaSideBar? sideBar = null;
        FormigaTabGroup? tabGroup = null;

        // Painel central responsivo ajustado conforme fixação da barra lateral
        FormigaPanel contentArea = api.CreatePanel(page, new PanelOptions
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(236f, 70f, 12f, 36f),
            Padding = new Thickness(12f),
            CornerRadius = 10f
        });

        void SyncContentMargins()
        {
            if (sideBar is null) return;
            float sideW = sideBar.EffectiveWidth + 12f;
            contentArea.Layout.Margin = sideBar.DockMode switch
            {
                SideBarDockMode.Left => new Thickness(sideW, 70f, 12f, 36f),
                SideBarDockMode.Right => new Thickness(12f, 70f, sideW, 36f),
                _ => new Thickness(12f, 70f, 12f, 36f)
            };
            api.Application.WindowManager.RecalculateLayout(page);
        }

        // Agrupamento de Guias (Horizontal ou Vertical)
        var tabTabela = new TabPageItem("Visão de Tabela", icon: "table", badge: "5");
        var tabLista = new TabPageItem("Lista", icon: "list", badge: "6");
        var tabConfig = new TabPageItem("Guias & Lateral", icon: "sidebar", canClose: false);

        tabGroup = api.CreateTabGroup(page, new TabGroupOptions
        {
            Orientation = TabOrientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Tabs = [tabTabela, tabLista, tabConfig],
            OnTabChanged = (tab, idx) => statusText.Text = $"Guia selecionada: {tab.Title} (#{idx + 1})"
        }, contentArea);

        // ============================================================
        // GUIA 1: Visão de Tabela com cores de linhas e preenchimento customizáveis
        // ============================================================
        FormigaTableView? table = null;
        table = new(new TableViewOptions
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0f, 38f, 0f, 0f),
            HeaderFillColor = FormigaColor.FromHex("#1D4ED8"),
            HeaderTextColor = FormigaColor.White,
            RowFillColor = FormigaColor.FromHex("#FFFFFF"),
            AlternateRowFillColor = FormigaColor.FromHex("#EFF6FF"),
            HorizontalLineColor = FormigaColor.FromHex("#93C5FD"),
            VerticalLineColor = FormigaColor.FromHex("#BFDBFE"),
            HeaderLineColor = FormigaColor.FromHex("#1E3A8A"),
            GridLineThickness = 1.2f,
            Columns =
            [
                new TableColumn("Código", 84f, TextAlignment.Center),
                new TableColumn("Componente", 180f),
                new TableColumn("Categoria", 130f),
                new TableColumn("Estado", 110f, TextAlignment.Center)
            ],
            Rows =
            [
                new TableRow("FPV-01", "FormigaList", "Coleção", "Pronto"),
                new TableRow(
                    [
                        new TableCell("FPV-02"),
                        new TableCell("FormigaSideBar"),
                        new TableCell("Navegação"),
                        new TableCell("Fixo / Flutuante", fillColor: FormigaColor.FromHex("#DCFCE7"), textColor: FormigaColor.FromHex("#166534"), bold: true)
                    ]),
                new TableRow("FPV-03", "FormigaTabGroup", "Layout", "Horiz / Vert"),
                new TableRow(
                    [
                        new TableCell("FPV-04"),
                        new TableCell("FormigaTableView"),
                        new TableCell("Dados"),
                        new TableCell("Customizável", fillColor: FormigaColor.FromHex("#FEF3C7"), textColor: FormigaColor.FromHex("#92400E"), bold: true)
                    ],
                    fillColor: FormigaColor.FromHex("#FFFBEB"),
                    gridLineColor: FormigaColor.FromHex("#F59E0B")),
                new TableRow("FPV-05", "Temas Genéricos", "Estilo", "Light / Dark / Glass")
            ],
            OnCellClicked = (row, rIdx, cIdx) =>
                statusText.Text = $"Tabela → Linha {rIdx + 1}, Coluna {cIdx + 1}: {row.Cells[cIdx].Text}",
            OnHeaderClicked = (col, cIdx) =>
                statusText.Text = $"Tabela ordenada por \"{col.Header}\" ({(table?.SortAscending == true ? "A→Z" : "Z→A")})."
        });
        api.AddToTab(tabGroup, tabTabela, table);

        api.AddToTab(tabGroup, tabTabela, new FormigaButton(new ButtonOptions
        {
            Text = "Linhas Azuis",
            X = 0f,
            Y = 0f,
            Width = 112f,
            Height = 30f,
            OnClick = () =>
            {
                table.HeaderFillColor = FormigaColor.FromHex("#1D4ED8");
                table.RowFillColor = FormigaColor.FromHex("#FFFFFF");
                table.AlternateRowFillColor = FormigaColor.FromHex("#EFF6FF");
                table.HorizontalLineColor = FormigaColor.FromHex("#93C5FD");
                table.VerticalLineColor = FormigaColor.FromHex("#BFDBFE");
                statusText.Text = "Tabela atualizada: linhas e preenchimento Azuis.";
            }
        }));

        api.AddToTab(tabGroup, tabTabela, new FormigaButton(new ButtonOptions
        {
            Text = "Linhas Verdes",
            X = 118f,
            Y = 0f,
            Width = 118f,
            Height = 30f,
            OnClick = () =>
            {
                table.HeaderFillColor = FormigaColor.FromHex("#047857");
                table.RowFillColor = FormigaColor.FromHex("#FFFFFF");
                table.AlternateRowFillColor = FormigaColor.FromHex("#ECFDF5");
                table.HorizontalLineColor = FormigaColor.FromHex("#34D399");
                table.VerticalLineColor = FormigaColor.FromHex("#A7F3D0");
                statusText.Text = "Tabela atualizada: linhas e preenchimento Verdes.";
            }
        }));

        api.AddToTab(tabGroup, tabTabela, new FormigaButton(new ButtonOptions
        {
            Text = "Linhas Âmbar",
            X = 242f,
            Y = 0f,
            Width = 118f,
            Height = 30f,
            OnClick = () =>
            {
                table.HeaderFillColor = FormigaColor.FromHex("#B45309");
                table.RowFillColor = FormigaColor.FromHex("#FFFDF7");
                table.AlternateRowFillColor = FormigaColor.FromHex("#FEF3C7");
                table.HorizontalLineColor = FormigaColor.FromHex("#F59E0B");
                table.VerticalLineColor = FormigaColor.FromHex("#FCD34D");
                statusText.Text = "Tabela atualizada: linhas e preenchimento Âmbar.";
            }
        }));

        // ============================================================
        // GUIA 2: Lista (FormigaList)
        // ============================================================
        int extraItemCounter = 1;
        FormigaList list = new(new ListOptions
        {
            Title = "Lista de Itens Interativa",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0f, 38f, 0f, 0f),
            SelectionMode = ListSelectionMode.Single,
            AlternatingRowColors = true,
            Items =
            [
                new ListItem("Projeto FormigaPresentationView", "Biblioteca DLL principal (.NET 9)", "controls", "Core"),
                new ListItem("FormigaDllExample", "Exemplo de consumo via DLL standalone", "open", "DLL"),
                new ListItem("FormigaPresentationView.Sample", "Aplicação demonstrativa completa", "file", "App"),
                new ListItem("Temas Genéricos", "Light, Dark e Glass sem nomes de SO", "theme", "3x"),
                new ListItem("Instalador & Desinstalador", "Scripts .bat / .ps1 e .sh no pacote .zip", "save", "Zip"),
                new ListItem("Multiplataforma", "Windows, macOS e Linux prontos", "check", "3 SOs")
            ],
            SelectedIndex = 0,
            OnItemSelected = (item, idx) => statusText.Text = $"Lista → Selecionado [{idx + 1}]: {item.Text}"
        });
        api.AddToTab(tabGroup, tabLista, list);

        api.AddToTab(tabGroup, tabLista, new FormigaButton(new ButtonOptions
        {
            Text = "+ Adicionar Item",
            X = 0f,
            Y = 0f,
            Width = 132f,
            Height = 30f,
            OnClick = () =>
            {
                list.AddItem($"Novo Item #{extraItemCounter++}", "Adicionado dinamicamente em execução", "list", "Novo");
                statusText.Text = $"Item adicionado. Total na lista: {list.Items.Count}.";
            }
        }));

        api.AddToTab(tabGroup, tabLista, new FormigaButton(new ButtonOptions
        {
            Text = "Seleção: Simples/Múltipla",
            X = 140f,
            Y = 0f,
            Width = 190f,
            Height = 30f,
            OnClick = () =>
            {
                list.SelectionMode = list.SelectionMode == ListSelectionMode.Single
                    ? ListSelectionMode.Multiple
                    : ListSelectionMode.Single;
                statusText.Text = $"Modo de seleção da Lista: {list.SelectionMode}.";
            }
        }));

        // ============================================================
        // GUIA 3: Controle de Guias (Horizontal/Vertical) e Barra Lateral
        // ============================================================
        api.AddToTab(tabGroup, tabConfig, new FormigaText(new TextOptions
        {
            Text = "Orientação do Agrupamento de Guias e Modo da Barra Lateral",
            X = 0f,
            Y = 6f,
            Width = 520f,
            Height = 28f,
            FontSize = 15f,
            Bold = true
        }));

        api.AddToTab(tabGroup, tabConfig, new FormigaButton(new ButtonOptions
        {
            Text = "Guias Horizontais",
            X = 0f,
            Y = 46f,
            Width = 155f,
            Height = 36f,
            OnClick = () =>
            {
                tabGroup.Orientation = TabOrientation.Horizontal;
                statusText.Text = "Agrupamento de Guias em orientação Horizontal.";
            }
        }));

        api.AddToTab(tabGroup, tabConfig, new FormigaButton(new ButtonOptions
        {
            Text = "Guias Verticais",
            X = 166f,
            Y = 46f,
            Width = 155f,
            Height = 36f,
            OnClick = () =>
            {
                tabGroup.Orientation = TabOrientation.Vertical;
                statusText.Text = "Agrupamento de Guias em orientação Vertical.";
            }
        }));

        api.AddToTab(tabGroup, tabConfig, new FormigaButton(new ButtonOptions
        {
            Text = "Lateral: Esquerda",
            X = 0f,
            Y = 98f,
            Width = 155f,
            Height = 36f,
            OnClick = () => sideBar!.DockMode = SideBarDockMode.Left
        }));

        api.AddToTab(tabGroup, tabConfig, new FormigaButton(new ButtonOptions
        {
            Text = "Lateral: Flutuante",
            X = 166f,
            Y = 98f,
            Width = 155f,
            Height = 36f,
            OnClick = () => sideBar!.DockMode = SideBarDockMode.Floating
        }));

        api.AddToTab(tabGroup, tabConfig, new FormigaButton(new ButtonOptions
        {
            Text = "Lateral: Direita",
            X = 332f,
            Y = 98f,
            Width = 155f,
            Height = 36f,
            OnClick = () => sideBar!.DockMode = SideBarDockMode.Right
        }));

        // Barra Lateral (Esquerda / Direita / Flutuante arrastável pelo cabeçalho)
        sideBar = api.CreateSideBar(page, new SideBarOptions
        {
            Title = "Barra Lateral",
            DockMode = SideBarDockMode.Left,
            Width = 224f,
            TopOffset = 70f,
            BottomOffset = 30f,
            FloatingX = 36f,
            FloatingY = 96f,
            FloatingHeight = 360f,
            ShowDockControls = true,
            ShowCollapseButton = true,
            SelectedIndex = 0,
            Items =
            [
                new SideBarItem("Visão de Tabela", "table", () => tabGroup.SelectTab(0), "5"),
                new SideBarItem("Lista", "list", () => tabGroup.SelectTab(1), "6"),
                new SideBarItem("Guias & Lateral", "tabs", () => tabGroup.SelectTab(2)),
                SideBarItem.Separator(),
                new SideBarItem("Tema Light", "theme", () => { api.ThemeApp(ThemePreset.Light); statusText.Text = "Tema aplicado: Light"; }),
                new SideBarItem("Tema Glass", "theme", () => { api.ThemeApp(ThemePreset.Glass); statusText.Text = "Tema aplicado: Glass"; }),
                new SideBarItem("Tema Dark", "theme", () => { api.ThemeApp(ThemePreset.Dark); statusText.Text = "Tema aplicado: Dark"; })
            ],
            OnDockModeChanged = mode =>
            {
                SyncContentMargins();
                statusText.Text = mode == SideBarDockMode.Floating
                    ? "Barra Lateral em modo Flutuante (arraste pelo cabeçalho!)."
                    : $"Barra Lateral fixada na {mode}.";
            },
            OnCollapsedChanged = collapsed =>
            {
                SyncContentMargins();
                statusText.Text = collapsed ? "Barra Lateral recolhida." : "Barra Lateral expandida.";
            }
        });

        // Barra de Ferramentas
        api.CreateToolBar(page, new ToolBarOptions
        {
            Y = 30f,
            Height = 40f,
            Items =
            [
                new ToolBarItem { Id = "dockLeft", Icon = "sidebar", Text = "Esquerda", ShowLabel = true, Tooltip = "Fixar Barra Lateral na Esquerda", OnClick = () => sideBar.DockMode = SideBarDockMode.Left },
                new ToolBarItem { Id = "dockFloat", Icon = "open", Text = "Flutuante", ShowLabel = true, Tooltip = "Tornar Barra Lateral Flutuante (arrastável)", OnClick = () => sideBar.DockMode = SideBarDockMode.Floating },
                new ToolBarItem { Id = "dockRight", Icon = "sidebar", Text = "Direita", ShowLabel = true, Tooltip = "Fixar Barra Lateral na Direita", OnClick = () => sideBar.DockMode = SideBarDockMode.Right },
                ToolBarItem.Separator(),
                new ToolBarItem { Id = "tabsHoriz", Icon = "tabs", Text = "Guias H", ShowLabel = true, Tooltip = "Guias Horizontais", OnClick = () => tabGroup.Orientation = TabOrientation.Horizontal },
                new ToolBarItem { Id = "tabsVert", Icon = "tabs", Text = "Guias V", ShowLabel = true, Tooltip = "Guias Verticais", OnClick = () => tabGroup.Orientation = TabOrientation.Vertical }
            ]
        });

        // Barra de Menu Superior
        api.CreateMenuBar(page, new MenuBarOptions
        {
            Y = 0f,
            Height = 30f,
            Items =
            [
                new MenuBarItem
                {
                    Text = "Barra Lateral",
                    Options =
                    [
                        new MenuOption { Text = "Fixar à Esquerda", Icon = "sidebar", OnClick = () => sideBar.DockMode = SideBarDockMode.Left },
                        new MenuOption { Text = "Modo Flutuante", Icon = "open", OnClick = () => sideBar.DockMode = SideBarDockMode.Floating },
                        new MenuOption { Text = "Fixar à Direita", Icon = "sidebar", OnClick = () => sideBar.DockMode = SideBarDockMode.Right },
                        MenuOption.Separator(),
                        new MenuOption { Text = "Recolher / Expandir", Icon = "controls", OnClick = () => sideBar.IsCollapsed = !sideBar.IsCollapsed }
                    ]
                },
                new MenuBarItem
                {
                    Text = "Guias",
                    Options =
                    [
                        new MenuOption { Text = "Orientação Horizontal", Icon = "tabs", OnClick = () => tabGroup.Orientation = TabOrientation.Horizontal },
                        new MenuOption { Text = "Orientação Vertical", Icon = "tabs", OnClick = () => tabGroup.Orientation = TabOrientation.Vertical }
                    ]
                },
                new MenuBarItem
                {
                    Text = "Tema",
                    Options =
                    [
                        new MenuOption { Text = "Light", Icon = "theme", OnClick = () => { api.ThemeApp(ThemePreset.Light); statusText.Text = "Tema: Light"; } },
                        new MenuOption { Text = "Glass", Icon = "theme", OnClick = () => { api.ThemeApp(ThemePreset.Glass); statusText.Text = "Tema: Glass"; } },
                        new MenuOption { Text = "Dark", Icon = "theme", OnClick = () => { api.ThemeApp(ThemePreset.Dark); statusText.Text = "Tema: Dark"; } }
                    ]
                }
            ]
        });

        SyncContentMargins();
        return page;
    }
}
