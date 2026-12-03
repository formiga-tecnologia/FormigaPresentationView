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
        ThemePreset.MacOsMojaveLight,
        ThemePreset.WindowsVistaAero,
        ThemePreset.MacOsMojaveDark
    ];

    private readonly FormigaAPI _api;
    private FormigaPage? _activeGreetingDialog;
    private int _currentPresetIndex;

    public GreetingEvents(FormigaAPI api)
    {
        _api = api;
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
    /// Alterna em tempo real entre os temas macOS Mojave Light, Windows Vista Aero e macOS Mojave Dark.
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
