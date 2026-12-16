# FormigaSplashScreen

- **Finalidade:** Tela de inicialização (*SplashScreen*) sem bordas do sistema operacional, exibindo título, subtítulo, versão, logotipo opcional, mensagem de status e barra de progresso integrada (automática ou controlada manualmente) com transição para a página principal.
- **Namespace:** `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte:** `APIFormiga/Components/FormigaSplashScreen.cs`
- **Herança / Interfaces:** `FormigaSplashScreen` (`public sealed class`, controlador que compõe uma `FormigaPage` e componentes internos)

---

## Visão Geral

`FormigaSplashScreen` encapsula a janela de boas-vindas/carregamento de uma aplicação FormigaPresentationView. Seu construtor é `internal`: a criação e vinculação ao ciclo de vida do aplicativo são realizadas através de `api.ShowSplashScreen(options)` (ou seu alias `api.CreateSplashScreen(options)`).

Ele suporta dois modos de operação:
- **Automático (`AutoAdvance = true`):** A `ProgressBar` interna avança automaticamente de `0%` a `100%` durante `DurationSeconds`. Quando atinge `100%`, se `AutoCloseOnComplete` for `true`, chama `Complete()`, fecha a janela de splash e executa `MainPageFactory` (se fornecida) para abrir a tela principal.
- **Manual (`AutoAdvance = false`):** A aplicação controla o carregamento real usando `SetProgress(percent, statusMessage)` e `SetStatus(statusMessage)` e, ao término, finaliza com `Complete()` (ou automaticamente ao atingir `100%` quando `AutoCloseOnComplete = true`).

---

## Tipos Auxiliares, Opções e Enums

### Classe `SplashScreenOptions`

Opções de criação da tela de inicialização via `api.ShowSplashScreen(options)` ou `api.CreateSplashScreen(options)`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `"Formiga Presentation View"` | Título principal exibido no splash. |
| `Subtitle` | `string` | `"Inicializando aplicação..."` | Subtítulo exibido abaixo do título. |
| `VersionText` | `string` | `"v1.2.0"` | Texto informativo da versão da aplicação. |
| `StatusText` | `string` | `"Carregando módulos..."` | Mensagem inicial de status exibida próxima à barra de progresso. |
| `Width` | `int` | `500` | Largura da janela de splash em pixels. |
| `Height` | `int` | `300` | Altura da janela de splash em pixels. |
| `DurationSeconds` | `float` | `2.2f` | Duração em segundos do avanço automático quando `AutoAdvance` for `true` (mínimo garantido: `0.2f`). |
| `AutoAdvance` | `bool` | `true` | Quando `true`, a barra de progresso avança automaticamente até `100%`. |
| `AutoCloseOnComplete` | `bool` | `true` | Quando `true`, chama `Complete()` automaticamente assim que `ProgressBar.OnCompleted` é disparado. |
| `ShowProgressBar` | `bool` | `true` | Exibe ou oculta a barra de progresso integrada. |
| `LogoPath` | `string?` | `null` | Caminho opcional em disco para imagem de logotipo (`.png`/`.jpg`). |
| `LogoBytes` | `byte[]?` | `null` | Bytes em memória opcionais para imagem de logotipo. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor inicial de fundo da tela de splash. |
| `BackgroundGradientEnd` | `FormigaColor?` | `null` | Cor final opcional para gradiente de fundo. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque (ex.: barra de progresso). |
| `TextColor` | `FormigaColor?` | `null` | Cor principal dos textos. |
| `MainPageFactory` | `Func<FormigaPage>?` | `null` | Fábrica opcional executada para criar e exibir a página principal assim que o splash concluir. |
| `OnCompleted` | `Action?` | `null` | Callback opcional inscrito no evento `OnCompleted` e executado ao finalizar o splash. |

---

## Construtores

### `FormigaSplashScreen(...)` *(internal)*

```csharp
internal FormigaSplashScreen(
    FormigaPage page,
    FormigaProgressBar progressBar,
    FormigaText titleLabel,
    FormigaText subtitleLabel,
    FormigaText statusLabel,
    FormigaImage? logoImage,
    SplashScreenOptions options,
    Action<FormigaSplashScreen> completeHandler)
```

- **Visibilidade:** `internal` — Deve ser criado exclusivamente via `api.ShowSplashScreen(options)` ou `api.CreateSplashScreen(options)`.
- **Parâmetros:** Referências aos componentes internos montados na janela de splash (`page`, `progressBar`, `titleLabel`, `subtitleLabel`, `statusLabel`, `logoImage`), `options` e o delegate `_completeHandler` da `FormigaApplication` responsável por fechar o splash e invocar `MainPageFactory`.
- **Comportamento:** Inscreve `options.OnCompleted` (se informado) e conecta `ProgressBar.OnCompleted` para invocar `Complete()` automaticamente quando `AutoCloseOnComplete` for `true`.
- **Exemplo de criação via `FormigaAPI`:**
```csharp
FormigaSplashScreen splash = api.ShowSplashScreen(new SplashScreenOptions
{
    Title = "Meu Sistema",
    Subtitle = "Carregando ambiente...",
    DurationSeconds = 2.0f,
    MainPageFactory = () => api.CreatePage("Tela Principal", 1024, 640)
});
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `Page` | `FormigaPage` | `get` | Janela sem bordas que hospeda o SplashScreen. |
| `ProgressBar` | `FormigaProgressBar` | `get` | Barra de progresso integrada ao splash. |
| `TitleLabel` | `FormigaText` | `get` | Componente de texto do título. |
| `SubtitleLabel` | `FormigaText` | `get` | Componente de texto do subtítulo. |
| `StatusLabel` | `FormigaText` | `get` | Componente de texto da mensagem de status atual. |
| `LogoImage` | `FormigaImage?` | `get` | Componente de imagem do logotipo (ou `null` se nenhum logo foi fornecido). |
| `AutoCloseOnComplete` | `bool` | `get` | Indica se o splash fecha automaticamente ao atingir `100%`. |
| `MainPageFactory` | `Func<FormigaPage>?` | `get` | Fábrica da página principal configurada nas opções. |
| `DurationSeconds` | `float` | `get` | Duração configurada em segundos (`>= 0.2f`). |
| `Progress` | `float` | `get` | Percentual atual da barra de progresso (`ProgressBar.Percentage`, de `0` a `100`). |
| `IsCompleted` | `bool` | `get` | Indica se `Complete()` já foi executado. |
| `IsClosed` | `bool` | `get` | Indica se a janela do splash já foi encerrada (`Page.IsClosed`). |

### Eventos

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `OnCompleted` | `event Action?` | Disparado após `_completeHandler(this)` ser executado dentro de `Complete()`. |

---

## Métodos

### `SetProgress`

```csharp
public void SetProgress(float percent, string? statusMessage = null)
```

- **Para que serve:** Atualiza manualmente o percentual da barra de progresso (`0..100`) e, opcionalmente, altera o texto de `StatusLabel`. Força `ProgressBar.Mode = ProgressBarMode.Determinate` e chama `ProgressBar.SetPercentage(percent, immediate: false)` (protegido contra componentes já descartados).
- **Parâmetros:**
  - `percent`: Percentual desejado (`0f` a `100f`).
  - `statusMessage`: Mensagem opcional de status; só substitui `StatusLabel.Text` se não for nula ou em branco.
- **Retorno:** `void`.
- **Como usar:**
```csharp
splash.SetProgress(45f, "Conectando ao banco de dados...");
```

---

### `SetStatus`

```csharp
public void SetStatus(string statusMessage)
```

- **Para que serve:** Atualiza apenas o texto de status exibido em `StatusLabel` sem modificar o valor ou o modo da `ProgressBar`.
- **Parâmetros:** `statusMessage` — Novo texto de status (`null` é convertido para `string.Empty`).
- **Retorno:** `void`.
- **Como usar:**
```csharp
splash.SetStatus("Verificando licenças...");
```

---

### `Complete`

```csharp
public void Complete()
```

- **Para que serve:** Finaliza o SplashScreen (de forma idempotente: chamadas repetidas são ignoradas se `_completed` já for `true`), executa o handler interno da aplicação (que fecha a janela de splash e abre a página criada por `MainPageFactory`, se configurada) e dispara `OnCompleted`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
splash.Complete();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var splash = api.ShowSplashScreen(new SplashScreenOptions
    {
        Title = "Formiga Studio",
        Subtitle = "Ambiente Desktop Multiplataforma",
        VersionText = "v1.2.0",
        StatusText = "Preparando recursos...",
        Width = 520,
        Height = 310,
        AutoAdvance = false,          // Controle manual de etapas
        AutoCloseOnComplete = true,   // Fecha automaticamente ao chegar em 100%
        BackgroundColor = FormigaColor.FromHex("#0F172A"),
        BackgroundGradientEnd = FormigaColor.FromHex("#1E293B"),
        AccentColor = FormigaColor.FromHex("#3B82F6"),
        TextColor = FormigaColor.FromHex("#F8FAFC"),
        MainPageFactory = () =>
        {
            var mainPage = api.CreatePage("Formiga Studio", width: 1000, height: 640);
            api.CreateText(mainPage, "Aplicação pronta para uso!", x: 32, y: 32, fontSize: 22f, bold: true);
            return mainPage;
        },
        OnCompleted = () => Console.WriteLine("SplashScreen finalizado com sucesso.")
    });

    // Simulação de inicialização assíncrona atualizando status e progresso
    _ = Task.Run(async () =>
    {
        await Task.Delay(500);
        splash.SetProgress(35f, "Carregando configurações...");

        await Task.Delay(500);
        splash.SetStatus("Validando plugins...");
        splash.SetProgress(75f);

        await Task.Delay(500);
        splash.SetProgress(100f, "Iniciando interface...");
        // Caso AutoCloseOnComplete fosse false, bastaria chamar splash.Complete();
    });
});
```
