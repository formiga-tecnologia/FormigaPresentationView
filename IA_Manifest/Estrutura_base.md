# Formiga Apresentation Preview view
## Sistema de criação de aplicação multiplataforma  com funcionamento em janelas.

O objetivo do projeto é criar um sistema de criação de aplicações multiplataforma, com funcionamento em janelas, que permita aos usuários desenvolverem aplicativos de forma intuitiva e eficiente, criando 
interfaces gráficas e funcionalidades sem a necessidade de conhecimentos avançados em programação. O sistema será projetado para ser acessível a desenvolvedores iniciantes e experientes, oferecendo uma ampla gama de recursos e ferramentas para facilitar o processo de desenvolvimento.
Criar uma API facil, e que permita criar uma aplicação com layout bonito que simule o visual do sistema operacional windowns vista ou MacOs mojave.

Usar na API configuração que funcione tanto para Windowns , linux ou MacOs para não ter conflito em outros sistemas operacionais.
Modificações em janela devem ser atualizada em tempo de xecução.
Ter dentro do projeto um sistema de ciclo de vida onde poderá ser criado uma janela principal e outras janelas secundarias que podem ser abertas dentro da janela principal ou fora dela, podendo ser movidas para fora da janela principal, e ao 
fechar a janela principal todas as janelas secundarias também serão fechadas, podendo ser criado um sistema de gerenciamento de janelas para controlar o comportamento das janelas abertas.

## Detalhes tecnicos 
Uso de bibliotecas externas:

| Biblioteca 1 | Nome do pacote NuGet  |  Para que serve  |
|--------|--------|--------|
| SDL3 1 | SDL3-CS	|	 Criar janela, receber teclado e mouse, controlar eventos
|SkiaSharp	|		SkiaSharp	|						desenhar formas, texto, imagens e elementos da interfac
|SkiaSharp nativo|	SkiaSharp.NativeAssets.Win32	|	Bibliotecas nativas do Skia para Windows


# Api basica
`Atualizar aqui sempre que num novo metodo for criado, adicionando cada nova função`

## Createpage (`FormigaAPI.CreatePage`)
```csharp
FormigaPage page = api.CreatePage(new PageOptions
{
    Title = "Minha Janela",
    Width = 800,
    Height = 540,
    DisplayMode = WindowDisplayMode.Normal,
    BackgroundColor = FormigaColor.FromHex("#F4F6FA"),
    Outside = false,
    Resize = true, // permite redimensionar pelas bordas e cantos (janelas nativas e internas)
    Parent = mainPage
});
```
Criação de uma nova janela onde poderá ser adicionado configurações basicas como Tamanho da janela, titulo , tipo de exxibição (maximizado ou minimizado) e cor de fundo da janela.)
Obs: Sempre que outra janela for chamada ela por padrão inicia dentro da janela principal não podendo ser movido fora dela para ser movido para fora usar a propriedade de `outside` que permite a janela ser movida para fora da janela principal.`

## Createbutton (`FormigaAPI.CreateButton`)
```csharp
FormigaButton button = api.CreateButton(page, new ButtonOptions
{
    Text = "Say HI",
    Width = 160,
    Height = 42,
    BackgroundColor = FormigaColor.FromHex("#0A84FF"),
    FontColor = FormigaColor.White,
    OnClick = () => { /* ação */ }
});
```
Cria um botão dentro da pagina escolhida, com as seguintes configurações: Tamanho do botão, cor de fundo, cor da fonte, texto do botão, ação ao clicar no botão (ex: abrir outra janela, executar uma função, etc.). 

## CreateText (`FormigaAPI.CreateText`)
```csharp
FormigaText text = api.CreateText(page, new TextOptions
{
    Text = "Hello World",
    FontSize = 28,
    FontColor = FormigaColor.FromHex("#1D222B"),
    TextAlignment = TextAlignment.Center,
    X = 0,
    Y = -40
});
```
Cria um novo texto estatico em tela, que pode ser modificado com as seguintes configurações: tamanho da fonte, cor da fonte, alinhamento do texto, e posição na tela.

## CreatePanel / AddToPanel (`FormigaAPI.CreatePanel` / `FormigaAPI.AddToPanel`)
```csharp
FormigaPanel panel = api.CreatePanel(page, new PanelOptions
{
    X = 16, Y = 80, Width = 400, Height = 200,
    OverflowX = OverflowMode.Auto,
    OverflowY = OverflowMode.Auto
});
api.AddToPanel(panel, button);
```
Cria um painel/cartão decorativo ou contêiner rolável com suporte a bordas arredondadas, sombra, transparência, hospedagem de filhos e Overflow X/Y com barras de rolagem interativas (`Visible`, `Hidden`, `Auto`, `Scroll`).

## CreateMenuBar (`FormigaAPI.CreateMenuBar`)
```csharp
FormigaMenuBar menuBar = api.CreateMenuBar(page, new MenuBarOptions
{
    Items =
    [
        new MenuBarItem
        {
            Text = "Controles",
            Options =
            [
                new MenuOption { Text = "Abrir ControlPage", OnClick = () => ControlPage.Create(api, page) }
            ]
        }
    ]
});
```
Cria uma barra de menu superior com textos clicáveis que expandem opções individuais em lista suspensa abaixo.

## CreateToolBar (`FormigaAPI.CreateToolBar`)
```csharp
FormigaToolBar toolBar = api.CreateToolBar(page, new ToolBarOptions
{
    Y = 30,
    Items =
    [
        new ToolBarItem { Icon = "controls", Tooltip = "Abrir ControlPage", OnClick = () => { /* ação */ } },
        ToolBarItem.Separator(),
        new ToolBarItem { Icon = "theme", Tooltip = "Alternar Tema", OnClick = () => { /* ação */ } }
    ]
});
```
Cria uma barra de ferramentas de ícones vetoriais clicáveis com tooltip e execução imediata de ações.

## CreateRadioButton (`FormigaAPI.CreateRadioButton`)
```csharp
FormigaRadioButton rb = api.CreateRadioButton(page, new RadioButtonOptions
{
    Text = "Médio", GroupName = "tamanho", IsChecked = true,
    OnChanged = selected => { /* ação */ }
});
```
Cria um botão de opção exclusiva (RadioButton) agrupado por `GroupName`.

## CreateCheckBox (`FormigaAPI.CreateCheckBox`)
```csharp
FormigaCheckBox cb = api.CreateCheckBox(page, new CheckBoxOptions
{
    Text = "Ativar notificações", IsChecked = true,
    OnChanged = isChecked => { /* ação */ }
});
```
Cria uma caixa de seleção booleana (CheckBox) com evento `OnChanged`.

## CreateComboBox (`FormigaAPI.CreateComboBox`)
```csharp
FormigaComboBox combo = api.CreateComboBox(page, new ComboBoxOptions
{
    Items = ["Opção 1", "Opção 2", "Opção 3"],
    SelectedIndex = 0,
    OnSelectionChanged = (index, item) => { /* ação */ }
});
```
Cria uma caixa de combinação (ComboBox) com lista suspensa selecionável.

## CreateTextBox / CreateInput (`FormigaAPI.CreateTextBox` / `FormigaAPI.CreateInput`)
```csharp
FormigaTextBox textBox = api.CreateTextBox(page, new InputOptions { Placeholder = "Nome..." });
FormigaInput numInput = api.CreateInput(page, new InputOptions { InputType = InputType.Numeric, Value = "42" });
FormigaInput dateInput = api.CreateInput(page, new InputOptions { InputType = InputType.Date, Value = "04/12/2026" });
FormigaInput passInput = api.CreateInput(page, new InputOptions { InputType = InputType.Password, ShowPasswordToggle = true });
```
Cria caixa de texto e campos de entrada nos modos `Text`, `Numeric` (com validação e botões de passo), `Date` (`DD/MM/AAAA`) e `Password` (mascarado com opção de revelar senha).

## CreateSlider (`FormigaAPI.CreateSlider`)
```csharp
FormigaSlider slider = api.CreateSlider(page, new SliderOptions
{
    Label = "Controlador (1 a 10)", Min = 1, Max = 10, Step = 1, Value = 5,
    OnValueChanged = value => { /* ação */ }
});
```
Cria um controlador deslizante/numérico configurável (padrão de 1 a 10) com marcas de passo, botões `−`/`+` e arraste pelo mouse.

## CreateRichBox (`FormigaAPI.CreateRichBox`)
```csharp
FormigaRichBox richBox = api.CreateRichBox(page, new RichBoxOptions
{
    Width = 360, Height = 120,
    Text = "Campo prolongado multilinha...",
    OnTextChanged = text => { /* ação */ }
});
```
Cria um campo de texto prolongado multilinha com quebra de linha, edição completa por teclado e rolagem vertical automática.

## CreateImage (`FormigaAPI.CreateImage`)
```csharp
FormigaImage img = api.CreateImage(page, new ImageOptions
{
    SourcePath = "app/Assets/formiga_badge.png", // suporta .png, .jpg, .jpeg
    Width = 160, Height = 120,
    ScaleMode = ImageScaleMode.Contain,
    CornerRadius = 10f
});
img.SetSize(200, 150);
```
Insere imagens `.png`, `.jpg` e `.jpeg` com controle dinâmico de largura, altura, modo de escala (`Contain`, `Cover`, `Stretch`, `None`), opacidade, rotação e bordas.

## CreateContextMenu / OnRightClick / OnRightClickMenu (`FormigaAPI.CreateContextMenu` / `FormigaAPI.OnRightClick`)
```csharp
// Menu de contexto da página
api.CreateContextMenu(page, new ContextMenuOptions
{
    Items =
    [
        new MenuOption { Text = "Abrir ControlPage", OnClick = () => { /* ação */ } },
        MenuOption.Separator(),
        new MenuOption { Text = "Sair", OnClick = () => api.StopApp() }
    ]
});

// Menu personalizado exclusivo de um componente via evento OnRightClick
api.OnRightClick(textBox, args =>
{
    args.ShowContextMenu(
    [
        new MenuOption { Text = "Selecionar Tudo", OnClick = () => textBox.SelectAll() },
        new MenuOption { Text = "Limpar", OnClick = () => textBox.Value = "" }
    ]);
});
```
Cria e vincula um menu de contexto flutuante exibido ao clicar com o botão direito do mouse sobre uma página (`FormigaPage`) ou componente específico (`FormigaView`). Quando o componente clicado possuir um evento `OnRightClick` que chama `args.ShowContextMenu(...)` (ou um `ContextMenu` próprio), o menu personalizado daquele componente é exibido exclusivamente em vez do menu da página.

## OnEvent (`FormigaAPI.OnEvent`)
```csharp
Guid subId = api.OnEvent(button, ViewEventType.OnHover, args => { /* ação */ });
```
Registra eventos (`OnClick`, `OnRightClick`, `OnHover`, `OnHoverExit`, `OnFocus`, `OnBlur`, `OnKeyDown`, `OnDragStart`, `OnDragOver`, `OnDrop`, `OnDragEnd`, `OnFileDrop`, `OnFileDragOver`) em um componente existente com limpeza automática no descarte.

## Opacidade por Configuração (`FormigaView.Opacity` / `FormigaAPI.SetOpacity` / `Options.Opacity`)
```csharp
// Na criação do componente via Options:
FormigaPanel panel = api.CreatePanel(page, new PanelOptions { Width = 300, Height = 160, Opacity = 0.75f });

// Ou em tempo de execução:
api.SetOpacity(panel, 0.5f);
panel.Opacity = 0.9f;
// Também pode ser combinada via ViewStyle { Opacity = 0.8f }.
```
Permite configurar a transparência/opacidade (de `0.0` a `1.0`) de qualquer componente visual (botões, textos, painéis, inputs, cards, imagens, etc.) tanto na criação por configuração quanto dinamicamente em tempo de execução.

## Sistema de Animação Básica "From → To" (`FormigaAPI.Animate` / `FormigaAPI.AnimateOnEvent`)
```csharp
// Animação contínua (loop vai-e-volta de opacidade)
FormigaAnimation pulse = api.Animate(badge, new FromToAnimationOptions
{
    Property = AnimationProperty.Opacity, // X, Y, Width, Height, Opacity, Scale, Rotation, OffsetX, OffsetY, Custom
    From = 0.35f,
    To = 1.0f,
    DurationSeconds = 1.1f,
    Easing = AnimationEasing.EaseInOutSine,
    Continuous = true,
    AutoReverse = true
});

// Animação disparada automaticamente quando ocorre um evento (ex.: OnHover, OnClick)
api.AnimateOnEvent(button, ViewEventType.OnHover, new FromToAnimationOptions
{
    Property = AnimationProperty.Scale,
    From = 1.0f,
    To = 1.08f,
    DurationSeconds = 0.18f,
    Easing = AnimationEasing.EaseOutQuad
});

// Controle em tempo de execução:
pulse.Pause();
pulse.Resume();
api.StopAnimation(pulse);
```
Sistema de interpolação "from → to" com suporte a animações únicas, disparadas por evento (`AnimateOnEvent`) ou contínuas (`Continuous = true`, `AutoReverse = true`), com diversas curvas de suavização (`Linear`, `EaseOutCubic`, `EaseInOutSine`, `BounceOut`, etc.).

## CreateCardList — Drag and Drop Alimentando Lista (`FormigaAPI.CreateCardList`)
```csharp
FormigaCardList listaOrigem = api.CreateCardList(page, new CardListOptions
{
    Title = "Ideias",
    X = 16, Y = 80, Width = 280, Height = 240,
    Cards = [ new CardItem("Card 1", "Arraste para outra lista", "Tag") ]
});

FormigaCardList listaDestino = api.CreateCardList(page, new CardListOptions
{
    Title = "Roteiro",
    X = 312, Y = 80, Width = 280, Height = 240,
    OnCardDropped = args => { /* card recebido de outra lista ou reordenado */ }
});
```
Cria listas interativas de cards com Drag and Drop nativo: reordena cards na mesma lista, transfere cards entre listas diferentes alimentando a lista destino, exibe card fantasma flutuante e linha de inserção, além de aceitar componentes externos com `IsDraggable = true`.

## Drag and Drop de Arquivos do PC (`FormigaAPI.OnFileDrop`)
```csharp
// Em uma página inteira:
api.OnFileDrop(page, args =>
{
    foreach (FormigaFileInfo file in args.Files)
    {
        string texto = file.ReadAllText();
    }
});

// Ou em um componente específico (com filtro opcional de extensão):
api.OnFileDrop(richBox, args =>
{
    richBox.Text = args.DroppedFiles[0].ReadAllText();
}, acceptedExtensions: [".txt", ".md"]);
```
Identifica automaticamente arquivos arrastados do computador (Windows, Linux e macOS via eventos `DropBegin`/`DropPosition`/`DropFile`/`DropComplete` do SDL3), expondo nome, caminho completo, extensão, tamanho e leitura do conteúdo.

## CreateFilePicker / OpenFileDialog — Receber Arquivos do PC (`FormigaAPI.CreateFilePicker` / `FormigaAPI.OpenFileDialog`)
```csharp
FormigaFilePicker picker = api.CreateFilePicker(page, new FilePickerOptions
{
    Title = "Abrir arquivo do computador",
    ButtonText = "Abrir arquivo",
    AcceptFileDrop = true,
    Filters = [ new FileDialogFilter("Arquivos de Texto (*.txt)", "txt;md") ],
    OnFileSelected = file => { editor.Text = file.ReadAllText(); }
});

// Ou abrir o navegador de arquivos diretamente por código:
api.OpenFileDialog(page, new OpenFileDialogOptions(), result =>
{
    if (result.Success && result.FirstFile is not null) { /* usar result.FirstFile */ }
});
```
Componente visual para receber arquivos do computador abrindo o navegador nativo de arquivos do sistema operacional (também aceita arrastar e soltar arquivos diretamente sobre ele).

## ExportTextFile / SaveFileDialog — Exportar e Salvar Arquivo `.txt` (`FormigaAPI.ExportTextFile` / `FormigaAPI.SaveFileDialog`)
```csharp
api.ExportTextFile(page, richBox.Text, new SaveFileDialogOptions
{
    DefaultFileName = "meu_texto.txt",
    DefaultExtension = ".txt",
    Filters = [ new FileDialogFilter("Arquivo de Texto (*.txt)", "txt") ]
}, result =>
{
    if (result.Success) { /* salvo em result.FilePath */ }
});
```
Abre o navegador nativo de "Salvar arquivo" do sistema operacional para escolher o local e salvar texto (garantindo automaticamente a extensão configurada como `.txt`) ou bytes (`ExportBytesFile`).

## deletepage (`FormigaAPI.DeletePage`)
```csharp
api.DeletePage(page);
```
Encerra a janela escolhida e todas as outras que foram chamadas apartir da mesma.

## deleteview (`FormigaAPI.DeleteView`)
```csharp
api.DeleteView(button);
```
Apaga da tela um componente esccolhido, podendo ser um botão, texto ou outro componente.

## updateview (`FormigaAPI.UpdateView`)
```csharp
api.UpdateView();
```
Força uma atualização em todas as janelas abertas, atualizando a tela com as novas configurações aplicadas.
obs: o sistema atualzia automaticamente as telas não necessitando do uso de updateview, mas ele pode existeir caso o usuario queira fazer isso manualmente

## ThemeApp / ThemeView (`FormigaAPI.ThemeApp` / `FormigaAPI.ThemeView`)
```csharp
api.ThemeApp(ThemePreset.MacOsMojaveLight); // ou MacOsMojaveDark, WindowsVistaAero, ou FormigaTheme customizado
api.ThemeView(button, new ViewStyle { CornerRadius = 12f, BackgroundColor = FormigaColor.FromHex("#2E7D32") });
```
Cria esquema de cores e estilos para aplicação, caso tenha um tema selecionado todas as janelas e componentes criados apartir do tema terão as cores e estilos aplicados automaticamente, podendo ser modificado a qualquer momento.
E deve ter um bom suporte para:
- Temas claros e escuros.
- Bordas arredondadas configuráveis.
- Sombras e transparências.
- Animações suaves.
- Transições entre janelas.
- Tipografia e ícones personalizados.

## startApp (`FormigaAPI.StartApp`) / Run (`FormigaAPI.Run`)
```csharp
api.StartApp();

// Ou atalho direto ao usar a DLL FormigaPresentationView.dll em um novo projeto:
FormigaAPI.Run(api =>
{
    FormigaPage page = api.CreatePage("Meu App", 800, 500);
    api.CreateText(page, "Rodando via DLL!");
});
```
Inicia a aplicação , abrindo a janela principal e todas as janelas secundarias que foram criadas apartir da mesma. `FormigaAPI.Run` encapsula criação, montagem, `StartApp()` e descarte automático (`Dispose`), e `FormigaAPI.IsStandaloneBundle` informa se a DLL foi empacotada no modo standalone de arquivo único.

## stopApp (`FormigaAPI.StopApp`)
```csharp
api.StopApp();
```
Encerra a aplicação, fechando todas as janelas abertas e liberando os recursos utilizados

## HideConsole/ showConsole (`FormigaAPI.HideConsole` / `FormigaAPI.ShowConsole`)
```csharp
// Por padrão api.HideConsoleOnStart = true (o console não aparece visualmente ao chamar StartApp)
api.HideConsole();
api.ShowConsole(); // Exibe o console sob demanda (também desativa HideConsoleOnStart)
```
Oculta a janela do console por padrão ao iniciar a aplicação, permitindo que somente a aplicação gráfica apareça para o usuário. Caso queira exibir o console, utilize `ShowConsole()`.

## DevMode (`FormigaAppConfig.DevMode` / `FormigaAPI.DevMode`)
```csharp
using var api = new FormigaAPI(new FormigaAppConfig { DevMode = true });
// ou:
api.DevMode = true;
```
Ativa o Modo Desenvolvimento (desativado por padrão). Quando habilitado: componentes ficam destacados em azul ao passar o mouse, podem ser reposicionados clicando e arrastando, e uma janela externa chamada `DevMode` é aberta exibindo em tempo real as posições de todos os elementos com opções para copiar, colar posições e ocultar/mostrar componentes.

# Estrutura e divisão do projeto
O Projeto deve ser escrito em diferentes niveis para evitar que apenas uma classe tenha que  gerenciar tudo em uma unica vez:

|Módulo |	Responsabilidade|
|--------|--------|--------|
|Application|	Inicialização e encerramento|
|WindowManager|	Gerenciamento das janelas
|Rendering|	Desenho com SkiaSharp
|InputManager|	Teclado, mouse e toque
|Components|	Botões, textos, caixas etc.
|Layout	|Posicionamento e organização dos componentes
|ThemeManager	|Temas e estilos
|Events	|Eventos e interações

## Sistema de coordenadas 
O sistema deve ser projetado para ter um plano cartesiano dentro do sistema com X e Y :
Posição absoluta: X e Y.

- posição configurado po X e Y (absoluto ou proporcional via `XPercent` e `YPercent`).
- Largura e altura (absoluta ou proporcional via `WidthPercent` e `HeightPercent`, além de `MinContentWidth`/`MinContentHeight` em `FormigaPanel`).
- Alinhamento horizontal e vertical.
- Margens e espaçamentos.
- Redimensionamento automático.
- Layout responsivo pelo tamanho da janela atual.


## Sistema de eventos
O Usuario pode criar algum evento em cima de alguma view existente podendo ter incialmente os ventos:
- OnClick
- OnHover
- OnFocus


## Em segundo plano
Ter em segundo plano um sistema de limpeza de lixo para não deixar eventos já disparados executando, ou instancias de outras janelas já fechadas rodando desta maneira o sistema terá uma boa
destinção para execução de ciclo de vida de cada janela/ componente.

## Estrutura do projeto
O projeto deve rodar em arquivos diferentes cada um tendo a sua responsabilidade:
App.cs = Configurações iniciais e o arquivo que vai executar todo o projeto inicialemnte
pasta: app/Page = Cada janela deve ficar dentro desta pasta inicial.
Pasta: app/View = Para cada novo componentes em tela.
pasta: app/Event = Para eventos que serão executados em cada tela ou evento.
pasta: APIFormiga = onde fica todas as classes de API do projeto.
pasta: APIFormiga / Plataform = Classes especiais para cada OS ex: win.cs, macOs.cs e Linux.cs .

# Importante
Esse projeto não deve mexer em propriedades do sistema operacional ou pastas externas nesse momento, apenas ser
um grenciador apliação proprio, caso o usuario queira criar uma modificação em sistema operacional ele deverá criar isso manualmente
e não é o escopo desse projeto.

# Documentação
- Documentar todos os métodos públicos da API.
- Mater exemplos de utilização.
- tualizar a documentação sempre que um novo método público for criado.
- Criar testes para os principais componentes e sistemas.