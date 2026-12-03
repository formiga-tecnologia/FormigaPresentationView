using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Event;
using FormigaPresentationView.app.View;

namespace FormigaPresentationView.app.Page;

/// <summary>
/// Janela principal da aplicação de amostra.
/// Exibe "Hello World" e o botão "Say HI", além de um seletor de tema em tempo de execução.
/// </summary>
public static class MainPage
{
    public static FormigaPage Create(FormigaAPI api, GreetingEvents events)
    {
        FormigaPage mainPage = api.CreatePage(new PageOptions
        {
            Title = "Formiga Presentation View — Hello World",
            Width = 760,
            Height = 480,
            DisplayMode = WindowDisplayMode.Normal,
            Resizable = true
        });

        // Painel central elegante
        GreetingViews.CreateCenterCard(api, mainPage);

        // Texto principal "Hello World"
        GreetingViews.CreateTitleText(api, mainPage, "Hello World", offsetY: -50f);

        // Subtítulo informativo
        FormigaText subtitle = GreetingViews.CreateSubtitleText(
            api,
            mainPage,
            "Clique no botão abaixo para abrir a janela de saudação.",
            offsetY: -8f);

        // Botão principal "Say HI"
        FormigaButton sayHiButton = GreetingViews.CreatePrimaryButton(
            api,
            mainPage,
            "Say HI",
            onClick: () => events.HandleSayHiClick(mainPage),
            offsetY: 50f);

        // Exemplo de evento OnHover no botão
        api.OnEvent(sayHiButton, ViewEventType.OnHover, _ =>
        {
            subtitle.Text = "Pronto! Clique em \"Say HI\" para ver \"Hello User\".";
        });

        api.OnEvent(sayHiButton, ViewEventType.OnHoverExit, _ =>
        {
            subtitle.Text = "Clique no botão abaixo para abrir a janela de saudação.";
        });

        // Botão discreto para testar a troca dinâmica de temas (macOS Mojave / Windows Vista Aero)
        FormigaButton? themeButton = null;
        themeButton = GreetingViews.CreateThemeSwitchButton(
            api,
            mainPage,
            $"Tema: {api.Application.ThemeManager.CurrentTheme.Name}",
            onClick: () => events.HandleCycleTheme(themeButton!, subtitle));

        return mainPage;
    }
}
