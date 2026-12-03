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

## CreatePanel (`FormigaAPI.CreatePanel`)
```csharp
FormigaPanel panel = api.CreatePanel(page, width: 420, height: 240,
    horizontalAlignment: HorizontalAlignment.Center,
    verticalAlignment: VerticalAlignment.Center);
```
Cria um painel/cartão decorativo com suporte a bordas arredondadas, sombra e transparência.

## OnEvent (`FormigaAPI.OnEvent`)
```csharp
Guid subId = api.OnEvent(button, ViewEventType.OnHover, args => { /* ação */ });
```
Registra eventos (`OnClick`, `OnHover`, `OnHoverExit`, `OnFocus`, `OnBlur`, `OnKeyDown`) em um componente existente com limpeza automática no descarte.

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

## startApp (`FormigaAPI.StartApp`)
```csharp
api.StartApp();
```
Inicia a aplicação , abrindo a janela principal e todas as janelas secundarias que foram criadas apartir da mesma.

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

- posição configurado po X e Y.
- Largura e altura.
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