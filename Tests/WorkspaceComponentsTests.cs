using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Page;
using SDL3;
using SkiaSharp;
using Xunit;

namespace FormigaPresentationView.Tests;

public sealed class WorkspaceComponentsTests
{
    [Fact]
    public void GenericThemes_DoNotContainOsNames_AndApplyExpectedChromeStyles()
    {
        ThemePreset[] presets = Enum.GetValues<ThemePreset>();
        Assert.Equal([ThemePreset.Light, ThemePreset.Dark, ThemePreset.Glass], presets);

        foreach (ThemePreset preset in presets)
        {
            string enumName = preset.ToString();
            Assert.DoesNotContain("Mac", enumName, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Windows", enumName, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Vista", enumName, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Mojave", enumName, StringComparison.OrdinalIgnoreCase);

            FormigaTheme theme = FormigaTheme.FromPreset(preset);
            Assert.DoesNotContain("macOS", theme.Name, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Windows", theme.Name, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Equal(WindowChromeStyle.Minimal, FormigaTheme.FromPreset(ThemePreset.Light).ChromeStyle);
        Assert.Equal(WindowChromeStyle.Minimal, FormigaTheme.FromPreset(ThemePreset.Dark).ChromeStyle);
        Assert.True(FormigaTheme.FromPreset(ThemePreset.Dark).IsDark);
        Assert.Equal(WindowChromeStyle.Classic, FormigaTheme.FromPreset(ThemePreset.Glass).ChromeStyle);
    }

    [Fact]
    public void FormigaList_SupportsSingleAndMultiSelection_ScrollingAndKeyboard()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("ListTest", 640, 480);

        ListItem? lastSelected = null;
        FormigaList list = api.CreateList(page, new ListOptions
        {
            Title = "Itens",
            X = 20,
            Y = 20,
            Width = 240,
            Height = 140,
            ItemHeight = 36,
            SelectionMode = ListSelectionMode.Single,
            Items =
            [
                new ListItem("Item 1", "Sub 1", "list", "A"),
                new ListItem("Item 2", "Sub 2", "list", "B"),
                new ListItem("Item 3", "Sub 3", "list", "C"),
                new ListItem("Item 4", "Sub 4", "list", "D"),
                new ListItem("Item 5", "Sub 5", "list", "E")
            ],
            OnItemSelected = (item, _) => lastSelected = item
        });

        Assert.True(list.HasVerticalScrollbar);

        // Clique no item 1 (índice 1)
        RectF secondRect = list.GetItemRect(1);
        api.Application.InputManager.HandlePointerDown(page, secondRect.CenterX, secondRect.CenterY);
        api.Application.InputManager.HandlePointerUp(page, secondRect.CenterX, secondRect.CenterY);
        Assert.Equal(1, list.SelectedIndex);
        Assert.Equal("Item 2", lastSelected?.Text);

        // Navegação por teclado (Down)
        api.Application.InputManager.HandleKeyDown(page, (uint)SDL.Keycode.Down);
        Assert.Equal(2, list.SelectedIndex);

        // Multi-seleção
        list.SelectionMode = ListSelectionMode.Multiple;
        RectF firstRect = list.GetItemRect(0);
        api.Application.InputManager.HandlePointerDown(page, firstRect.CenterX, firstRect.CenterY);
        api.Application.InputManager.HandlePointerUp(page, firstRect.CenterX, firstRect.CenterY);
        Assert.Equal(2, list.SelectedItems.Count);
    }

    [Fact]
    public void FormigaSideBar_DocksLeftRightAndFloating_AndDragsWhenFloating()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("SideBarTest", 800, 500);

        SideBarDockMode? lastMode = null;
        string? clickedNav = null;

        FormigaSideBar sideBar = api.CreateSideBar(page, new SideBarOptions
        {
            Title = "Menu",
            DockMode = SideBarDockMode.Left,
            Width = 220f,
            FloatingX = 40f,
            FloatingY = 60f,
            FloatingHeight = 300f,
            Items =
            [
                new SideBarItem("Dashboard", "controls", () => clickedNav = "Dashboard"),
                new SideBarItem("Relatórios", "table", () => clickedNav = "Relatórios")
            ],
            OnDockModeChanged = mode => lastMode = mode
        });

        // Fixada à esquerda
        Assert.Equal(0f, sideBar.Bounds.X, 1);
        Assert.Equal(220f, sideBar.Bounds.Width, 1);
        Assert.Equal(500f, sideBar.Bounds.Height, 1);

        // Clica em item de navegação
        RectF secondNav = sideBar.GetItemRect(1);
        api.Application.InputManager.HandlePointerDown(page, secondNav.CenterX, secondNav.CenterY);
        api.Application.InputManager.HandlePointerUp(page, secondNav.CenterX, secondNav.CenterY);
        Assert.Equal("Relatórios", clickedNav);
        Assert.Equal(1, sideBar.SelectedIndex);

        // Clica no botão de fixar à direita no cabeçalho
        var (_, floatBtn, rightBtn, collapseBtn) = sideBar.GetHeaderActionRects();
        api.Application.InputManager.HandlePointerDown(page, rightBtn.CenterX, rightBtn.CenterY);
        api.Application.InputManager.HandlePointerUp(page, rightBtn.CenterX, rightBtn.CenterY);
        Assert.Equal(SideBarDockMode.Right, sideBar.DockMode);
        Assert.Equal(SideBarDockMode.Right, lastMode);
        Assert.Equal(580f, sideBar.Bounds.X, 1);

        // Clica no botão de modo Flutuante
        (_, floatBtn, _, _) = sideBar.GetHeaderActionRects();
        api.Application.InputManager.HandlePointerDown(page, floatBtn.CenterX, floatBtn.CenterY);
        api.Application.InputManager.HandlePointerUp(page, floatBtn.CenterX, floatBtn.CenterY);
        Assert.Equal(SideBarDockMode.Floating, sideBar.DockMode);
        Assert.Equal(300f, sideBar.Bounds.Height, 1);

        // Arrasta a barra flutuante pelo cabeçalho
        RectF header = sideBar.GetHeaderRect();
        float dragStartX = header.X + 20f;
        float dragStartY = header.CenterY;
        float prevX = sideBar.Bounds.X;
        float prevY = sideBar.Bounds.Y;
        api.Application.InputManager.HandlePointerDown(page, dragStartX, dragStartY);
        api.Application.InputManager.HandlePointerMove(page, dragStartX + 120f, dragStartY + 55f);
        api.Application.InputManager.HandlePointerUp(page, dragStartX + 120f, dragStartY + 55f);
        Assert.True(sideBar.Bounds.X > prevX + 100f);
        Assert.True(sideBar.Bounds.Y > prevY + 40f);

        // Recolher/Expandir
        (_, _, _, collapseBtn) = sideBar.GetHeaderActionRects();
        api.Application.InputManager.HandlePointerDown(page, collapseBtn.CenterX, collapseBtn.CenterY);
        api.Application.InputManager.HandlePointerUp(page, collapseBtn.CenterX, collapseBtn.CenterY);
        Assert.True(sideBar.IsCollapsed);
        Assert.Equal(sideBar.CollapsedWidth, sideBar.Bounds.Width, 1);
    }

    [Fact]
    public void FormigaTabGroup_SwitchesHorizontalAndVertical_AndRoutesClicksToActiveTab()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("TabsTest", 760, 480);

        int tabOneClicks = 0;
        int tabTwoClicks = 0;

        var tab1 = new TabPageItem("Geral", icon: "info");
        var tab2 = new TabPageItem("Detalhes", icon: "table", canClose: true);

        FormigaTabGroup tabs = api.CreateTabGroup(page, new TabGroupOptions
        {
            Orientation = TabOrientation.Horizontal,
            X = 20,
            Y = 20,
            Width = 600,
            Height = 360,
            Tabs = [tab1, tab2]
        });

        FormigaButton btn1 = api.AddToTab(tabs, tab1, new FormigaButton(new ButtonOptions
        {
            Text = "Ação 1",
            X = 10,
            Y = 10,
            Width = 120,
            Height = 36,
            OnClick = () => tabOneClicks++
        }));

        FormigaButton btn2 = api.AddToTab(tabs, tab2, new FormigaButton(new ButtonOptions
        {
            Text = "Ação 2",
            X = 10,
            Y = 10,
            Width = 120,
            Height = 36,
            OnClick = () => tabTwoClicks++
        }));

        // Orientação Horizontal: faixa de guias no topo, conteúdo abaixo
        Assert.True(tabs.GetTabStripRect().Width > tabs.GetTabStripRect().Height);
        Assert.Equal(tabs.GetTabStripRect().Bottom, tabs.GetContentRect().Y, 1);

        // Clique no botão dentro da guia 1
        api.Application.InputManager.HandlePointerDown(page, btn1.Bounds.CenterX, btn1.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, btn1.Bounds.CenterX, btn1.Bounds.CenterY);
        Assert.Equal(1, tabOneClicks);

        // Alterna para orientação Vertical: faixa à esquerda, conteúdo à direita
        tabs.Orientation = TabOrientation.Vertical;
        api.Application.WindowManager.RecalculateLayout(page);
        Assert.True(tabs.GetTabStripRect().Height > tabs.GetTabStripRect().Width);
        Assert.Equal(tabs.GetTabStripRect().Right, tabs.GetContentRect().X, 1);

        // Clica no cabeçalho da guia 2
        RectF tab2Header = tabs.GetTabHeaderRect(1);
        api.Application.InputManager.HandlePointerDown(page, tab2Header.X + 20f, tab2Header.CenterY);
        api.Application.InputManager.HandlePointerUp(page, tab2Header.X + 20f, tab2Header.CenterY);
        Assert.Equal(1, tabs.SelectedIndex);

        // Clica no botão dentro da guia 2
        api.Application.InputManager.HandlePointerDown(page, btn2.Bounds.CenterX, btn2.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, btn2.Bounds.CenterX, btn2.Bounds.CenterY);
        Assert.Equal(1, tabTwoClicks);

        // Fecha guia 2 pelo botão 'x'
        RectF closeRect = tabs.GetTabCloseButtonRect(1);
        api.Application.InputManager.HandlePointerDown(page, closeRect.CenterX, closeRect.CenterY);
        api.Application.InputManager.HandlePointerUp(page, closeRect.CenterX, closeRect.CenterY);
        Assert.Single(tabs.Tabs);
        Assert.Equal(0, tabs.SelectedIndex);
    }

    [Fact]
    public void FormigaTableView_CustomizesLineAndFillColors_SortsAndRendersCorrectly()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("TableTest", 720, 420);

        int clickedRow = -1;
        int clickedCol = -1;

        FormigaTableView table = api.CreateTableView(page, new TableViewOptions
        {
            X = 20,
            Y = 20,
            Width = 640,
            Height = 300,
            HeaderHeight = 40,
            RowHeight = 40,
            HeaderFillColor = FormigaColor.FromHex("#10B981"),
            RowFillColor = FormigaColor.FromHex("#FFFFFF"),
            AlternateRowFillColor = FormigaColor.FromHex("#FEF08A"),
            HorizontalLineColor = FormigaColor.FromHex("#EF4444"),
            VerticalLineColor = FormigaColor.FromHex("#3B82F6"),
            HeaderLineColor = FormigaColor.FromHex("#111827"),
            GridLineThickness = 2f,
            Columns =
            [
                new TableColumn("Nome", 220f),
                new TableColumn("Valor", 160f, TextAlignment.Right)
            ],
            Rows =
            [
                new TableRow("Zebra", "200"),
                new TableRow("Alfa", "50"),
                new TableRow(
                    [new TableCell("Beta"), new TableCell("120", fillColor: FormigaColor.FromHex("#C084FC"))],
                    fillColor: FormigaColor.FromHex("#E0F2FE"))
            ],
            OnCellClicked = (_, r, c) => { clickedRow = r; clickedCol = c; }
        });

        // Verifica renderização das cores customizadas de preenchimento (cabeçalho verde, linha alternada amarela)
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
        SKColor headerPixel = pixmap.GetPixelColor((int)(table.Bounds.X + 400), (int)(table.Bounds.Y + 10));
        Assert.True(headerPixel.Green > headerPixel.Red + 60, $"Esperado cabeçalho esverdeado, obtido {headerPixel}");

        SKColor altRowPixel = pixmap.GetPixelColor((int)(table.Bounds.X + 350), (int)(table.GetBodyRect().Y + 60));
        Assert.True(altRowPixel.Red > 200 && altRowPixel.Green > 200 && altRowPixel.Blue < 180, $"Esperado preenchimento amarelo alternado, obtido {altRowPixel}");

        // Clique no cabeçalho da coluna 0 ordena alfabeticamente
        RectF header = table.GetHeaderRect();
        api.Application.InputManager.HandlePointerDown(page, header.X + 40f, header.CenterY);
        api.Application.InputManager.HandlePointerUp(page, header.X + 40f, header.CenterY);
        Assert.Equal("Alfa", table.Rows[0].Cells[0].Text);

        // Clique na segunda linha, segunda coluna
        RectF body = table.GetBodyRect();
        api.Application.InputManager.HandlePointerDown(page, body.X + 400f, body.Y + 60f);
        api.Application.InputManager.HandlePointerUp(page, body.X + 400f, body.Y + 60f);
        Assert.Equal(1, table.SelectedRowIndex);
        Assert.Equal(1, clickedRow);
        Assert.Equal(1, clickedCol);
    }

    [Theory]
    [InlineData(ThemePreset.Light)]
    [InlineData(ThemePreset.Dark)]
    [InlineData(ThemePreset.Glass)]
    public void WorkspaceShowcasePage_RendersWithoutErrorsAcrossAllGenericThemes(ThemePreset preset)
    {
        using var api = new FormigaAPI();
        api.ThemeApp(preset);

        FormigaPage main = api.CreatePage("Host", 1040, 680);
        FormigaPage showcase = WorkspaceShowcasePage.Create(api, main, outside: false);
        api.Application.AnimationEngine.Update(1.0f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.Contains(showcase.EnumerateAllViews(), v => v is FormigaSideBar);
        Assert.Contains(showcase.EnumerateAllViews(), v => v is FormigaTabGroup);
        Assert.Contains(showcase.EnumerateAllViews(), v => v is FormigaList);
        Assert.Contains(showcase.EnumerateAllViews(), v => v is FormigaTableView);

        var info = new SKImageInfo(main.Width, main.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        api.Application.Renderer.RenderRootPage(main, new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            DpiScale = 1f,
            LogicalWidth = main.Width,
            LogicalHeight = main.Height
        });

        using SKPixmap pixmap = surface.PeekPixels();
        Assert.True(pixmap.GetPixelColor(main.Width / 2, main.Height / 2).Alpha > 0);
    }
}
