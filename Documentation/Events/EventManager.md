# EventManager

- **Finalidade:** Sistema de Eventos de Interface e Drag-and-Drop — centraliza o registro, despacho seguro (*thread-safe*) e limpeza de assinaturas de eventos (`OnClick`, `OnRightClick`, `OnHover`, `OnFocus`, `OnDrop`, `OnFileDrop`, etc.) vinculados a componentes (`FormigaView`).
- **Namespace:** `FormigaPresentationView.APIFormiga.Events`
- **Arquivo fonte:** `APIFormiga\Events\EventManager.cs`
- **Herança / Interfaces:** `public sealed class EventManager` (herda de `object`)

---

## Visão Geral

`EventManager` implementa o barramento central de eventos de componentes do **FormigaPresentationView**. Ele foi projetado com segurança de ciclo de vida e prevenção contra vazamentos de memória (*memory leaks*):

- Cada assinatura armazena uma `WeakReference<FormigaView>` para o componente alvo, além de seu `TargetId` (`Guid`), o `ViewEventType`, o delegado `Action<ViewEventArgs>` e a flag `IsRevoked`.
- Todas as operações de registro, revogação, despacho e purga são sincronizadas com `lock (_sync)`.
- Ao disparar eventos (`Dispatch`), os handlers elegíveis são copiados para uma lista local antes da invocação (evitando *deadlocks* e modificação concorrente caso um handler inscreva/remova outros eventos ou descarte a view).
- Se o componente alvo estiver descartado (`IsDisposed`), desabilitado (`!IsEnabled`) ou invisível (`!IsVisible`), o evento não é disparado. Durante o despacho, a propagação é interrompida imediatamente caso `target.IsDisposed` ou `args.Handled` se torne `true`.
- O serviço `LifecycleCleanupService` chama periodicamente `PurgeDeadSubscriptions()` em segundo plano para remover fisicamente assinaturas revogadas ou cujas views já foram coletadas/descartadas.

---

## Construtores

A classe utiliza o construtor padrão implícito sem parâmetros:

```csharp
public EventManager()
```

- **Parâmetros:** Nenhum.
- **Como usar:**

```csharp
using FormigaPresentationView.APIFormiga.Events;

var eventManager = new EventManager();
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `ActiveSubscriptionCount` | `int` | `0` (`get;`) | Retorna a quantidade atual de assinaturas não revogadas (`!IsRevoked`) armazenadas no gerenciador (leitura *thread-safe*). |

Esta classe não declara eventos C# nativos (`event`); o despacho ocorre via assinaturas registradas com `Subscribe` e disparadas via `Dispatch`.

---

## Métodos

### Subscribe

```csharp
public Guid Subscribe(FormigaView view, ViewEventType eventType, Action<ViewEventArgs> handler)
```

- **Para que serve:**
  Registra um callback (`handler`) para ser executado sempre que o evento especificado em `eventType` for disparado no componente `view`.
  - Valida `view` e `handler` contra `null` (`ArgumentNullException.ThrowIfNull`).
  - Se `view.IsDisposed` for `true`, não cria a assinatura e retorna `Guid.Empty`.
  - Caso contrário, cria uma assinatura com `WeakReference<FormigaView>` e retorna seu `Guid` único, que pode ser usado depois em `Unsubscribe`.

- **Parâmetros:**
  - `view` (`FormigaView`): Componente alvo ao qual o evento será vinculado.
  - `eventType` (`ViewEventType`): Tipo de evento desejado (ex.: `ViewEventType.OnClick`, `ViewEventType.OnHover`, `ViewEventType.OnDrop`).
  - `handler` (`Action<ViewEventArgs>`): Delegado executado quando o evento ocorrer.

- **Retorno:**
  - `Guid`: Identificador único da assinatura registrada, ou `Guid.Empty` se a view já estiver descartada.

- **Como usar:**

```csharp
// Via FormigaAPI (atalho recomendado)
Guid subId = api.OnEvent(botao, ViewEventType.OnHover, args =>
{
    Console.WriteLine($"Hover em {args.PointerPosition}");
});

// Ou diretamente via EventManager
Guid clickSubId = api.Application.EventManager.Subscribe(
    botao,
    ViewEventType.OnClick,
    args => Console.WriteLine("Botão clicado!"));
```

---

### Unsubscribe

```csharp
public void Unsubscribe(Guid subscriptionId)
```

- **Para que serve:**
  Revoga uma assinatura específica marcando-a como `IsRevoked = true`. A assinatura deixa imediatamente de receber novos eventos e será removida fisicamente da memória na próxima execução de `PurgeDeadSubscriptions()`.

- **Parâmetros:**
  - `subscriptionId` (`Guid`): Identificador retornado anteriormente por `Subscribe`.

- **Retorno:** `void`.

- **Como usar:**

```csharp
Guid hoverSub = api.OnEvent(botao, ViewEventType.OnHover, args =>
{
    Console.WriteLine("Executado apenas uma vez!");
    api.Application.EventManager.Unsubscribe(hoverSub);
});
```

---

### UnsubscribeAllForView

```csharp
public void UnsubscribeAllForView(Guid viewId)
```

- **Para que serve:**
  Revoga imediatamente todas as assinaturas vinculadas a um determinado componente (`TargetId == viewId`). Chamado automaticamente ao excluir uma view ou fechar uma página para garantir que nenhum evento continue sendo entregue a componentes descartados.

- **Parâmetros:**
  - `viewId` (`Guid`): Identificador único (`FormigaView.Id`) do componente cujas assinaturas serão revogadas.

- **Retorno:** `void`.

- **Como usar:**

```csharp
api.Application.EventManager.UnsubscribeAllForView(painel.Id);
```

---

### Dispatch

```csharp
public void Dispatch(FormigaView target, ViewEventArgs args)
```

- **Para que serve:**
  Dispara o evento representado por `args` para todos os handlers ativos registrados para `(target.Id, args.EventType)`.
  - Retorna imediatamente se `target.IsDisposed || !target.IsEnabled || !target.IsVisible`.
  - Durante a coleta de handlers sob `lock`, revoga automaticamente qualquer assinatura cuja `WeakReference<FormigaView>` tenha expirado ou cuja view já esteja descartada.
  - Invoca cada handler fora do `lock`, interrompendo o loop caso `target.IsDisposed` ou `args.Handled` se torne `true`.

- **Parâmetros:**
  - `target` (`FormigaView`): Componente alvo do evento.
  - `args` (`ViewEventArgs`): Dados de contexto do evento (tipo, posição do ponteiro, tecla, dados de arraste, arquivos soltos, `Handled`, etc.).

- **Retorno:** `void`.

- **Como usar:**

```csharp
var args = new ViewEventArgs
{
    EventType = ViewEventType.OnValueChanged,
    TargetView = meuComponente
};

api.Application.EventManager.Dispatch(meuComponente, args);
```

---

### PurgeDeadSubscriptions

```csharp
public int PurgeDeadSubscriptions()
```

- **Para que serve:**
  Remove fisicamente da lista interna todas as assinaturas que estejam marcadas como `IsRevoked`, cuja `WeakReference<FormigaView>` não aponte mais para um objeto vivo ou cuja view esteja com `IsDisposed == true`. É invocado periodicamente pelo `LifecycleCleanupService` em segundo plano.

- **Parâmetros:** Nenhum.

- **Retorno:**
  - `int`: Quantidade de assinaturas removidas durante a limpeza.

- **Como usar:**

```csharp
int removidas = api.Application.EventManager.PurgeDeadSubscriptions();
Console.WriteLine($"Assinaturas limpas: {removidas}");
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Events;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Gerenciamento de Eventos", width: 640, height: 360);

    var status = api.CreateText(page, "Passe o mouse ou clique no botão.", x: 24, y: 24, width: 560);
    var btnAcao = api.CreateButton(page, "Botão Interativo", x: 24, y: 80, width: 200, height: 44);

    // Registrando múltiplos eventos na mesma view
    Guid hoverId = api.OnEvent(btnAcao, ViewEventType.OnHover, args =>
    {
        status.Text = $"Hover em ({args.PointerPosition.X:0}, {args.PointerPosition.Y:0})";
    });

    api.OnEvent(btnAcao, ViewEventType.OnHoverExit, _ =>
    {
        status.Text = "Mouse saiu do botão.";
    });

    api.OnEvent(btnAcao, ViewEventType.OnClick, args =>
    {
        status.Text = $"Clique registrado às {args.Timestamp.ToLocalTime():HH:mm:ss}.";
        // Impede que outros handlers posteriores recebam este mesmo clique
        args.Handled = true;
    });

    // Botão para cancelar a assinatura de hover dinamicamente
    api.CreateButton(page, "Desativar Hover", x: 240, y: 80, width: 180, height: 44, onClick: () =>
    {
        api.Application.EventManager.Unsubscribe(hoverId);
        int purgadas = api.Application.EventManager.PurgeDeadSubscriptions();
        status.Text = $"Hover removido ({purgadas} limpa). Ativas: {api.Application.EventManager.ActiveSubscriptionCount}";
    });
});
```
