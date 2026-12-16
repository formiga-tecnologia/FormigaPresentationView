using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Página demonstrativa dos novos componentes da v1.2:
/// <see cref="FormigaProgressBar"/> (automática e por percentual),
/// <see cref="FormigaSplashScreen"/>,
/// <see cref="FormigaDateTimePicker"/>,
/// <see cref="FormigaToast"/> (com desaparecimento em leve opacidade),
/// <see cref="FormigaWebBrowser"/> (posição e tamanho customizáveis) e
/// <see cref="FormigaTreeView"/> (encolhe/revela níveis ao clicar).
/// </summary>
public static class AdvancedKitPage
{
    public static FormigaPage Create(FormigaAPI api, FormigaPage? parentPage = null, bool outside = false)
    {
        FormigaPage page = api.CreatePage(new PageOptions
        {
            Title = "Formiga Kit Avançado — ProgressBar, Splash, DateTime, Toast, WebBrowser e TreeView",
            Width = outside ? 1080 : 940,
            Height = outside ? 680 : 600,
            DisplayMode = WindowDisplayMode.Normal,
            Outside = outside,
            Resize = true,
            Parent = parentPage
        });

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
            Text = "Teste ProgressBar, DateTimePicker, Toasts, WebBrowser, TreeView e SplashScreen!",
            Height = 22f,
            FontSize = 12f,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center
        });
        api.AddToPanel(statusBar, statusText);

        var tabControles = new TabPageItem("ProgressBar, Data & Toast", icon: "controls");
        var tabWeb = new TabPageItem("WebBrowser", icon: "open");
        var tabTree = new TabPageItem("TreeView", icon: "list");

        FormigaTabGroup tabs = api.CreateTabGroup(page, new TabGroupOptions
        {
            Orientation = TabOrientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(12f, 42f, 12f, 36f),
            Tabs = [tabControles, tabWeb, tabTree],
            OnTabChanged = (tab, _) => statusText.Text = $"Guia ativa: {tab.Title}"
        });

        // ============================================================
        // GUIA 1: ProgressBar (Determinada + Automática), DateTimePicker, Toast e SplashScreen
        // ============================================================
        api.AddToTab(tabs, tabControles, new FormigaText(new TextOptions
        {
            Text = "1. Barra de Progresso por Percentual (Referência 0% → 100%)",
            X = 0f,
            Y = 4f,
            Width = 520f,
            Height = 24f,
            FontSize = 14f,
            Bold = true
        }));

        var refProgress = new FormigaProgressBar(new ProgressBarOptions
        {
            Mode = ProgressBarMode.Determinate,
            Value = 40f,
            X = 0f,
            Y = 34f,
            Width = 460f,
            Height = 26f,
            Label = "Upload",
            ShowPercentage = true,
            OnProgressChanged = pct => statusText.Text = $"Progresso referência: {pct:0}%",
            OnCompleted = () => api.ShowToast(page, "Progresso por percentual chegou a 100%!", ToastType.Success, 3.0f, "Concluído")
        });
        api.AddToTab(tabs, tabControles, refProgress);

        api.AddToTab(tabs, tabControles, new FormigaButton(new ButtonOptions
        {
            Text = "+15%",
            X = 472f,
            Y = 32f,
            Width = 72f,
            Height = 30f,
            OnClick = () => refProgress.Increment(15f)
        }));

        api.AddToTab(tabs, tabControles, new FormigaButton(new ButtonOptions
        {
            Text = "100%",
            X = 550f,
            Y = 32f,
            Width = 72f,
            Height = 30f,
            OnClick = () => refProgress.SetPercentage(100f)
        }));

        api.AddToTab(tabs, tabControles, new FormigaButton(new ButtonOptions
        {
            Text = "Zerar",
            X = 628f,
            Y = 32f,
            Width = 72f,
            Height = 30f,
            OnClick = () => refProgress.Reset()
        }));

        api.AddToTab(tabs, tabControles, new FormigaText(new TextOptions
        {
            Text = "2. Barra de Progresso Automática (0% → 100%)",
            X = 0f,
            Y = 76f,
            Width = 460f,
            Height = 24f,
            FontSize = 14f,
            Bold = true
        }));

        var autoProgress = new FormigaProgressBar(new ProgressBarOptions
        {
            Mode = ProgressBarMode.Automatic,
            AutoDurationSeconds = 3.5f,
            AutoLoop = false,
            AutoStart = true,
            ShowStripes = true,
            X = 0f,
            Y = 104f,
            Width = 460f,
            Height = 26f,
            Label = "Processamento Automático",
            FillColor = FormigaColor.FromHex("#10B981"),
            OnCompleted = () => api.ShowToast(page, "Barra automática concluída (100%)!", ToastType.Info, 2.5f, "Automático")
        });
        api.AddToTab(tabs, tabControles, autoProgress);

        api.AddToTab(tabs, tabControles, new FormigaButton(new ButtonOptions
        {
            Text = "Reiniciar Auto",
            X = 472f,
            Y = 102f,
            Width = 128f,
            Height = 30f,
            OnClick = () => autoProgress.StartAuto()
        }));

        api.AddToTab(tabs, tabControles, new FormigaButton(new ButtonOptions
        {
            Text = "Pausar",
            X = 608f,
            Y = 102f,
            Width = 92f,
            Height = 30f,
            OnClick = () => autoProgress.PauseAuto()
        }));

        api.AddToTab(tabs, tabControles, new FormigaText(new TextOptions
        {
            Text = "3. DateTimePicker (Data, Hora e Data+Hora)",
            X = 0f,
            Y = 152f,
            Width = 460f,
            Height = 24f,
            FontSize = 14f,
            Bold = true
        }));

        api.AddToTab(tabs, tabControles, new FormigaDateTimePicker(new DateTimePickerOptions
        {
            Mode = DateTimePickerMode.DateTime,
            Value = DateTime.Now,
            X = 0f,
            Y = 182f,
            Width = 230f,
            Height = 36f,
            OnValueChanged = dt => statusText.Text = $"DateTimePicker (Data/Hora): {dt:dd/MM/yyyy HH:mm}"
        }));

        api.AddToTab(tabs, tabControles, new FormigaDateTimePicker(new DateTimePickerOptions
        {
            Mode = DateTimePickerMode.Date,
            Value = DateTime.Today,
            X = 244f,
            Y = 182f,
            Width = 170f,
            Height = 36f,
            OnValueChanged = dt => statusText.Text = $"DateTimePicker (Data): {dt:dd/MM/yyyy}"
        }));

        api.AddToTab(tabs, tabControles, new FormigaDateTimePicker(new DateTimePickerOptions
        {
            Mode = DateTimePickerMode.Time,
            Value = DateTime.Now,
            X = 428f,
            Y = 182f,
            Width = 130f,
            Height = 36f,
            OnValueChanged = dt => statusText.Text = $"DateTimePicker (Hora): {dt:HH:mm}"
        }));

        api.AddToTab(tabs, tabControles, new FormigaText(new TextOptions
        {
            Text = "4. Toasts de Notificação (desaparecem em leve opacidade após X segundos) & SplashScreen",
            X = 0f,
            Y = 242f,
            Width = 720f,
            Height = 24f,
            FontSize = 14f,
            Bold = true
        }));

        api.AddToTab(tabs, tabControles, new FormigaButton(new ButtonOptions
        {
            Text = "Toast Sucesso (3s)",
            X = 0f,
            Y = 274f,
            Width = 152f,
            Height = 36f,
            BackgroundColor = FormigaColor.FromHex("#10B981"),
            OnClick = () => api.ShowToast(page, "Operação salva com sucesso! Desaparecendo em 3 segundos.", ToastType.Success, 3.0f, "Sucesso")
        }));

        api.AddToTab(tabs, tabControles, new FormigaButton(new ButtonOptions
        {
            Text = "Toast Info (2.5s)",
            X = 162f,
            Y = 274f,
            Width = 142f,
            Height = 36f,
            OnClick = () => api.ShowToast(page, "Nova atualização disponível para o projeto.", ToastType.Info, 2.5f, "Informação")
        }));

        api.AddToTab(tabs, tabControles, new FormigaButton(new ButtonOptions
        {
            Text = "Toast Aviso (4s)",
            X = 314f,
            Y = 274f,
            Width = 142f,
            Height = 36f,
            BackgroundColor = FormigaColor.FromHex("#D97706"),
            OnClick = () => api.ShowToast(page, "Verifique os campos antes de continuar.", ToastType.Warning, 4.0f, "Atenção", ToastPosition.BottomRight)
        }));

        api.AddToTab(tabs, tabControles, new FormigaButton(new ButtonOptions
        {
            Text = "Testar SplashScreen",
            X = 466f,
            Y = 274f,
            Width = 168f,
            Height = 36f,
            OnClick = () => api.ShowSplashScreen(new SplashScreenOptions
            {
                Title = "Formiga Presentation View",
                Subtitle = "Pré-visualização do SplashScreen",
                VersionText = "v1.2.0",
                DurationSeconds = 2.0f,
                AutoAdvance = true,
                AutoCloseOnComplete = true,
                OnCompleted = () => api.ShowToast(page, "SplashScreen finalizado!", ToastType.Info, 2.5f)
            })
        }));

        // ============================================================
        // GUIA 2: WebBrowser embarcado com controle de posição e tamanho
        // ============================================================
        var browser = new FormigaWebBrowser(new WebBrowserOptions
        {
            X = 0f,
            Y = 40f,
            Width = 840f,
            Height = 400f,
            HtmlContent = """
                <html>
                  <head><title>Formiga WebBrowser — Demo</title></head>
                  <body>
                    <h1>WebBrowser Embarcado no FormigaPresentationView</h1>
                    <p>Carregue páginas Web HTTP/HTTPS ou HTML local diretamente na área e posição escolhidas dentro da aplicação.</p>
                    <h2>Controles disponíveis</h2>
                    <li>Barra de endereço editável — clique, digite uma URL e pressione Enter</li>
                    <li>Histórico Voltar (←), Avançar (→), Recarregar (↻) e Abrir Externo (↗)</li>
                    <li>Clique nos links renderizados para navegar dentro do componente</li>
                    <hr/>
                    <a href="https://example.com">Abrir https://example.com</a>
                  </body>
                </html>
                """,
            OnNavigated = url => statusText.Text = $"WebBrowser: {url}"
        });
        api.AddToTab(tabs, tabWeb, browser);

        api.AddToTab(tabs, tabWeb, new FormigaButton(new ButtonOptions
        {
            Text = "Tamanho 840×400",
            X = 0f,
            Y = 0f,
            Width = 144f,
            Height = 30f,
            OnClick = () =>
            {
                browser.Layout.X = 0f;
                browser.Layout.Width = 840f;
                browser.Layout.Height = 400f;
                api.Application.WindowManager.RecalculateLayout(page);
                statusText.Text = "WebBrowser ajustado para X=0, 840×400.";
            }
        }));

        api.AddToTab(tabs, tabWeb, new FormigaButton(new ButtonOptions
        {
            Text = "Centralizado 560×300",
            X = 152f,
            Y = 0f,
            Width = 166f,
            Height = 30f,
            OnClick = () =>
            {
                browser.Layout.X = 120f;
                browser.Layout.Width = 560f;
                browser.Layout.Height = 300f;
                api.Application.WindowManager.RecalculateLayout(page);
                statusText.Text = "WebBrowser ajustado para X=120, 560×300.";
            }
        }));

        api.AddToTab(tabs, tabWeb, new FormigaButton(new ButtonOptions
        {
            Text = "Carregar example.com",
            X = 326f,
            Y = 0f,
            Width = 164f,
            Height = 30f,
            OnClick = () => browser.Navigate("https://example.com")
        }));

        // ============================================================
        // GUIA 3: TreeView multinível que encolhe/revela ao clicar
        // ============================================================
        var rootApp = new TreeNode("Workspace Formiga", "open", isExpanded: true, badge: "3");
        var core = rootApp.AddChild("Núcleo (APIFormiga)", "open", isExpanded: true, badge: "6");
        var uiComps = core.AddChild("Componentes v1.2", "open", isExpanded: true);
        uiComps.AddChild("FormigaProgressBar", "controls", badge: "Auto/%");
        uiComps.AddChild("FormigaSplashScreen", "open", badge: "Boot");
        uiComps.AddChild("FormigaDateTimePicker", "calendar", badge: "Data");
        uiComps.AddChild("FormigaToast", "info", badge: "Fade");
        uiComps.AddChild("FormigaWebBrowser", "open", badge: "Web");
        uiComps.AddChild("FormigaTreeView", "list", badge: "Níveis");
        var render = core.AddChild("Rendering & Input", "open", isExpanded: false);
        render.AddChild("SkiaRenderer.ExtendedComponents.cs", "file");
        render.AddChild("AnimationEngine.cs", "file");
        render.AddChild("InputManager.cs", "file");
        var releases = rootApp.AddChild("Pacotes de Distribuição", "open", isExpanded: false, badge: "3 SOs");
        releases.AddChild("FormigaPresentationView-Windows.zip", "save");
        releases.AddChild("FormigaPresentationView-macOS.zip", "save");
        releases.AddChild("FormigaPresentationView-Linux.zip", "save");

        var treeView = new FormigaTreeView(new TreeViewOptions
        {
            Title = "Explorador Hierárquico (clique em cada nível para encolher/revelar)",
            X = 0f,
            Y = 40f,
            Width = 520f,
            Height = 400f,
            Nodes = [rootApp],
            OnNodeSelected = n => statusText.Text = $"TreeView selecionado: {n.Text}",
            OnNodeExpanded = n => statusText.Text = $"TreeView revelou nível: {n.Text}",
            OnNodeCollapsed = n => statusText.Text = $"TreeView encolheu nível: {n.Text}"
        });
        api.AddToTab(tabs, tabTree, treeView);

        api.AddToTab(tabs, tabTree, new FormigaButton(new ButtonOptions
        {
            Text = "Expandir Tudo",
            X = 0f,
            Y = 0f,
            Width = 130f,
            Height = 30f,
            OnClick = () => treeView.ExpandAll()
        }));

        api.AddToTab(tabs, tabTree, new FormigaButton(new ButtonOptions
        {
            Text = "Encolher Tudo",
            X = 138f,
            Y = 0f,
            Width = 130f,
            Height = 30f,
            OnClick = () => treeView.CollapseAll()
        }));

        // Barra de menu superior
        api.CreateMenuBar(page, new MenuBarOptions
        {
            Y = 0f,
            Height = 30f,
            Items =
            [
                new MenuBarItem
                {
                    Text = "Ações",
                    Options =
                    [
                        new MenuOption { Text = "Disparar Toast Sucesso", Icon = "check", OnClick = () => api.ShowToast(page, "Notificação disparada pelo menu!", ToastType.Success, 3.0f) },
                        new MenuOption { Text = "Expandir TreeView", Icon = "list", OnClick = () => treeView.ExpandAll() },
                        new MenuOption { Text = "Encolher TreeView", Icon = "list", OnClick = () => treeView.CollapseAll() },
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

        return page;
    }
}
