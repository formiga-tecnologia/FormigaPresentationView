using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.Application;

/// <summary>
/// Fachada pública principal do framework <b>FormigaPresentationView</b>.
/// Oferece uma API simples, intuitiva e multiplataforma (Windows, Linux e macOS)
/// para criação de janelas, componentes, eventos, temas e controle do ciclo de vida.
/// </summary>
public sealed class FormigaAPI : IDisposable
{
    /// <summary>Instância interna da aplicação que coordena os módulos do framework.</summary>
    public FormigaApplication Application { get; }

    /// <summary>Cria uma nova instância da API do Formiga.</summary>
    public FormigaAPI(FormigaApplication? application = null)
    {
        Application = application ?? new FormigaApplication();
    }

    /// <summary>Cria uma nova instância da API aplicando as configurações iniciais informadas (ex.: DevMode = true).</summary>
    public FormigaAPI(FormigaAppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        Application = new FormigaApplication(config: config);
    }

    /// <summary>
    /// Ativa o Modo Desenvolvimento (<c>DevMode = true</c>):
    /// destaca componentes em azul ao passar o mouse, permite arrastar componentes para reposicioná-los
    /// e abre a janela externa "DevMode" com coordenadas ao vivo, copiar/colar e ocultar/mostrar.
    /// Padrão: <c>false</c>.
    /// </summary>
    public bool DevMode
    {
        get => Application.DevMode;
        set => Application.DevMode = value;
    }

    /// <summary>
    /// Cria uma nova janela (principal ou secundária).
    /// Por padrão, janelas secundárias abrem dentro da janela pai e ficam contidas nela;
    /// passe <c>outside: true</c> para permitir que ela seja movida para fora como janela independente.
    /// </summary>
    public FormigaPage CreatePage(PageOptions options) =>
        Application.WindowManager.CreatePage(options);

    /// <summary>Sobrecarga simplificada para criar rapidamente uma janela.</summary>
    public FormigaPage CreatePage(
        string title,
        int width = 800,
        int height = 540,
        WindowDisplayMode displayMode = WindowDisplayMode.Normal,
        FormigaColor? backgroundColor = null,
        bool outside = false,
        FormigaPage? parent = null)
    {
        return CreatePage(new PageOptions
        {
            Title = title,
            Width = width,
            Height = height,
            DisplayMode = displayMode,
            BackgroundColor = backgroundColor,
            Outside = outside,
            Parent = parent
        });
    }

    /// <summary>
    /// Cria e adiciona um botão à página informada, com tamanho, cores, texto e ação ao clicar.
    /// </summary>
    public FormigaButton CreateButton(FormigaPage page, ButtonOptions options)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var button = new FormigaButton(options);
        page.AddView(button);

        if (options.OnClick is not null)
        {
            OnEvent(button, ViewEventType.OnClick, _ => options.OnClick());
        }

        Application.WindowManager.RecalculateLayout(page);
        if (!page.IsDevToolWindow)
            Application.DevModeManager.NotifySceneStructureChanged();
        return button;
    }

    /// <summary>Sobrecarga simplificada para criar rapidamente um botão em uma página.</summary>
    public FormigaButton CreateButton(
        FormigaPage page,
        string text,
        float x = 0,
        float y = 0,
        float width = 150,
        float height = 40,
        Action? onClick = null,
        FormigaColor? backgroundColor = null,
        FormigaColor? fontColor = null,
        HorizontalAlignment horizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment verticalAlignment = VerticalAlignment.Top)
    {
        return CreateButton(page, new ButtonOptions
        {
            Text = text,
            X = x,
            Y = y,
            Width = width,
            Height = height,
            OnClick = onClick,
            BackgroundColor = backgroundColor,
            FontColor = fontColor,
            HorizontalAlignment = horizontalAlignment,
            VerticalAlignment = verticalAlignment
        });
    }

    /// <summary>
    /// Cria e adiciona um texto estático ou dinâmico à página escolhida.
    /// </summary>
    public FormigaText CreateText(FormigaPage page, TextOptions options)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var textView = new FormigaText(options);
        page.AddView(textView);
        Application.WindowManager.RecalculateLayout(page);
        if (!page.IsDevToolWindow)
            Application.DevModeManager.NotifySceneStructureChanged();
        return textView;
    }

    /// <summary>Sobrecarga simplificada para criar rapidamente um texto em tela.</summary>
    public FormigaText CreateText(
        FormigaPage page,
        string text,
        float x = 0,
        float y = 0,
        float fontSize = 18f,
        FormigaColor? fontColor = null,
        TextAlignment textAlignment = TextAlignment.Left,
        HorizontalAlignment horizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment verticalAlignment = VerticalAlignment.Top,
        float width = 340f,
        float height = 36f,
        bool bold = false)
    {
        return CreateText(page, new TextOptions
        {
            Text = text,
            X = x,
            Y = y,
            FontSize = fontSize,
            FontColor = fontColor,
            TextAlignment = textAlignment,
            HorizontalAlignment = horizontalAlignment,
            VerticalAlignment = verticalAlignment,
            Width = width,
            Height = height,
            Bold = bold
        });
    }

    /// <summary>Cria e adiciona um painel/cartão decorativo à página escolhida.</summary>
    public FormigaPanel CreatePanel(
        FormigaPage page,
        float x = 0,
        float y = 0,
        float width = 320,
        float height = 180,
        HorizontalAlignment horizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment verticalAlignment = VerticalAlignment.Top,
        FormigaColor? backgroundColor = null,
        FormigaColor? borderColor = null,
        float? cornerRadius = null)
    {
        ArgumentNullException.ThrowIfNull(page);

        var panel = new FormigaPanel(x, y, width, height)
        {
            BackgroundColor = backgroundColor,
            BorderColor = borderColor,
            CornerRadius = cornerRadius
        };
        panel.Layout.HorizontalAlignment = horizontalAlignment;
        panel.Layout.VerticalAlignment = verticalAlignment;

        page.AddView(panel);
        Application.WindowManager.RecalculateLayout(page);
        if (!page.IsDevToolWindow)
            Application.DevModeManager.NotifySceneStructureChanged();
        return panel;
    }

    /// <summary>
    /// Registra um evento (OnClick, OnHover, OnFocus, etc.) em uma view existente.
    /// Retorna o ID da assinatura para remoção opcional.
    /// </summary>
    public Guid OnEvent(FormigaView view, ViewEventType eventType, Action<ViewEventArgs> handler) =>
        Application.EventManager.Subscribe(view, eventType, handler);

    /// <summary>
    /// Encerra a janela escolhida e todas as janelas secundárias criadas a partir dela.
    /// </summary>
    public void DeletePage(FormigaPage page) =>
        Application.WindowManager.DeletePage(page);

    /// <summary>
    /// Remove um componente (botão, texto, painel, etc.) da tela e libera seus eventos.
    /// </summary>
    public bool DeleteView(FormigaView view)
    {
        bool removed = Application.WindowManager.DeleteView(view);
        if (removed)
            Application.DevModeManager.NotifySceneStructureChanged();
        return removed;
    }

    /// <summary>
    /// Força atualização imediata de layout e renderização em todas as janelas abertas.
    /// (O sistema já atualiza automaticamente em tempo de execução; use quando desejar forçar manualmente.)
    /// </summary>
    public void UpdateView() =>
        Application.UpdateView();

    /// <summary>Aplica um tema global personalizado à aplicação (claro, escuro, Vista Aero, macOS Mojave, etc.).</summary>
    public void ThemeApp(FormigaTheme theme) =>
        Application.ThemeManager.ApplyAppTheme(theme);

    /// <summary>Aplica um tema global pronto (preset) à aplicação.</summary>
    public void ThemeApp(ThemePreset preset) =>
        Application.ThemeManager.ApplyAppTheme(preset, Application.Platform.DefaultFontFamily);

    /// <summary>Aplica um estilo personalizado a um componente específico.</summary>
    public void ThemeView(FormigaView view, ViewStyle style) =>
        Application.ThemeManager.ApplyViewStyle(view, style);

    /// <summary>Aplica um estilo personalizado a uma janela específica.</summary>
    public void ThemeView(FormigaPage page, ViewStyle style)
    {
        ArgumentNullException.ThrowIfNull(page);
        page.Style = style;
        page.MarkDirty();
    }

    /// <summary>Inicia a aplicação, abre a janela principal e inicia o loop de eventos e renderização.</summary>
    public void StartApp() =>
        Application.StartApp();

    /// <summary>Encerra a aplicação, fecha todas as janelas e libera recursos nativos.</summary>
    public void StopApp() =>
        Application.StopApp();

    /// <summary>
    /// Define se o console será ocultado automaticamente ao chamar <c>StartApp()</c>.
    /// Padrão: <c>true</c> (somente a aplicação gráfica é exibida ao usuário).
    /// </summary>
    public bool HideConsoleOnStart
    {
        get => Application.HideConsoleOnStart;
        set => Application.HideConsoleOnStart = value;
    }

    /// <summary>Oculta a janela do console (comportamento padrão ao iniciar a aplicação).</summary>
    public void HideConsole() =>
        Application.HideConsole();

    /// <summary>Exibe a janela do console (desativando o ocultamento padrão ao iniciar).</summary>
    public void ShowConsole() =>
        Application.ShowConsole();

    public void Dispose() =>
        Application.Dispose();
}
