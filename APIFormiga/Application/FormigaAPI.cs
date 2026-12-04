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
        FormigaPage? parent = null,
        bool resize = true)
    {
        return CreatePage(new PageOptions
        {
            Title = title,
            Width = width,
            Height = height,
            DisplayMode = displayMode,
            BackgroundColor = backgroundColor,
            Outside = outside,
            Parent = parent,
            Resize = resize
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
    /// Cria e adiciona um painel com opções avançadas, incluindo suporte a Overflow X e Y com barras de rolagem.
    /// </summary>
    public FormigaPanel CreatePanel(FormigaPage page, PanelOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var panel = new FormigaPanel(options);
        AttachView(page, panel, parentPanel);
        return panel;
    }

    /// <summary>Insere (ou move) um componente existente para dentro de um <see cref="FormigaPanel"/>.</summary>
    public T AddToPanel<T>(FormigaPanel panel, T child) where T : FormigaView
    {
        ArgumentNullException.ThrowIfNull(panel);
        ArgumentNullException.ThrowIfNull(child);

        panel.AddChild(child);
        if (panel.OwnerPage is not null)
        {
            Application.WindowManager.RecalculateLayout(panel.OwnerPage);
            if (!panel.OwnerPage.IsDevToolWindow)
                Application.DevModeManager.NotifySceneStructureChanged();
        }

        return child;
    }

    /// <summary>
    /// Cria e adiciona uma barra de menu superior com itens clicáveis que expandem opções individuais abaixo.
    /// </summary>
    public FormigaMenuBar CreateMenuBar(FormigaPage page, MenuBarOptions options)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var menuBar = new FormigaMenuBar(options);
        AttachView(page, menuBar, parentPanel: null);
        return menuBar;
    }

    /// <summary>
    /// Cria e adiciona uma barra de ferramentas com ícones clicáveis que executam ações.
    /// </summary>
    public FormigaToolBar CreateToolBar(FormigaPage page, ToolBarOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var toolBar = new FormigaToolBar(options);
        AttachView(page, toolBar, parentPanel);
        return toolBar;
    }

    /// <summary>
    /// Cria e adiciona um botão de opção exclusiva (RadioButton) agrupado por <see cref="RadioButtonOptions.GroupName"/>.
    /// </summary>
    public FormigaRadioButton CreateRadioButton(FormigaPage page, RadioButtonOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var radio = new FormigaRadioButton(options);
        AttachView(page, radio, parentPanel);
        return radio;
    }

    /// <summary>
    /// Cria e adiciona uma caixa de seleção booleana (CheckBox).
    /// </summary>
    public FormigaCheckBox CreateCheckBox(FormigaPage page, CheckBoxOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var checkBox = new FormigaCheckBox(options);
        AttachView(page, checkBox, parentPanel);
        return checkBox;
    }

    /// <summary>
    /// Cria e adiciona uma caixa de combinação (ComboBox) com lista suspensa selecionável.
    /// </summary>
    public FormigaComboBox CreateComboBox(FormigaPage page, ComboBoxOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var comboBox = new FormigaComboBox(options);
        AttachView(page, comboBox, parentPanel);
        return comboBox;
    }

    /// <summary>
    /// Cria e adiciona uma caixa de texto simples de linha única (<see cref="FormigaTextBox"/>).
    /// </summary>
    public FormigaTextBox CreateTextBox(FormigaPage page, InputOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var textBox = new FormigaTextBox(options);
        AttachView(page, textBox, parentPanel);
        return textBox;
    }

    /// <summary>
    /// Cria e adiciona um campo de entrada (<see cref="FormigaInput"/>) nos modos Texto, Numérico, Data ou Senha.
    /// </summary>
    public FormigaInput CreateInput(FormigaPage page, InputOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var input = new FormigaInput(options);
        AttachView(page, input, parentPanel);
        return input;
    }

    /// <summary>
    /// Cria e adiciona um controlador deslizante/numérico (padrão 1 a 10).
    /// </summary>
    public FormigaSlider CreateSlider(FormigaPage page, SliderOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var slider = new FormigaSlider(options);
        AttachView(page, slider, parentPanel);
        return slider;
    }

    /// <summary>
    /// Cria e adiciona um campo de texto prolongado multilinha (<see cref="FormigaRichBox"/>).
    /// </summary>
    public FormigaRichBox CreateRichBox(FormigaPage page, RichBoxOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var richBox = new FormigaRichBox(options);
        AttachView(page, richBox, parentPanel);
        return richBox;
    }

    /// <summary>
    /// Cria e adiciona um componente de imagem com suporte a .png e .jpg/.jpeg controlando largura, altura, escala e bordas.
    /// </summary>
    public FormigaImage CreateImage(FormigaPage page, ImageOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var image = new FormigaImage(options);
        AttachView(page, image, parentPanel);
        return image;
    }

    /// <summary>
    /// Cria e vincula um menu de contexto (botão direito do mouse) a uma janela (<see cref="FormigaPage"/>).
    /// </summary>
    public FormigaContextMenu CreateContextMenu(FormigaPage page, ContextMenuOptions options)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var menu = new FormigaContextMenu(options);
        page.ContextMenu = menu;
        return menu;
    }

    /// <summary>
    /// Cria e vincula um menu de contexto (botão direito do mouse) a um componente específico (<see cref="FormigaView"/>).
    /// </summary>
    public FormigaContextMenu CreateContextMenu(FormigaView view, ContextMenuOptions options)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(options);

        var menu = new FormigaContextMenu(options);
        view.ContextMenu = menu;
        return menu;
    }

    private void AttachView(FormigaPage page, FormigaView view, FormigaPanel? parentPanel)
    {
        if (parentPanel is not null)
        {
            parentPanel.AddChild(view);
        }
        else
        {
            page.AddView(view);
        }

        Application.WindowManager.RecalculateLayout(page);
        if (!page.IsDevToolWindow)
            Application.DevModeManager.NotifySceneStructureChanged();
    }

    /// <summary>
    /// Registra um evento (OnClick, OnRightClick, OnHover, OnFocus, etc.) em uma view existente.
    /// Retorna o ID da assinatura para remoção opcional.
    /// </summary>
    public Guid OnEvent(FormigaView view, ViewEventType eventType, Action<ViewEventArgs> handler) =>
        Application.EventManager.Subscribe(view, eventType, handler);

    /// <summary>
    /// Registra um evento de clique com o botão direito em um componente específico.
    /// Dentro do handler, utilize <c>args.ShowContextMenu(...)</c> para abrir um menu personalizado apenas para este componente.
    /// </summary>
    public Guid OnRightClick(FormigaView view, Action<ViewEventArgs> handler) =>
        OnEvent(view, ViewEventType.OnRightClick, handler);

    /// <summary>
    /// Registra um menu de contexto dinâmico disparado ao clicar com o botão direito sobre o componente informado.
    /// </summary>
    public Guid OnRightClickMenu(FormigaView view, Func<ViewEventArgs, ContextMenuOptions> menuFactory)
    {
        ArgumentNullException.ThrowIfNull(menuFactory);
        return OnEvent(view, ViewEventType.OnRightClick, args =>
        {
            ContextMenuOptions opts = menuFactory(args);
            if (opts is not null)
                args.ShowContextMenu(opts);
        });
    }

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
