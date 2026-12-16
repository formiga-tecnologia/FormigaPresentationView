using System.Text;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.Rendering;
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
    /// Indica se a DLL atual de <c>FormigaPresentationView</c> foi empacotada no modo standalone
    /// (com dependências gerenciadas e nativas embutidas para importação direta).
    /// </summary>
    public static bool IsStandaloneBundle => FormigaRuntimeResolver.HasEmbeddedDependencies;

    /// <summary>
    /// Atalho para inicializar rapidamente um novo projeto usando a DLL do Formiga:
    /// cria a instância de <see cref="FormigaAPI"/>, executa o callback de montagem das páginas/componentes
    /// e inicia automaticamente o loop principal via <see cref="StartApp"/>, liberando recursos ao encerrar.
    /// </summary>
    public static void Run(Action<FormigaAPI> configure, FormigaAppConfig? config = null)
    {
        ArgumentNullException.ThrowIfNull(configure);

        using var api = config is null ? new FormigaAPI() : new FormigaAPI(config);
        configure(api);
        api.StartApp();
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
    /// Oculta a barra de título padrão do sistema operacional nas janelas nativas (Windows, Linux e macOS),
    /// exibindo os controles Minimizar, Maximizar/Restaurar e Fechar no final da barra de menu superior
    /// (<see cref="FormigaMenuBar"/>) com arraste da janela por clique-e-arraste.
    /// Padrão: <c>false</c>.
    /// </summary>
    public bool HideStandartMenu
    {
        get => Application.HideStandartMenu;
        set => Application.HideStandartMenu = value;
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
            button.PendingOptionsClick = null;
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

        BindPendingButtonClick(child);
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
    /// Cria e adiciona uma lista de cards interativa com suporte a Drag and Drop
    /// (reordenar cards na lista ou arrastar cards para alimentar outra lista).
    /// </summary>
    public FormigaCardList CreateCardList(FormigaPage page, CardListOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var cardList = new FormigaCardList(options);
        AttachView(page, cardList, parentPanel);
        return cardList;
    }

    /// <summary>
    /// Cria e adiciona um componente para receber arquivos do PC abrindo o navegador de arquivos
    /// do sistema operacional e também aceitando Drag and Drop de arquivos diretamente do computador.
    /// </summary>
    public FormigaFilePicker CreateFilePicker(FormigaPage page, FilePickerOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var picker = new FormigaFilePicker(options);
        Application.BindFilePicker(picker);
        AttachView(page, picker, parentPanel);
        return picker;
    }

    /// <summary>
    /// Cria e adiciona um componente de lista vertical rolável (<see cref="FormigaList"/>)
    /// com suporte a seleção simples ou múltipla, ícones, subtítulos, badges e divisores.
    /// </summary>
    public FormigaList CreateList(FormigaPage page, ListOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var list = new FormigaList(options);
        AttachView(page, list, parentPanel);
        return list;
    }

    /// <summary>
    /// Cria e adiciona uma barra lateral (<see cref="FormigaSideBar"/>) que pode se fixar
    /// à esquerda, à direita ou operar em modo flutuante (arrastável pelo cabeçalho).
    /// </summary>
    public FormigaSideBar CreateSideBar(FormigaPage page, SideBarOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var sideBar = new FormigaSideBar(options);
        AttachView(page, sideBar, parentPanel);
        return sideBar;
    }

    /// <summary>Insere um componente filho dentro de uma <see cref="FormigaSideBar"/>.</summary>
    public T AddToSideBar<T>(FormigaSideBar sideBar, T child) where T : FormigaView
    {
        ArgumentNullException.ThrowIfNull(sideBar);
        ArgumentNullException.ThrowIfNull(child);

        BindPendingButtonClick(child);
        sideBar.AddChild(child);
        if (sideBar.OwnerPage is not null)
        {
            Application.WindowManager.RecalculateLayout(sideBar.OwnerPage);
            if (!sideBar.OwnerPage.IsDevToolWindow)
                Application.DevModeManager.NotifySceneStructureChanged();
        }

        return child;
    }

    /// <summary>
    /// Cria e adiciona um agrupamento de guias (<see cref="FormigaTabGroup"/>) com suporte
    /// dinâmico à orientação horizontal ou vertical.
    /// </summary>
    public FormigaTabGroup CreateTabGroup(FormigaPage page, TabGroupOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var tabGroup = new FormigaTabGroup(options);
        AttachView(page, tabGroup, parentPanel);
        return tabGroup;
    }

    /// <summary>Insere um componente filho dentro de uma guia específica pelo índice em <see cref="FormigaTabGroup"/>.</summary>
    public T AddToTab<T>(FormigaTabGroup tabGroup, int tabIndex, T child) where T : FormigaView
    {
        ArgumentNullException.ThrowIfNull(tabGroup);
        ArgumentNullException.ThrowIfNull(child);

        BindPendingButtonClick(child);
        tabGroup.AddChildToTab(tabIndex, child);
        if (tabGroup.OwnerPage is not null)
        {
            Application.WindowManager.RecalculateLayout(tabGroup.OwnerPage);
            if (!tabGroup.OwnerPage.IsDevToolWindow)
                Application.DevModeManager.NotifySceneStructureChanged();
        }

        return child;
    }

    /// <summary>Insere um componente filho dentro de uma guia específica em <see cref="FormigaTabGroup"/>.</summary>
    public T AddToTab<T>(FormigaTabGroup tabGroup, TabPageItem tab, T child) where T : FormigaView
    {
        ArgumentNullException.ThrowIfNull(tabGroup);
        ArgumentNullException.ThrowIfNull(tab);
        ArgumentNullException.ThrowIfNull(child);

        BindPendingButtonClick(child);
        tabGroup.AddChildToTab(tab, child);
        if (tabGroup.OwnerPage is not null)
        {
            Application.WindowManager.RecalculateLayout(tabGroup.OwnerPage);
            if (!tabGroup.OwnerPage.IsDevToolWindow)
                Application.DevModeManager.NotifySceneStructureChanged();
        }

        return child;
    }

    private void BindPendingButtonClick(FormigaView view)
    {
        if (view is FormigaButton { PendingOptionsClick: { } clickAction } button)
        {
            button.PendingOptionsClick = null;
            OnEvent(button, ViewEventType.OnClick, _ => clickAction());
        }
        else if (view is FormigaWebBrowser webBrowser)
        {
            Application.BindWebBrowser(webBrowser);
        }
        else if (view is FormigaFilePicker filePicker)
        {
            Application.BindFilePicker(filePicker);
        }
    }

    /// <summary>
    /// Cria e adiciona uma visão de tabela (<see cref="FormigaTableView"/>) com cores de linhas (grade)
    /// e cores de preenchimento customizáveis, ordenação por coluna e barras de rolagem.
    /// </summary>
    public FormigaTableView CreateTableView(FormigaPage page, TableViewOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var tableView = new FormigaTableView(options);
        AttachView(page, tableView, parentPanel);
        return tableView;
    }

    /// <summary>
    /// Cria e adiciona uma barra de progresso (<see cref="FormigaProgressBar"/>) que pode operar em modo
    /// automático (subindo até 100%) ou por percentual de referência.
    /// </summary>
    public FormigaProgressBar CreateProgressBar(FormigaPage page, ProgressBarOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var progressBar = new FormigaProgressBar(options);
        AttachView(page, progressBar, parentPanel);
        return progressBar;
    }

    /// <summary>
    /// Cria e exibe a tela de inicialização (<see cref="FormigaSplashScreen"/>) do programa
    /// com barra de progresso integrada e transição automática para a janela principal.
    /// </summary>
    public FormigaSplashScreen ShowSplashScreen(SplashScreenOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return Application.CreateSplashScreen(options);
    }

    /// <summary>Alias para <see cref="ShowSplashScreen"/>.</summary>
    public FormigaSplashScreen CreateSplashScreen(SplashScreenOptions options) =>
        ShowSplashScreen(options);

    /// <summary>
    /// Cria e adiciona um seletor de data e hora (<see cref="FormigaDateTimePicker"/>) com calendário popup e hora/minuto.
    /// </summary>
    public FormigaDateTimePicker CreateDateTimePicker(FormigaPage page, DateTimePickerOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var picker = new FormigaDateTimePicker(options);
        AttachView(page, picker, parentPanel);
        return picker;
    }

    /// <summary>
    /// Exibe um toast de notificação (<see cref="FormigaToast"/>) sobre a janela por X segundos
    /// e o faz desaparecer suavemente em leve opacidade.
    /// </summary>
    public FormigaToast ShowToast(FormigaPage page, ToastOptions options)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var toast = new FormigaToast(options);
        page.AddToast(toast);
        return toast;
    }

    /// <summary>Sobrecarga simplificada para exibir rapidamente um toast de notificação temporizado.</summary>
    public FormigaToast ShowToast(
        FormigaPage page,
        string message,
        ToastType type = ToastType.Info,
        float durationSeconds = 3.5f,
        string? title = null,
        ToastPosition position = ToastPosition.TopRight)
    {
        return ShowToast(page, new ToastOptions
        {
            Title = title ?? type switch
            {
                ToastType.Success => "Sucesso",
                ToastType.Warning => "Aviso",
                ToastType.Error => "Erro",
                _ => "Notificação"
            },
            Message = message,
            Type = type,
            DurationSeconds = durationSeconds,
            Position = position
        });
    }

    /// <summary>
    /// Cria e adiciona um navegador Web embarcado (<see cref="FormigaWebBrowser"/>) na posição e tamanho escolhidos.
    /// </summary>
    public FormigaWebBrowser CreateWebBrowser(FormigaPage page, WebBrowserOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var browser = new FormigaWebBrowser(options);
        Application.BindWebBrowser(browser);
        AttachView(page, browser, parentPanel);
        return browser;
    }

    /// <summary>
    /// Cria e adiciona uma visualização em árvore (<see cref="FormigaTreeView"/>) que encolhe e revela níveis ao clicar.
    /// </summary>
    public FormigaTreeView CreateTreeView(FormigaPage page, TreeViewOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var treeView = new FormigaTreeView(options);
        AttachView(page, treeView, parentPanel);
        return treeView;
    }

    /// <summary>
    /// Cria e adiciona um gráfico interativo (<see cref="FormigaChart"/>) alimentado por listas nos modos
    /// Barras, Pizza, Linhas ou Dispersão, com suporte a clique em elementos e filtro dinâmico.
    /// </summary>
    public FormigaChart CreateChart(FormigaPage page, ChartOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var chart = new FormigaChart(options);
        AttachView(page, chart, parentPanel);
        return chart;
    }

    /// <summary>
    /// Cria e adiciona um componente de filtro interativo (<see cref="FormigaChartFilter"/>)
    /// vinculado a um ou mais <see cref="FormigaChart"/> para filtrar dados em tempo real.
    /// </summary>
    public FormigaChartFilter CreateChartFilter(FormigaPage page, ChartFilterOptions options, FormigaPanel? parentPanel = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(options);

        var filter = new FormigaChartFilter(options);
        AttachView(page, filter, parentPanel);
        return filter;
    }

    /// <summary>
    /// Altera dinamicamente a opacidade de qualquer componente (0.0 = transparente, 1.0 = opaco).
    /// </summary>
    public void SetOpacity(FormigaView view, float opacity)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.Opacity = opacity;
    }

    /// <summary>
    /// Inicia uma animação básica "from → to" sobre um componente (execução única ou contínua).
    /// </summary>
    public FormigaAnimation Animate(FormigaView target, FromToAnimationOptions options)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(options);
        return Application.AnimationEngine.StartFromTo(target, options);
    }

    /// <summary>
    /// Inicia uma animação básica "from → to" customizada (sem componente alvo obrigatório).
    /// </summary>
    public FormigaAnimation Animate(FromToAnimationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return Application.AnimationEngine.StartFromTo(null, options);
    }

    /// <summary>
    /// Vincula uma animação "from → to" a um evento específico (ex.: OnClick, OnHover, OnHoverExit, OnFocus).
    /// Sempre que o evento ocorrer em <paramref name="eventSource"/> (ou no próprio <paramref name="target"/>),
    /// a animação é disparada automaticamente.
    /// </summary>
    public Guid AnimateOnEvent(
        FormigaView target,
        ViewEventType triggerEvent,
        FromToAnimationOptions options,
        FormigaView? eventSource = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(options);

        FormigaView source = eventSource ?? target;
        return OnEvent(source, triggerEvent, _ =>
        {
            if (!target.IsDisposed)
                Application.AnimationEngine.StartFromTo(target, options);
        });
    }

    /// <summary>Interrompe uma animação "from → to" ativa.</summary>
    public bool StopAnimation(FormigaAnimation animation)
    {
        ArgumentNullException.ThrowIfNull(animation);
        return Application.AnimationEngine.StopAnimation(animation.Id);
    }

    /// <summary>Interrompe todas as animações "from → to" ativas em um componente (opcionalmente filtrando por propriedade).</summary>
    public int StopAnimations(FormigaView view, AnimationProperty? property = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        return Application.AnimationEngine.StopAnimationsForView(view, property);
    }

    /// <summary>
    /// Registra um handler de Drag and Drop de arquivos do computador diretamente em uma janela (<see cref="FormigaPage"/>).
    /// </summary>
    public void OnFileDrop(FormigaPage page, Action<FileDropEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(handler);
        page.OnFileDrop += handler;
    }

    /// <summary>
    /// Habilita e registra recebimento de arquivos arrastados do PC (Drag and Drop) em um componente específico.
    /// </summary>
    public Guid OnFileDrop(FormigaView view, Action<ViewEventArgs> handler, IEnumerable<string>? acceptedExtensions = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(handler);

        view.AcceptFileDrop = true;
        if (acceptedExtensions is not null)
            view.AcceptedFileExtensions = acceptedExtensions.ToList();

        return OnEvent(view, ViewEventType.OnFileDrop, handler);
    }

    /// <summary>Abre o navegador de arquivos do sistema operacional (Abrir arquivo).</summary>
    public void OpenFileDialog(FormigaPage? ownerPage, OpenFileDialogOptions? options, Action<FileDialogResult> onResult) =>
        Application.OpenFileDialog(ownerPage, options, onResult);

    /// <summary>Abre o navegador de arquivos do sistema operacional para salvar arquivo em um local específico.</summary>
    public void SaveFileDialog(FormigaPage? ownerPage, SaveFileDialogOptions? options, Action<FileDialogResult> onResult) =>
        Application.SaveFileDialog(ownerPage, options, onResult);

    /// <summary>
    /// Exporta e salva um conteúdo de texto (padrão extensão <c>.txt</c>) abrindo o navegador de arquivos do sistema (Salvar arquivo).
    /// </summary>
    public void ExportTextFile(
        FormigaPage? ownerPage,
        string content,
        SaveFileDialogOptions? options = null,
        Action<FileExportResult>? onCompleted = null,
        Encoding? encoding = null) =>
        Application.ExportTextFile(ownerPage, content, options, onCompleted, encoding);

    /// <summary>
    /// Exporta e salva bytes em disco abrindo o navegador de arquivos do sistema (Salvar arquivo).
    /// </summary>
    public void ExportBytesFile(
        FormigaPage? ownerPage,
        byte[] data,
        SaveFileDialogOptions? options = null,
        Action<FileExportResult>? onCompleted = null) =>
        Application.ExportBytesFile(ownerPage, data, options, onCompleted);

    /// <summary>
    /// Grava diretamente um texto em um caminho específico em disco (garantindo a extensão padrão, ex.: <c>.txt</c>).
    /// </summary>
    public FileExportResult WriteTextFile(string filePath, string content, string? defaultExtension = ".txt", Encoding? encoding = null) =>
        SdlFileDialogService.WriteTextToFile(filePath, content, defaultExtension, encoding);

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

    /// <summary>Aplica um tema global personalizado à aplicação (Light, Dark, Glass ou tema customizado).</summary>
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
