# FormigaSlider

- **Finalidade**: Controlador deslizante numérico com passos discretos (`Step`), marcações (ticks) e botões opcionais `−`/`+` (configurado por padrão na escala de 1 a 10).
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaSlider.cs`
- **Herança / Interfaces**: `public sealed class FormigaSlider : FormigaView` (herda `IDisposable`)

---

## Visão Geral

`FormigaSlider` permite ajustar um valor numérico dentro de um intervalo `[Min, Max]` com incremento configurável (`Step`).

O usuário pode interagir com o componente clicando diretamente na trilha, arrastando o marcador circular (thumb), clicando nos botões laterais `−` e `+` (quando `ShowStepButtons = true`) ou usando as setas do teclado enquanto o controle estiver focado (`CanFocus => true`). O valor é sempre ajustado automaticamente ao passo mais próximo e mantido dentro dos limites `[Min, Max]`.

---

## Tipos Auxiliares / Opções / Enums

### SliderOptions

Classe de opções passada ao construtor de `FormigaSlider` ou a `FormigaAPI.CreateSlider(page, options, parentPanel)`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| :--- | :--- | :--- | :--- |
| `Min` | `float` | `1f` | Valor mínimo da escala. |
| `Max` | `float` | `10f` | Valor máximo da escala (garantido `>= Min`). |
| `Value` | `float` | `5f` | Valor inicial (ajustado ao `Step` e limitado entre `Min` e `Max`). |
| `Step` | `float` | `1f` | Incremento de cada passo (mínimo efetivo `0.01f`). |
| `Label` | `string?` | `null` | Rótulo opcional exibido no cabeçalho acima da trilha. |
| `ShowValue` | `bool` | `true` | Exibe o valor numérico atual no cabeçalho do controle. |
| `ShowTicks` | `bool` | `true` | Exibe marcadores visuais de passo ao longo da trilha. |
| `ShowStepButtons` | `bool` | `true` | Exibe os botões laterais `−` (esquerda) e `+` (direita). |
| `X` | `float` | `0f` | Posição horizontal (`Layout.X`). |
| `Y` | `float` | `0f` | Posição vertical (`Layout.Y`). |
| `Width` | `float` | `240f` | Largura inicial (`Layout.Width`). |
| `Height` | `float` | `44f` | Altura inicial (`Layout.Height`). |
| `FontSize` | `float?` | `null` | Tamanho da fonte do rótulo e valor. |
| `AccentColor` | `FormigaColor?` | `null` | Cor da porção preenchida e do marcador (thumb). |
| `TrackColor` | `FormigaColor?` | `null` | Cor de fundo da trilha. |
| `Opacity` | `float` | `1f` | Opacidade do componente (`0f` a `1f`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no contêiner. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no contêiner. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa do controle. |
| `OnValueChanged` | `Action<float>?` | `null` | Callback disparado quando `Value` muda. |

---

## Construtores

### FormigaSlider(SliderOptions? options = null)

```csharp
public FormigaSlider(SliderOptions? options = null)
```

- **Parâmetros**:
  - `options` (`SliderOptions?`, opcional): configurações iniciais do slider. Quando `null`, cria um slider de `1` a `10`, passo `1`, com valor inicial `5`.
- **Explicação**: Garante `Max >= Min` e `Step >= 0.01f`, aplica snap/clamp ao `Value` inicial (sem disparar `OnValueChanged` na inicialização), configura exibição (`ShowValue`, `ShowTicks`, `ShowStepButtons`), cores, layout e registra `options.OnValueChanged`.
- **Como usar**:

```csharp
// Via FormigaAPI
var sliderVolume = api.CreateSlider(page, new SliderOptions
{
    Label = "Volume",
    Min = 0f,
    Max = 100f,
    Step = 5f,
    Value = 70f,
    X = 24,
    Y = 24,
    Width = 280,
    OnValueChanged = v => Console.WriteLine($"Volume: {v:0}%")
});

// Instanciação direta
var sliderNivel = new FormigaSlider(new SliderOptions
{
    Label = "Prioridade",
    Min = 1f,
    Max = 10f,
    Value = 3f
});
api.AddToPanel(panel, sliderNivel);
```

---

## Propriedades e Eventos

### Propriedades

Além das propriedades herdadas de [`FormigaView`](./FormigaView.md):

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `CanFocus` | `bool` | `true` (`override get`) | Permite receber foco de teclado e mouse. |
| `Min` | `float` | `1f` (`get; set`) | Limite inferior da escala. Ajusta `Max` se `Max < Min`, revalida `Value` e chama `Invalidate()`. |
| `Max` | `float` | `10f` (`get; set`) | Limite superior da escala (`Math.Max(Min, value)`). Revalida `Value` e chama `Invalidate()`. |
| `Step` | `float` | `1f` (`get; set`) | Tamanho do passo (`Math.Max(0.01f, value)`). Reajusta `Value` ao passo e chama `Invalidate()`. |
| `Value` | `float` | `5f` (`get; set`) | Valor atual (passa por snap no `Step` e clamp em `[Min, Max]`). Invalida e dispara `OnValueChanged` se houver alteração (`>= 0.0001f`). |
| `IntValue` | `int` | `5` (`get`) | Valor atual arredondado para `int` (`(int)MathF.Round(Value)`). Ideal para escalas inteiras como `1..10`. |
| `NormalizedValue` | `float` | `0.444...` (`get`) | Posição relativa de `Value` entre `0f` e `1f` (`(Value - Min) / (Max - Min)`, ou `0f` se `Max <= Min`). |
| `Label` | `string?` | `null` (`get; set`) | Rótulo opcional exibido acima da trilha. Chama `Invalidate()`. |
| `ShowValue` | `bool` | `true` (`get; set`) | Controla se o valor atual é exibido no cabeçalho. |
| `ShowTicks` | `bool` | `true` (`get; set`) | Controla a exibição das marcações de passo na trilha. |
| `ShowStepButtons` | `bool` | `true` (`get; set`) | Controla a exibição dos botões `−` e `+`. |
| `FontSize` | `float?` | `null` (`get; set`) | Tamanho da fonte. Chama `Invalidate()`. |
| `AccentColor` | `FormigaColor?` | `null` (`get; set`) | Cor de destaque da trilha ativa e do thumb. Chama `Invalidate()`. |
| `TrackColor` | `FormigaColor?` | `null` (`get; set`) | Cor da trilha inativa. Chama `Invalidate()`. |

### Eventos

| Evento | Tipo | Descrição |
| :--- | :--- | :--- |
| `OnValueChanged` *(oculta `FormigaView.OnValueChanged` via `new`)* | `new event Action<float>?` | Disparado sempre que `Value` é alterado, recebendo o novo valor `float`. |

---

## Métodos

### Increment

```csharp
public void Increment()
```

- **Para que serve**: Aumenta `Value` em uma unidade de `Step` (`Value = _value + _step`), respeitando o limite máximo `Max` e disparando `OnValueChanged` se houver mudança.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
slider.Increment();
```

---

### Decrement

```csharp
public void Decrement()
```

- **Para que serve**: Diminui `Value` em uma unidade de `Step` (`Value = _value - _step`), respeitando o limite mínimo `Min` e disparando `OnValueChanged` se houver mudança.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
slider.Decrement();
```

---

### GetDecrementButtonRect

```csharp
public RectF GetDecrementButtonRect()
```

- **Para que serve**: Retorna o retângulo (`22x22`) do botão lateral esquerdo `−` alinhado verticalmente ao centro da trilha. Retorna `RectF(0, 0, 0, 0)` se `ShowStepButtons` for `false`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` com a área clicável do botão `−`.
- **Como usar**:

```csharp
RectF btnMenos = slider.GetDecrementButtonRect();
```

---

### GetIncrementButtonRect

```csharp
public RectF GetIncrementButtonRect()
```

- **Para que serve**: Retorna o retângulo (`22x22`) do botão lateral direito `+` alinhado verticalmente ao centro da trilha. Retorna `RectF(0, 0, 0, 0)` se `ShowStepButtons` for `false`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` com a área clicável do botão `+`.
- **Como usar**:

```csharp
RectF btnMais = slider.GetIncrementButtonRect();
```

---

### GetTrackRect

```csharp
public RectF GetTrackRect()
```

- **Para que serve**: Retorna o retângulo da trilha deslizante (`6f` de altura, largura mínima `24f`), reservando margens laterais de `30f` quando `ShowStepButtons` é `true` ou `10f` quando `false`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` representando a trilha do slider.
- **Como usar**:

```csharp
RectF trilha = slider.GetTrackRect();
```

---

### GetThumbCenter

```csharp
public PointF GetThumbCenter()
```

- **Para que serve**: Calcula o ponto central `(X, Y)` do marcador circular deslizante (thumb) sobre a trilha conforme `NormalizedValue`.
- **Parâmetros**: Nenhum.
- **Retorno**: `PointF` com o centro atual do thumb.
- **Como usar**:

```csharp
PointF centroThumb = slider.GetThumbCenter();
```

---

### SetValueFromPointerX

```csharp
public void SetValueFromPointerX(float pointerX)
```

- **Para que serve**: Converte uma coordenada horizontal `pointerX` sobre a trilha em um valor proporcional dentro de `[Min, Max]` e o atribui à propriedade `Value` (aplicando snap ao `Step`, clamping, `Invalidate()` e `OnValueChanged`).
- **Parâmetros**:
  - `pointerX` (`float`): coordenada X do ponteiro no mesmo sistema de coordenadas de `Bounds`.
- **Retorno**: `void`.
- **Como usar**:

```csharp
slider.SetValueFromPointerX(mouseX);
```

---

### Dispose

```csharp
public override void Dispose()
```

- **Para que serve**: Remove todas as inscrições de `OnValueChanged` e chama `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
slider.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaSlider", width: 560, height: 320);

    var preview = api.CreatePanel(
        page,
        x: 24,
        y: 110,
        width: 300,
        height: 90,
        backgroundColor: FormigaColor.FromHex("#2563EB"),
        cornerRadius: 10f);

    var txtInfo = api.CreateText(page, "Opacidade: 100% (nível 10/10)", x: 24, y: 215, width: 420);

    var sliderOpacidade = api.CreateSlider(page, new SliderOptions
    {
        Label = "Opacidade do Cartão",
        Min = 1f,
        Max = 10f,
        Step = 1f,
        Value = 10f,
        ShowValue = true,
        ShowTicks = true,
        ShowStepButtons = true,
        X = 24,
        Y = 30,
        Width = 300,
        Height = 52,
        AccentColor = FormigaColor.FromHex("#38BDF8"),
        OnValueChanged = valor =>
        {
            float opacidade = valor / 10f;
            preview.Opacity = opacidade;
            txtInfo.Text = $"Opacidade: {(int)(opacidade * 100)}% (nível {(int)valor}/10)";
        }
    });

    api.CreateButton(page, "Reduzir", x: 350, y: 36, width: 90, height: 36,
        onClick: () => sliderOpacidade.Decrement());

    api.CreateButton(page, "Aumentar", x: 448, y: 36, width: 90, height: 36,
        onClick: () => sliderOpacidade.Increment());
});
```
