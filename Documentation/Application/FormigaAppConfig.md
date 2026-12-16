# FormigaAppConfig

- **Finalidade:** Encapsular as configurações iniciais da aplicação Formiga (Modo Desenvolvimento, ocultamento do console, barra de título customizada e tema inicial).
- **Namespace:** `FormigaPresentationView.APIFormiga.Application`
- **Arquivo fonte:** `APIFormiga/Application/FormigaAppConfig.cs`
- **Herança / Interfaces:** `public sealed class FormigaAppConfig` (herda de `object`)

---

## Visão Geral

`FormigaAppConfig` é o objeto de configuração passado na criação da aplicação (via `new FormigaAPI(config)`, `FormigaAPI.Run(configure, config)` ou `new FormigaApplication(config: config)`).

Use esta classe quando quiser definir, logo na inicialização, comportamentos globais que afetam todas as janelas e a experiência inicial do aplicativo, evitando chamadas manuais repetitivas após construir a instância de `FormigaAPI`.

---

## Construtores

A classe utiliza o construtor padrão sem parâmetros (`new FormigaAppConfig()`), permitindo inicialização declarativa via *object initializer*.

```csharp
var config = new FormigaAppConfig
{
    DevMode = true,
    HideConsoleOnStart = false,
    HideStandartMenu = true,
    InitialTheme = ThemePreset.Dark
};
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `DevMode` | `bool` | `false` (`get; set;`) | Ativa o Modo Desenvolvimento: realce azul ao passar o mouse sobre componentes, reposicionamento por clique-e-arraste e abertura da janela externa `"DevMode"` com coordenadas ao vivo. |
| `HideConsoleOnStart` | `bool` | `true` (`get; set;`) | Quando `true`, oculta visualmente a janela do console ao chamar `StartApp()`, exibindo apenas a interface gráfica criada. |
| `HideStandartMenu` | `bool` | `false` (`get; set;`) | Quando `true`, oculta a barra de título padrão do sistema operacional nas janelas nativas (Windows, Linux e macOS), integrando os botões Minimizar, Maximizar/Restaurar e Fechar ao final da barra de menu superior (`FormigaMenuBar`) com suporte a arrastar a janela pela barra de menu. |
| `InitialTheme` | `ThemePreset?` | `null` (`get; set;`) | Define o tema global inicial da aplicação (ex.: `ThemePreset.Light`, `ThemePreset.Dark`, `ThemePreset.Glass`). Quando `null`, `FormigaApplication` aplica `ThemePreset.Light` por padrão. |

---

## Métodos

`FormigaAppConfig` não declara métodos públicos próprios além dos herdados de `System.Object`.

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

var config = new FormigaAppConfig
{
    DevMode = true,
    HideConsoleOnStart = false,
    HideStandartMenu = true,
    InitialTheme = ThemePreset.Dark
};

FormigaAPI.Run(api =>
{
    var mainPage = api.CreatePage(
        title: "Aplicação Configurada",
        width: 960,
        height: 600);

    api.CreateMenuBar(mainPage, new MenuBarOptions
    {
        Items =
        {
            new MenuBarTopItem
            {
                Label = "Arquivo",
                Items =
                {
                    new MenuBarOptionItem { Label = "Sair", OnClick = () => api.StopApp() }
                }
            }
        }
    });

    api.CreateText(mainPage, "Aplicação iniciada com tema Dark e DevMode ativo.", x: 24, y: 56);
}, config);
```
