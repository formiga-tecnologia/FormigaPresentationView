# FormigaDateTimePicker

- **Finalidade**: Seleção interativa de data e hora com popup flutuante de calendário mensal e ajuste de hora/minuto.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaDateTimePicker.cs`
- **Herança / Interfaces**: `FormigaView` (`IDisposable`)

---

## Visão Geral

`FormigaDateTimePicker` é um componente interativo para seleção de data, hora ou data e hora combinadas. Ele exibe um campo formatado que, ao ser aberto (`IsOpen = true`), apresenta um popup flutuante posicionado automaticamente dentro dos limites da `OwnerPage`. O popup inclui grade de calendário mensal (6 semanas × 7 dias), navegação de meses, botões de ajuste de hora e minuto, atalho para a data/hora atual ("Hoje") e validação automática de limites mínimos (`MinDate`) e máximos (`MaxDate`).

Utilize `FormigaDateTimePicker` em formulários de agendamento, filtros por período, registro de eventos ou qualquer tela que demande entrada estruturada de data e/ou horário. Pode ser criado pela fachada `FormigaAPI.CreateDateTimePicker(...)` ou instanciado diretamente.

---

## Tipos Auxiliares, Opções e Enums

### `DateTimePickerMode` (enum)

Define o modo de seleção e exibição do `FormigaDateTimePicker`.

| Valor | Descrição |
| --- | --- |
| `Date` | Exibe e permite selecionar apenas a data (formato padrão `"dd/MM/yyyy"`). |
| `Time` | Exibe e permite ajustar apenas hora e minuto (formato padrão `"HH:mm"`). |
| `DateTime` | Exibe e permite selecionar data e hora simultaneamente (formato padrão `"dd/MM/yyyy HH:mm"`). |

### `DateTimePickerPopupAction` (enum)

Representa as áreas/ações clicáveis dentro do popup flutuante do `FormigaDateTimePicker`.

| Valor | Descrição |
| --- | --- |
| `None` | Nenhuma ação de controle (pode indicar célula de dia ou área vazia). |
| `PrevMonth` | Botão de navegar para o mês anterior. |
| `NextMonth` | Botão de navegar para o próximo mês. |
| `HourUp` | Botão de incrementar a hora. |
| `HourDown` | Botão de decrementar a hora. |
| `MinuteUp` | Botão de incrementar o minuto. |
| `MinuteDown` | Botão de decrementar o minuto. |
| `Today` | Botão "Hoje" (define para a data/hora atual). |
| `Confirm` | Botão de confirmar/fechar o popup. |

### `DateTimePickerOptions` (class)

Opções de configuração utilizadas na criação via `FormigaAPI.CreateDateTimePicker` ou construtor de `FormigaDateTimePicker`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Value` | `DateTime?` | `null` | Data/hora inicial. Quando `null`, usa `DateTime.Now` (limitada entre `MinDate` e `MaxDate`). |
| `Mode` | `DateTimePickerMode` | `DateTimePickerMode.DateTime` | Modo de seleção (`Date`, `Time` ou `DateTime`). |
| `Format` | `string?` | `null` | String de formatação customizada (ex.: `"yyyy-MM-dd HH:mm"`). Quando `null`, usa o formato padrão do `Mode`. |
| `MinDate` | `DateTime?` | `null` | Data/hora mínima permitida. |
| `MaxDate` | `DateTime?` | `null` | Data/hora máxima permitida. |
| `X` | `float` | `0f` | Coordenada X do componente no layout. |
| `Y` | `float` | `0f` | Coordenada Y do componente no layout. |
| `Width` | `float` | `220f` | Largura inicial do campo. |
| `Height` | `float` | `36f` | Altura inicial do campo. |
| `CornerRadius` | `float?` | `null` | Raio dos cantos arredondados (quando `null`, herda do tema). |
| `FontSize` | `float?` | `null` | Tamanho da fonte (quando `null`, herda do tema). |
| `Opacity` | `float` | `1f` | Opacidade do componente (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada do campo. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda customizada. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque (dia selecionado, foco e controles). |
| `TextColor` | `FormigaColor?` | `null` | Cor do texto exibido no campo. |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no layout. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no layout. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas do componente. |
| `OnValueChanged` | `Action<DateTime>?` | `null` | Callback inscrito automaticamente no evento `OnValueChanged`. |

---

## Construtores

### `FormigaDateTimePicker(DateTimePickerOptions? options = null)`

```csharp
public FormigaDateTimePicker(DateTimePickerOptions? options = null)
```

- **Parâmetros**:
  - `options` (`DateTimePickerOptions?`, padrão `null`): Objeto com as configurações iniciais de valor, modo, limites, estilo, layout e evento.
- **Comportamento**: Inicializa `Value` com `options?.Value ?? DateTime.Now` aplicando o clamp entre `MinDate` e `MaxDate`, define `DisplayMonth` como o primeiro dia do mês de `Value` e, caso `options` seja fornecido, aplica as configurações visuais, de layout e assina `OnValueChanged`.
- **Exemplo**:

```csharp
// Via FormigaAPI (recomendado)
var picker = api.CreateDateTimePicker(page, new DateTimePickerOptions
{
    X = 24,
    Y = 40,
    Width = 240,
    Mode = DateTimePickerMode.DateTime,
    Value = DateTime.Now,
    MinDate = DateTime.Today.AddDays(-30),
    MaxDate = DateTime.Today.AddDays(90),
    OnValueChanged = dt => Console.WriteLine($"Nova data: {dt:dd/MM/yyyy HH:mm}")
});

// Instanciação direta
var directPicker = new FormigaDateTimePicker(new DateTimePickerOptions
{
    Mode = DateTimePickerMode.Date,
    Format = "dd/MM/yyyy"
});
```

---

## Propriedades, Constantes e Eventos

### Constantes e Campos Estáticos

| Nome | Tipo | Valor / Acesso | Descrição |
| --- | --- | --- | --- |
| `PopupWidth` | `const float` | `276f` (`public`) | Largura mínima padrão do popup flutuante em pixels lógicos. |
| `WeekdayShortNames` | `static readonly string[]` | `["D", "S", "T", "Q", "Q", "S", "S"]` (`public`) | Abreviações dos dias da semana (domingo a sábado) exibidas no cabeçalho da grade do calendário. |

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `true` (`public override get`) | Indica que o seletor pode receber foco de teclado/mouse. |
| `Value` | `DateTime` | `DateTime.Now` (limitado) (`public get/set`) | Data e hora atualmente selecionadas. Ao atribuir, aplica clamp em `MinDate`/`MaxDate`, atualiza `DisplayMonth`, invalida a tela e dispara `OnValueChanged` se houver alteração. |
| `DisplayMonth` | `DateTime` | 1º dia do mês de `Value` (`public get`) | Mês atualmente exibido na grade do calendário popup. |
| `DisplayMonthTitle` | `string` | `"{MêsPt} {Ano}"` (`public get`) | Título formatado em português do mês exibido (ex.: `"Dezembro 2026"`). |
| `Mode` | `DateTimePickerMode` | `DateTimePickerMode.DateTime` (`public get/set`) | Modo de seleção (`Date`, `Time` ou `DateTime`). Invalida a visualização ao alterar. |
| `Format` | `string?` | `null` (`public get/set`) | Formato personalizado para `FormattedText`. Invalida a visualização ao alterar. |
| `MinDate` | `DateTime?` | `null` (`public get/set`) | Data/hora mínima aceita. Ao definir, reajusta `Value` sem disparar `OnValueChanged` e invalida a tela. |
| `MaxDate` | `DateTime?` | `null` (`public get/set`) | Data/hora máxima aceita. Ao definir, reajusta `Value` sem disparar `OnValueChanged` e invalida a tela. |
| `IsOpen` | `bool` | `false` (`public get/set`) | Controla se o popup flutuante está aberto. Ao abrir, sincroniza `DisplayMonth` com `Value` e reseta os índices de hover. |
| `HoveredDayIndex` | `int` | `-1` (`public get; internal set`) | Índice da célula do calendário (`0..41`) atualmente sob o ponteiro do mouse, ou `-1`. |
| `HoveredPopupAction` | `DateTimePickerPopupAction` | `DateTimePickerPopupAction.None` (`public get; internal set`) | Ação de controle do popup atualmente sob o ponteiro do mouse. |
| `CornerRadius` | `float?` | `null` (`public get/set`) | Raio de arredondamento dos cantos. |
| `FontSize` | `float?` | `null` (`public get/set`) | Tamanho da fonte do campo. |
| `BackgroundColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo do campo. |
| `BorderColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da borda do campo. |
| `AccentColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de destaque usada no calendário e controles ativos. |
| `TextColor` | `FormigaColor?` | `null` (`public get/set`) | Cor do texto. |
| `FormattedText` | `string` | Calculada (`public get`) | Texto formatado de `Value` usando `Format` (se preenchido) ou o padrão do `Mode` (`"dd/MM/yyyy"`, `"HH:mm"` ou `"dd/MM/yyyy HH:mm"`) em `CultureInfo.InvariantCulture`. |

### Eventos

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `OnValueChanged` | `Action<DateTime>?` | `public new event` | Disparado sempre que `Value` é alterado (oculta `FormigaView.OnValueChanged` com assinatura tipada em `DateTime`). |

---

## Métodos

### `GetScreenBounds`

```csharp
public RectF GetScreenBounds()
```

- **Para que serve**: Calcula o retângulo do campo em coordenadas de tela (área útil da janela), descontando o `ScrollX` e `ScrollY` de toda a cadeia de painéis pais (`ParentPanel`).
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` com a posição e tamanho efetivos do campo na tela.
- **Como usar**:

```csharp
RectF screenRect = picker.GetScreenBounds();
Console.WriteLine($"Campo na tela: X={screenRect.X}, Y={screenRect.Y}, W={screenRect.Width}, H={screenRect.Height}");
```

---

### `GetPopupScreenRect`

```csharp
public RectF GetPopupScreenRect()
```

- **Para que serve**: Calcula o retângulo de tela onde o popup flutuante será desenhado. A altura varia conforme o `Mode` (`282f` para `Date`, `126f` para `Time`, `338f` para `DateTime`) e a largura é `Math.Max(PopupWidth, Math.Min(field.Width, 320f))`. Ajusta automaticamente `X` e `Y` (abrindo acima do campo se não couber abaixo) com base nos limites da `OwnerPage`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` representando a área do popup em coordenadas de tela.
- **Como usar**:

```csharp
RectF popupRect = picker.GetPopupScreenRect();
Console.WriteLine($"Popup: {popupRect.Width}x{popupRect.Height} em ({popupRect.X}, {popupRect.Y})");
```

---

### `GetPopupControlRects`

```csharp
public (RectF PrevMonth, RectF NextMonth, RectF HourDown, RectF HourUp, RectF MinDown, RectF MinUp, RectF TodayBtn, RectF ConfirmBtn) GetPopupControlRects()
```

- **Para que serve**: Calcula e retorna os retângulos em coordenadas de tela de todos os botões interativos do popup: navegação de mês (`PrevMonth`, `NextMonth` — zerados no modo `Time`), ajuste de hora/minuto (`HourDown`, `HourUp`, `MinDown`, `MinUp` — zerados no modo `Date`), botão "Hoje" (`TodayBtn`) e botão "Confirmar" (`ConfirmBtn`).
- **Parâmetros**: Nenhum.
- **Retorno**: Tupla nomeada com os 8 `RectF` dos botões do popup.
- **Como usar**:

```csharp
var controls = picker.GetPopupControlRects();
if (controls.ConfirmBtn.Contains(mouseX, mouseY))
{
    picker.IsOpen = false;
}
```

---

### `GetCalendarDayCells`

```csharp
public (DateTime Date, RectF Rect, bool IsCurrentMonth)[] GetCalendarDayCells()
```

- **Para que serve**: Gera a grade completa de 42 células (6 semanas × 7 dias, iniciando no domingo da semana do 1º dia de `DisplayMonth`) com a data correspondente, o retângulo de tela e um booleano indicando se pertence ao mês exibido. Retorna array vazio quando `Mode == DateTimePickerMode.Time`.
- **Parâmetros**: Nenhum.
- **Retorno**: Array de tuplas `(DateTime Date, RectF Rect, bool IsCurrentMonth)` de tamanho 42 (ou 0 no modo `Time`).
- **Como usar**:

```csharp
var cells = picker.GetCalendarDayCells();
foreach (var (date, rect, isCurrentMonth) in cells)
{
    if (isCurrentMonth && date.Date == DateTime.Today)
        Console.WriteLine($"Célula de hoje em ({rect.X}, {rect.Y})");
}
```

---

### `HitTestPopup`

```csharp
public (DateTimePickerPopupAction Action, int DayCellIndex) HitTestPopup(float screenX, float screenY)
```

- **Para que serve**: Testa se uma coordenada de tela (`screenX`, `screenY`) atinge algum botão de ação ou alguma célula de dia dentro do popup aberto. Se o popup estiver fechado ou o ponto estiver fora dele, retorna `(DateTimePickerPopupAction.None, -1)`.
- **Parâmetros**:
  - `screenX` (`float`): Coordenada X em tela.
  - `screenY` (`float`): Coordenada Y em tela.
- **Retorno**: Tupla `(DateTimePickerPopupAction Action, int DayCellIndex)` indicando a ação atingida (com `DayCellIndex = -1`) ou o índice da célula do dia atingida (`0..41`, com `Action = None`).
- **Como usar**:

```csharp
var (action, dayIndex) = picker.HitTestPopup(mouseX, mouseY);
if (action == DateTimePickerPopupAction.Today)
    picker.SetToday();
else if (dayIndex >= 0)
{
    var cells = picker.GetCalendarDayCells();
    if (picker.IsDateAllowed(cells[dayIndex].Date))
        picker.SelectDatePart(cells[dayIndex].Date);
}
```

---

### `NavigateMonth`

```csharp
public void NavigateMonth(int deltaMonths)
```

- **Para que serve**: Avança ou retrocede `DisplayMonth` pela quantidade de meses especificada sem alterar `Value`, redesenhando o calendário.
- **Parâmetros**:
  - `deltaMonths` (`int`): Quantidade de meses a somar (positivo avança, negativo retrocede).
- **Retorno**: `void`.
- **Como usar**:

```csharp
picker.NavigateMonth(1);  // Próximo mês
picker.NavigateMonth(-1); // Mês anterior
```

---

### `SelectDatePart`

```csharp
public void SelectDatePart(DateTime date)
```

- **Para que serve**: Altera apenas a parte de data (`Year`, `Month`, `Day`) de `Value`, preservando `Hour`, `Minute` e `Second` atuais. Aplica validação de `MinDate`/`MaxDate`, sincroniza `DisplayMonth` e dispara `OnValueChanged` caso o valor mude.
- **Parâmetros**:
  - `date` (`DateTime`): Data cuja parte de calendário será aplicada.
- **Retorno**: `void`.
- **Como usar**:

```csharp
picker.SelectDatePart(new DateTime(2026, 12, 25));
```

---

### `AdjustHours`

```csharp
public void AdjustHours(int delta)
```

- **Para que serve**: Soma `delta` horas ao `Value` atual, aplicando validação de faixa (`MinDate`/`MaxDate`) e disparando `OnValueChanged`.
- **Parâmetros**:
  - `delta` (`int`): Quantidade de horas a adicionar ou subtrair.
- **Retorno**: `void`.
- **Como usar**:

```csharp
picker.AdjustHours(1);  // +1 hora
picker.AdjustHours(-2); // -2 horas
```

---

### `AdjustMinutes`

```csharp
public void AdjustMinutes(int delta)
```

- **Para que serve**: Soma `delta` minutos ao `Value` atual, aplicando validação de faixa (`MinDate`/`MaxDate`) e disparando `OnValueChanged`.
- **Parâmetros**:
  - `delta` (`int`): Quantidade de minutos a adicionar ou subtrair.
- **Retorno**: `void`.
- **Como usar**:

```csharp
picker.AdjustMinutes(15); // +15 minutos
picker.AdjustMinutes(-5); // -5 minutos
```

---

### `SetToday`

```csharp
public void SetToday()
```

- **Para que serve**: Define `Value` para a data e hora atuais (`DateTime.Now`, com segundos zerados), respeitando `MinDate`/`MaxDate`, atualizando `DisplayMonth` e disparando `OnValueChanged`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
picker.SetToday();
```

---

### `IsDateAllowed`

```csharp
public bool IsDateAllowed(DateTime date)
```

- **Para que serve**: Verifica se a data informada (comparando apenas `.Date`) está dentro do intervalo permitido por `MinDate` e `MaxDate`.
- **Parâmetros**:
  - `date` (`DateTime`): Data a verificar.
- **Retorno**: `bool` (`true` se permitida, `false` se anterior a `MinDate.Date` ou posterior a `MaxDate.Date`).
- **Como usar**:

```csharp
DateTime target = new(2026, 12, 31);
if (picker.IsDateAllowed(target))
{
    picker.SelectDatePart(target);
}
```

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve**: Limpa as assinaturas de `OnValueChanged` e libera os recursos herdados de `FormigaView`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
picker.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Agendamento", width: 520, height: 340);

    var lblResumo = api.CreateText(page, "Selecione uma data e hora:", x: 24, y: 20, fontSize: 16);

    var datePicker = api.CreateDateTimePicker(page, new DateTimePickerOptions
    {
        X = 24,
        Y = 64,
        Width = 240,
        Height = 38,
        Mode = DateTimePickerMode.DateTime,
        Value = DateTime.Now,
        MinDate = DateTime.Today,
        MaxDate = DateTime.Today.AddMonths(3),
        AccentColor = FormigaColor.FromHex("#2563EB"),
        OnValueChanged = dt =>
        {
            lblResumo.Text = $"Agendado para: {dt:dd/MM/yyyy 'às' HH:mm}";
        }
    });

    api.CreateButton(page, "Agora", x: 280, y: 64, width: 90, height: 38, onClick: () =>
    {
        datePicker.SetToday();
    });

    api.CreateButton(page, "+1 Hora", x: 380, y: 64, width: 100, height: 38, onClick: () =>
    {
        datePicker.AdjustHours(1);
    });
});
```
