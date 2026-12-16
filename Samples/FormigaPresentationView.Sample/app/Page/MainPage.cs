using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Event;
using FormigaPresentationView.app.View;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Janela principal da aplicação de amostra.
/// Exibe menu superior, barra de ferramentas de ícones, menu de contexto (botão direito),
/// o cartão "Hello World" com o botão "Say HI" e acesso direto à <see cref="ControlPage"/>.
/// </summary>
public static class MainPage
{
    public static FormigaPage Create(FormigaAPI api, GreetingEvents events)
    {
        FormigaPage mainPage = api.CreatePage(new PageOptions
        {
            Title = "Formiga Presentation View — Hello World",
            Width = 960,
            Height = 640,
            DisplayMode = WindowDisplayMode.Normal,
            Resizable = true
        });

        // Painel central elegante e proporcional ao tamanho da janela
        GreetingViews.CreateCenterCard(api, mainPage);

        // Texto principal "Hello World"
        FormigaText title = GreetingViews.CreateTitleText(api, mainPage, "Hello World", yPercent: -0.15f);

        // Subtítulo informativo
        FormigaText subtitle = GreetingViews.CreateSubtitleText(
            api,
            mainPage,
            "Clique no botão abaixo ou abra \"Controles\" no menu superior.",
            yPercent: 0.0f);

        // Botão principal "Say HI"
        FormigaButton sayHiButton = GreetingViews.CreatePrimaryButton(
            api,
            mainPage,
            "Say HI",
            onClick: () => events.HandleSayHiClick(mainPage),
            yPercent: 0.16f);

        // Ajusta a tipografia proporcionalmente quando a janela cresce ou diminui
        void ApplyResponsiveTypography(FormigaPage p)
        {
            title.FontSize = Math.Clamp(MathF.Min(p.Width * 0.042f, p.Height * 0.068f), 22f, 54f);
            subtitle.FontSize = Math.Clamp(MathF.Min(p.Width * 0.019f, p.Height * 0.030f), 12f, 22f);
            sayHiButton.FontSize = Math.Clamp(MathF.Min(p.Width * 0.020f, p.Height * 0.032f), 13.5f, 22f);
        }

        mainPage.LayoutRecalculated += ApplyResponsiveTypography;
        ApplyResponsiveTypography(mainPage);

        // Exemplo de evento OnHover no botão
        api.OnEvent(sayHiButton, ViewEventType.OnHover, _ =>
        {
            subtitle.Text = "Pronto! Clique em \"Say HI\" para ver \"Hello User\".";
        });

        api.OnEvent(sayHiButton, ViewEventType.OnHoverExit, _ =>
        {
            subtitle.Text = "Clique no botão abaixo ou abra \"Controles\" no menu superior.";
        });

        // Botão discreto para testar a troca dinâmica de temas (Light / Glass / Dark)
        FormigaButton? themeButton = null;
        themeButton = GreetingViews.CreateThemeSwitchButton(
            api,
            mainPage,
            $"Tema: {api.Application.ThemeManager.CurrentTheme.Name}",
            onClick: () => events.HandleCycleTheme(themeButton!, subtitle));

        // Barra de ferramentas de ícones logo abaixo do menu superior
        api.CreateToolBar(mainPage, new ToolBarOptions
        {
            Y = 30f,
            Height = 40f,
            Items =
            [
                new ToolBarItem
                {
                    Id = "openControls",
                    Icon = "controls",
                    Text = "ControlPage",
                    ShowLabel = true,
                    Tooltip = "Abrir ControlPage com todos os componentes",
                    OnClick = () => events.HandleOpenControlPage(mainPage, outside: false)
                },
                new ToolBarItem
                {
                    Id = "openWorkspace",
                    Icon = "table",
                    Text = "Workspace",
                    ShowLabel = true,
                    Tooltip = "Abrir Lista, Barra Lateral, Guias e Tabela",
                    OnClick = () => events.HandleOpenWorkspaceShowcasePage(mainPage, outside: false)
                },
                new ToolBarItem
                {
                    Id = "openAdvancedKit",
                    Icon = "calendar",
                    Text = "Kit v1.2",
                    ShowLabel = true,
                    Tooltip = "Abrir ProgressBar, SplashScreen, DateTimePicker, Toast, WebBrowser e TreeView",
                    OnClick = () => events.HandleOpenAdvancedKitPage(mainPage, outside: false)
                },
                new ToolBarItem
                {
                    Id = "openCharts",
                    Icon = "controls",
                    Text = "Gráficos",
                    ShowLabel = true,
                    Tooltip = "Abrir Gráficos Interativos (Barras, Pizza, Linhas, Dispersão e Filtro)",
                    OnClick = () => events.HandleOpenChartsDashboardPage(mainPage, outside: false)
                },
                new ToolBarItem
                {
                    Id = "openTextStudio",
                    Icon = "file",
                    Text = "Text Studio",
                    ShowLabel = true,
                    Tooltip = "Abrir Editor de Textos (.txt), Animações, Opacidade e Cards",
                    OnClick = () => events.HandleOpenTextStudioPage(mainPage, outside: false)
                },
                new ToolBarItem
                {
                    Id = "sayHi",
                    Icon = "new",
                    Tooltip = "Abrir janela de saudação (Hello User)",
                    OnClick = () => events.HandleSayHiClick(mainPage)
                },
                ToolBarItem.Separator(),
                new ToolBarItem
                {
                    Id = "cycleTheme",
                    Icon = "theme",
                    Tooltip = "Alternar tema (Light / Glass / Dark)",
                    OnClick = () => events.HandleCycleTheme(themeButton!, subtitle)
                },
                new ToolBarItem
                {
                    Id = "info",
                    Icon = "info",
                    Tooltip = "Dica: clique com o botão direito para o Menu de Contexto",
                    OnClick = () => subtitle.Text = "Clique com o botão direito ou abra Controles → ControlPage!"
                }
            ]
        });

        // Menu superior da aplicação (adicionado por último para priorizar sobreposição)
        api.CreateMenuBar(mainPage, new MenuBarOptions
        {
            Y = 0f,
            Height = 30f,
            Items =
            [
                new MenuBarItem
                {
                    Text = "Arquivo",
                    Options =
                    [
                        new MenuOption
                        {
                            Text = "Abrir ControlPage (Interna)",
                            Icon = "controls",
                            OnClick = () => events.HandleOpenControlPage(mainPage, outside: false)
                        },
                        new MenuOption
                        {
                            Text = "Abrir ControlPage (Janela Externa)",
                            Icon = "open",
                            OnClick = () => events.HandleOpenControlPage(mainPage, outside: true)
                        },
                        new MenuOption
                        {
                            Text = "Abrir Text Studio (Escrever Textos .txt)",
                            Icon = "file",
                            OnClick = () => events.HandleOpenTextStudioPage(mainPage, outside: false)
                        },
                        new MenuOption
                        {
                            Text = "Abrir Saudação (Say HI)",
                            Icon = "new",
                            OnClick = () => events.HandleSayHiClick(mainPage)
                        },
                        MenuOption.Separator(),
                        new MenuOption
                        {
                            Text = "Sair",
                            Icon = "trash",
                            OnClick = () => api.StopApp()
                        }
                    ]
                },
                new MenuBarItem
                {
                    Text = "Controles",
                    Options =
                    [
                        new MenuOption
                        {
                            Text = "Abrir ControlPage",
                            Icon = "controls",
                            OnClick = () => events.HandleOpenControlPage(mainPage, outside: false)
                        },
                        new MenuOption
                        {
                            Text = "ControlPage em Janela Externa",
                            Icon = "open",
                            OnClick = () => events.HandleOpenControlPage(mainPage, outside: true)
                        },
                        MenuOption.Separator(),
                        new MenuOption
                        {
                            Text = "Abrir Workspace (Lista, Lateral, Guias e Tabela)",
                            Icon = "table",
                            OnClick = () => events.HandleOpenWorkspaceShowcasePage(mainPage, outside: false)
                        },
                        new MenuOption
                        {
                            Text = "Abrir Kit v1.2 (ProgressBar, DateTime, Toast, Web, TreeView)",
                            Icon = "calendar",
                            OnClick = () => events.HandleOpenAdvancedKitPage(mainPage, outside: false)
                        },
                        new MenuOption
                        {
                            Text = "Abrir Gráficos Interativos (Barras, Pizza, Linhas, Dispersão)",
                            Icon = "controls",
                            OnClick = () => events.HandleOpenChartsDashboardPage(mainPage, outside: false)
                        },
                        new MenuOption
                        {
                            Text = "Abrir Text Studio (Opacidade, Animações, Cards e .txt)",
                            Icon = "file",
                            OnClick = () => events.HandleOpenTextStudioPage(mainPage, outside: false)
                        }
                    ]
                },
                new MenuBarItem
                {
                    Text = "Tema",
                    Options =
                    [
                        new MenuOption
                        {
                            Text = "Light",
                            Icon = "theme",
                            OnClick = () => events.HandleSelectTheme(ThemePreset.Light, themeButton, subtitle)
                        },
                        new MenuOption
                        {
                            Text = "Glass",
                            Icon = "theme",
                            OnClick = () => events.HandleSelectTheme(ThemePreset.Glass, themeButton, subtitle)
                        },
                        new MenuOption
                        {
                            Text = "Dark",
                            Icon = "theme",
                            OnClick = () => events.HandleSelectTheme(ThemePreset.Dark, themeButton, subtitle)
                        }
                    ]
                }
            ]
        });

        // Menu de contexto ao clicar com o botão direito do mouse na janela principal
        api.CreateContextMenu(mainPage, new ContextMenuOptions
        {
            Items =
            [
                new MenuOption
                {
                    Text = "Abrir ControlPage",
                    Icon = "controls",
                    OnClick = () => events.HandleOpenControlPage(mainPage, outside: false)
                },
                new MenuOption
                {
                    Text = "Abrir Workspace (Lista, Lateral, Guias e Tabela)",
                    Icon = "table",
                    OnClick = () => events.HandleOpenWorkspaceShowcasePage(mainPage, outside: false)
                },
                new MenuOption
                {
                    Text = "Abrir Kit v1.2 (ProgressBar, DateTime, Toast, Web, TreeView)",
                    Icon = "calendar",
                    OnClick = () => events.HandleOpenAdvancedKitPage(mainPage, outside: false)
                },
                new MenuOption
                {
                    Text = "Abrir Gráficos Interativos (Barras, Pizza, Linhas, Dispersão)",
                    Icon = "controls",
                    OnClick = () => events.HandleOpenChartsDashboardPage(mainPage, outside: false)
                },
                new MenuOption
                {
                    Text = "Abrir Text Studio (Escrever Textos)",
                    Icon = "file",
                    OnClick = () => events.HandleOpenTextStudioPage(mainPage, outside: false)
                },
                new MenuOption
                {
                    Text = "Abrir Saudação (Say HI)",
                    Icon = "new",
                    OnClick = () => events.HandleSayHiClick(mainPage)
                },
                MenuOption.Separator(),
                new MenuOption
                {
                    Text = "Alternar Tema",
                    Icon = "theme",
                    OnClick = () => events.HandleCycleTheme(themeButton!, subtitle)
                },
                MenuOption.Separator(),
                new MenuOption
                {
                    Text = "Sair",
                    Icon = "trash",
                    OnClick = () => api.StopApp()
                }
            ]
        });

        return mainPage;
    }
}
