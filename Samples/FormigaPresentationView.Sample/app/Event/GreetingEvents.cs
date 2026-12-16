using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Page;

namespace FormigaPresentationView.app.Event;

/// <summary>
/// Controlador de eventos do aplicativo de amostra.
/// Separa a lógica de ações (cliques e troca de tema) da definição visual das páginas.
/// </summary>
public sealed class GreetingEvents
{
    private static readonly ThemePreset[] Presets =
    [
        ThemePreset.Light,
        ThemePreset.Glass,
        ThemePreset.Dark
    ];

    private readonly FormigaAPI _api;
    private FormigaPage? _activeGreetingDialog;
    private FormigaPage? _activeControlPage;
    private FormigaPage? _activeTextStudioPage;
    private FormigaPage? _activeWorkspaceShowcasePage;
    private FormigaPage? _activeAdvancedKitPage;
    private FormigaPage? _activeChartsDashboardPage;
    private int _currentPresetIndex;

    public GreetingEvents(FormigaAPI api)
    {
        _api = api;
    }

    /// <summary>
    /// Abre a página de demonstração completa de componentes (<see cref="ControlPage"/>).
    /// </summary>
    public FormigaPage HandleOpenControlPage(FormigaPage parentPage, bool outside = false)
    {
        if (_activeControlPage is not null && !_activeControlPage.IsClosed)
        {
            if (_activeControlPage.DisplayMode == WindowDisplayMode.Minimized)
                _activeControlPage.DisplayMode = WindowDisplayMode.Normal;

            _api.UpdateView();
            return _activeControlPage;
        }

        _activeControlPage = ControlPage.Create(_api, parentPage, outside);
        return _activeControlPage;
    }

    /// <summary>
    /// Abre a página de escrita de textos (<see cref="TextStudioPage"/>) com opacidade,
    /// animações "from → to", cards arrastáveis, abertura/drag-and-drop de arquivos e exportação .txt.
    /// </summary>
    public FormigaPage HandleOpenTextStudioPage(FormigaPage parentPage, bool outside = false)
    {
        if (_activeTextStudioPage is not null && !_activeTextStudioPage.IsClosed)
        {
            if (_activeTextStudioPage.DisplayMode == WindowDisplayMode.Minimized)
                _activeTextStudioPage.DisplayMode = WindowDisplayMode.Normal;

            _api.UpdateView();
            return _activeTextStudioPage;
        }

        _activeTextStudioPage = TextStudioPage.Create(_api, parentPage, outside);
        return _activeTextStudioPage;
    }

    /// <summary>
    /// Abre a página de demonstração dos novos componentes (Lista, Barra Lateral, Guias e Visão de Tabela).
    /// </summary>
    public FormigaPage HandleOpenWorkspaceShowcasePage(FormigaPage parentPage, bool outside = false)
    {
        if (_activeWorkspaceShowcasePage is not null && !_activeWorkspaceShowcasePage.IsClosed)
        {
            if (_activeWorkspaceShowcasePage.DisplayMode == WindowDisplayMode.Minimized)
                _activeWorkspaceShowcasePage.DisplayMode = WindowDisplayMode.Normal;

            _api.UpdateView();
            return _activeWorkspaceShowcasePage;
        }

        _activeWorkspaceShowcasePage = WorkspaceShowcasePage.Create(_api, parentPage, outside);
        return _activeWorkspaceShowcasePage;
    }

    /// <summary>
    /// Abre a página de demonstração do Kit Avançado (ProgressBar, SplashScreen, DateTimePicker, Toast, WebBrowser e TreeView).
    /// </summary>
    public FormigaPage HandleOpenAdvancedKitPage(FormigaPage parentPage, bool outside = false)
    {
        if (_activeAdvancedKitPage is not null && !_activeAdvancedKitPage.IsClosed)
        {
            if (_activeAdvancedKitPage.DisplayMode == WindowDisplayMode.Minimized)
                _activeAdvancedKitPage.DisplayMode = WindowDisplayMode.Normal;

            _api.UpdateView();
            return _activeAdvancedKitPage;
        }

        _activeAdvancedKitPage = AdvancedKitPage.Create(_api, parentPage, outside);
        return _activeAdvancedKitPage;
    }

    /// <summary>
    /// Abre o painel de gráficos interativos (Barras, Pizza, Linhas, Dispersão e Filtro).
    /// </summary>
    public FormigaPage HandleOpenChartsDashboardPage(FormigaPage parentPage, bool outside = false)
    {
        if (_activeChartsDashboardPage is not null && !_activeChartsDashboardPage.IsClosed)
        {
            if (_activeChartsDashboardPage.DisplayMode == WindowDisplayMode.Minimized)
                _activeChartsDashboardPage.DisplayMode = WindowDisplayMode.Normal;

            _api.UpdateView();
            return _activeChartsDashboardPage;
        }

        _activeChartsDashboardPage = ChartsDashboardPage.Create(_api, parentPage, outside);
        return _activeChartsDashboardPage;
    }

    /// <summary>Aplica diretamente um tema escolhido pelo menu.</summary>
    public void HandleSelectTheme(ThemePreset preset, FormigaButton? themeButton, FormigaText? subtitleText)
    {
        _currentPresetIndex = Array.IndexOf(Presets, preset);
        if (_currentPresetIndex < 0) _currentPresetIndex = 0;

        _api.ThemeApp(preset);
        FormigaTheme theme = _api.Application.ThemeManager.CurrentTheme;
        if (subtitleText is not null && !subtitleText.IsDisposed)
            subtitleText.FontColor = theme.MutedTextColor;
        if (themeButton is not null && !themeButton.IsDisposed)
            themeButton.Text = $"Tema: {theme.Name}";
    }

    /// <summary>
    /// Ação do botão "Say HI": abre a tela secundária com "Hello User" e botão "OK".
    /// </summary>
    public void HandleSayHiClick(FormigaPage parentPage)
    {
        if (_activeGreetingDialog is not null && !_activeGreetingDialog.IsClosed)
        {
            // Se a tela já estiver aberta, restaura se minimizada e atualiza a exibição
            if (_activeGreetingDialog.DisplayMode == WindowDisplayMode.Minimized)
                _activeGreetingDialog.DisplayMode = WindowDisplayMode.Normal;

            _api.UpdateView();
            return;
        }

        _activeGreetingDialog = HelloUserPage.Create(_api, parentPage, OnCloseDialog);
    }

    /// <summary>
    /// Ação do botão "OK": encerra a tela "Hello User" via DeletePage.
    /// </summary>
    public void OnCloseDialog(FormigaPage dialogPage)
    {
        _api.DeletePage(dialogPage);
        if (ReferenceEquals(_activeGreetingDialog, dialogPage))
            _activeGreetingDialog = null;
    }

    /// <summary>
    /// Alterna em tempo real entre os temas Light, Glass e Dark.
    /// </summary>
    public void HandleCycleTheme(FormigaButton themeButton, FormigaText subtitleText)
    {
        _currentPresetIndex = (_currentPresetIndex + 1) % Presets.Length;
        ThemePreset preset = Presets[_currentPresetIndex];
        _api.ThemeApp(preset);

        FormigaTheme theme = _api.Application.ThemeManager.CurrentTheme;
        subtitleText.FontColor = theme.MutedTextColor;
        themeButton.Text = $"Tema: {theme.Name}";
    }
}
