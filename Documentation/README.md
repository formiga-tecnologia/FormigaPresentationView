# Documentação Técnica — FormigaPresentationView

Bem-vindo à documentação completa da arquitetura, classes, propriedades e métodos do framework **FormigaPresentationView** (`.NET 9`, `SDL3` + `SkiaSharp`).

A documentação está organizada **por finalidade (módulo)** e contém **um arquivo `.md` dedicado para cada classe**, detalhando para que serve cada classe, tipo auxiliar, propriedade, evento e método — sempre com assinaturas exatas em C# e exemplos práticos de uso.

---

## Mapa de Finalidades (Módulos)

| Finalidade / Módulo | Descrição | Documentos |
|---|---|---:|
| [1. Application](#1-application--ciclo-de-vida-configuração-e-fachada-pública) | Ponto de entrada (`FormigaAPI`), loop principal, configuração e limpeza em segundo plano | 4 |
| [2. WindowManager](#2-windowmanager--gerenciamento-de-janelas-páginas-e-host-nativo) | Hierarquia de janelas principais/internas/externas e integração nativa SDL3 | 4 |
| [3. Components](#3-components--componentes-visuais-de-interface-gráfica) | Biblioteca completa de 28 componentes visuais, containers, coleções, gráficos e feedback | 28 |
| [4. Layout](#4-layout--posicionamento-cartesiano-alinhamento-e-responsividade) | Motor de layout, configurações de geometria e tipos de medidas/alinhamento | 3 |
| [5. ThemeManager](#5-thememanager--temas-globais-cores-e-estilização) | Temas `Light`, `Dark` e `Glass`, estilização por componente e modelo de cores | 3 |
| [6. Events](#6-events--sistema-de-eventos-e-drag-and-drop) | Despacho thread-safe de eventos de interface e argumentos de clique/arraste | 2 |
| [7. InputManager](#7-inputmanager--entrada-de-mouse-teclado-foco-e-redimensionamento) | Captura e roteamento de mouse, teclado, foco, scroll, atalhos e drag-and-drop | 2 |
| [8. Rendering](#8-rendering--renderização-vetorial-2d-e-motor-de-animações) | Pipeline vetorial SkiaSharp (Z-order, componentes, gráficos) e animações/tweens | 3 |
| [9. DevTools](#9-devtools--modo-desenvolvimento-visual-e-área-de-transferência) | Inspetor visual interativo (`DevMode`) e serviço de clipboard multiplataforma | 2 |
| [10. Platform](#10-platform--abstração-multiplataforma-diálogos-e-runtime) | Adaptadores Windows/Linux/macOS, diálogos nativos de arquivo e resolução da DLL standalone | 7 |

---

## 1. Application — Ciclo de Vida, Configuração e Fachada Pública

Responsável por inicializar a aplicação, expor a API pública amigável para criação de telas/componentes/eventos/temas e gerenciar o encerramento e coleta de recursos.

- [**FormigaAPI**](Application/FormigaAPI.md) — Fachada pública principal (`FormigaAPI.Run`, criação de páginas e todos os componentes, eventos, animações, diálogos de arquivo, temas e controle de console).
- [**FormigaAppConfig**](Application/FormigaAppConfig.md) — Objeto de configuração inicial da aplicação (`DevMode`, `HideConsoleOnStart`, `HideStandartMenu`, `InitialTheme`).
- [**FormigaApplication**](Application/FormigaApplication.md) — Orquestrador interno do loop de eventos SDL3, renderização contínua, fila da thread principal e integração entre subsistemas.
- [**LifecycleCleanupService**](Application/LifecycleCleanupService.md) — Serviço de varredura em segundo plano (`LifecycleCleanupService` e `CleanupReport`) para limpar páginas descartadas, assinaturas de eventos e tweens órfãos.

---

## 2. WindowManager — Gerenciamento de Janelas, Páginas e Host Nativo

Responsável pela árvore de janelas pai/filho, janelas secundárias internas (MDI) e independentes (`Outside = true`), além da ponte de baixo nível com janelas nativas SDL3.

- [**WindowManager**](WindowManager/WindowManager.md) — Criação, fechamento em cascata, movimentação, redimensionamento, minimização/maximização e recálculo de layout das páginas.
- [**FormigaPage**](WindowManager/FormigaPage.md) — Representação de uma janela/página com hierarquia de views, janelas filhas, toasts, menu de contexto e drag-and-drop de arquivos.
- [**PageOptions**](WindowManager/PageOptions.md) — Opções de criação de páginas (`PageOptions`) e modos de exibição (`WindowDisplayMode`).
- [**NativeWindowHost**](WindowManager/NativeWindowHost.md) — Host nativo (`internal`) que encapsula a janela SDL3, superfície SkiaSharp HiDPI e hit-test para janelas sem borda (`HideStandartMenu`).

---

## 3. Components — Componentes Visuais de Interface Gráfica

Biblioteca completa de elementos de interface desenhados com SkiaSharp e integrados ao layout responsivo, temas e sistema de eventos.

### Base e Estrutura
- [**FormigaView**](Components/FormigaView.md) — Classe base abstrata de todos os componentes visuais (geometria, visibilidade, opacidade, estilo, foco, eventos diretos e descarte).
- [**FormigaPanel**](Components/FormigaPanel.md) — Container com bordas, sombra, filhos aninhados e rolagem (`OverflowMode`, `PanelOptions`).
- [**FormigaText**](Components/FormigaText.md) — Exibição de texto estático ou dinâmico com tipografia, alinhamento e `TextOptions`.
- [**FormigaButton**](Components/FormigaButton.md) — Botão clicável estilizado com suporte a foco, teclado e `ButtonOptions`.

### Entrada de Dados e Seleção
- [**FormigaInput**](Components/FormigaInput.md) — Campo de entrada de texto, senha, número, e-mail, data e busca (`FormigaInput`, `FormigaTextBox`, `InputOptions`, `InputType`).
- [**FormigaRichBox**](Components/FormigaRichBox.md) — Editor de texto multilinha com quebra automática, seleção, rolagem e `RichBoxOptions`.
- [**FormigaCheckBox**](Components/FormigaCheckBox.md) — Caixa de marcação booleana com rótulo e `CheckBoxOptions`.
- [**FormigaRadioButton**](Components/FormigaRadioButton.md) — Botão de opção exclusiva agrupado por `GroupName` e `RadioButtonOptions`.
- [**FormigaComboBox**](Components/FormigaComboBox.md) — Lista suspensa de seleção única com `ComboBoxOptions`.
- [**FormigaSlider**](Components/FormigaSlider.md) — Controle deslizante numérico com intervalo mínimo/máximo, passo e `SliderOptions`.
- [**FormigaDateTimePicker**](Components/FormigaDateTimePicker.md) — Seletor interativo de data, hora ou data e hora com popup de calendário (`DateTimePickerMode`, `DateTimePickerOptions`).
- [**FormigaFilePicker**](Components/FormigaFilePicker.md) — Seletor de arquivos integrado aos diálogos nativos e drag-and-drop (`FilePickerOptions`).

### Mídia, Progresso e Feedback
- [**FormigaImage**](Components/FormigaImage.md) — Exibição de imagens com modos de escala (`ImageScaleMode`, `ImageOptions`).
- [**FormigaProgressBar**](Components/FormigaProgressBar.md) — Barra de progresso determinada e indeterminada (`ProgressBarMode`, `ProgressBarOptions`).
- [**FormigaToast**](Components/FormigaToast.md) — Notificações flutuantes temporárias (`ToastType`, `ToastPosition`, `ToastOptions`).
- [**FormigaSplashScreen**](Components/FormigaSplashScreen.md) — Tela de carregamento inicial com barra de progresso e status (`SplashScreenOptions`).

### Coleções, Hierarquias e Dados
- [**FormigaList**](Components/FormigaList.md) — Lista rolável com seleção simples/múltipla e duplo clique (`ListItem`, `ListSelectionMode`, `ListOptions`).
- [**FormigaCardList**](Components/FormigaCardList.md) — Lista de cartões arrastáveis com reordenação e transferência entre listas (`CardItem`, `CardDropEventArgs`, `CardListOptions`).
- [**FormigaTableView**](Components/FormigaTableView.md) — Grade/tabela interativa com colunas, ordenação, edição de células e rolagem (`TableColumn`, `TableCell`, `TableRow`, `TableGridLinesVisibility`, `TableViewOptions`).
- [**FormigaTreeView**](Components/FormigaTreeView.md) — Árvore hierárquica expansível com seleção e busca (`TreeNode`, `TreeViewOptions`).

### Navegação, Menus e Espaço de Trabalho
- [**FormigaTabGroup**](Components/FormigaTabGroup.md) — Container com abas horizontais ou verticais e fechamento de guias (`TabPageItem`, `TabOrientation`, `TabGroupOptions`).
- [**FormigaSideBar**](Components/FormigaSideBar.md) — Barra lateral retrátil/acoplável com itens de navegação e conteúdo (`SideBarItem`, `SideBarDockMode`, `SideBarHeaderAction`, `SideBarOptions`).
- [**FormigaMenuBar**](Components/FormigaMenuBar.md) — Barra de menus superior com submenus e botões integrados de janela (`MenuBarItem`, `MenuOption`, `MenuBarWindowButton`, `MenuBarOptions`).
- [**FormigaToolBar**](Components/FormigaToolBar.md) — Barra de ferramentas com botões de ação rápida e ícones (`ToolBarItem`, `ToolBarOptions`).
- [**FormigaContextMenu**](Components/FormigaContextMenu.md) — Menu flutuante acionado por clique direito (`ContextMenuOptions`).

### Gráficos e Conteúdo Web
- [**FormigaChart**](Components/FormigaChart.md) — Gráficos interativos de Barras, Pizza, Linhas e Dispersão com tooltips e hit-testing (`ChartType`, `ChartDataPoint`, `ChartElementEventArgs`, `ChartElementHitRegion`, `ChartOptions`).
- [**FormigaChartFilter**](Components/FormigaChartFilter.md) — Filtro dinâmico por chips/categorias acoplável a um ou mais gráficos (`ChartFilterState`, `ChartFilterChipRect`, `ChartFilterOptions`).
- [**FormigaWebBrowser**](Components/FormigaWebBrowser.md) — Visualizador de páginas web / HTML com histórico de navegação, links clicáveis e barra de endereço (`WebBrowserOptions`, `WebDocumentBlock`, `WebLinkHitRegion`, `WebBrowserAction`, `WebBlockKind`).

---

## 4. Layout — Posicionamento Cartesiano, Alinhamento e Responsividade

Responsável por calcular a posição e o tamanho final de cada componente em resposta a coordenadas, percentuais, alinhamentos, margens e redimensionamentos de janela.

- [**LayoutEngine**](Layout/LayoutEngine.md) — Cálculo de retângulos (`CalculateBounds`) e contenção dentro do container pai (`ClampInsideParent`).
- [**LayoutConfig**](Layout/LayoutConfig.md) — Configuração de geometria por componente (`X`, `Y`, `Width`, `Height`, `WidthPercent`, `HeightPercent`, alinhamentos, limites, `Margin`, `Padding`, `AutoSize`).
- [**LayoutTypes**](Layout/LayoutTypes.md) — Tipos geométricos e enums (`PointF`, `SizeF`, `RectF`, `Thickness`, `HorizontalAlignment`, `VerticalAlignment`, `TextAlignment`).

---

## 5. ThemeManager — Temas Globais, Cores e Estilização

Responsável pela aparência global da aplicação e personalizações pontuais por componente.

- [**ThemeManager**](ThemeManager/ThemeManager.md) — Aplicação de temas globais (`ApplyAppTheme`), estilos individuais por view (`ApplyViewStyle`) e notificação `ThemeChanged`.
- [**FormigaTheme**](ThemeManager/FormigaTheme.md) — Definição completa de paleta, chrome, botões, sombras e tipografia com presets `FromPreset`.
- [**ThemeModels**](ThemeManager/ThemeModels.md) — Modelos de cor e estilo (`FormigaColor`, `ViewStyle`, `ShadowStyle`, `TypographyStyle`, `ThemePreset`, `WindowChromeStyle`).

---

## 6. Events — Sistema de Eventos e Drag-and-Drop

Responsável por inscrever, despachar e limpar assinaturas de eventos de interface sem vazamentos de memória.

- [**EventManager**](Events/EventManager.md) — Gerenciador thread-safe baseado em `WeakReference<FormigaView>` (`Subscribe`, `Unsubscribe`, `Dispatch`, `PurgeDeadSubscriptions`).
- [**ViewEvents**](Events/ViewEvents.md) — Tipos de eventos (`ViewEventType`), argumentos de evento (`ViewEventArgs` com suporte a `ShowContextMenu`) e argumentos de arraste de arquivos (`FileDropEventArgs`).

---

## 7. InputManager — Entrada de Mouse, Teclado, Foco e Redimensionamento

Responsável por interpretar eventos brutos de entrada da janela e traduzi-los em interações de componentes, janelas internas, DevMode, atalhos de teclado e drag-and-drop.

- [**InputManager**](InputManager/InputManager.md) — Roteador central de ponteiro, roda do mouse, teclado, entrada de texto, arraste de arquivos externos e redimensionamento de janelas embutidas.
- [**InputState**](InputManager/InputState.md) — Estado consolidado de hover, foco, tecla pressionada, arraste ativo e bordas de redimensionamento (`InputState`, `WindowResizeEdges`).

---

## 8. Rendering — Renderização Vetorial 2D e Motor de Animações

Responsável por desenhar toda a cena gráfica com SkiaSharp e interpolar propriedades animadas quadro a quadro.

- [**SkiaRenderer**](Rendering/SkiaRenderer.md) — Renderizador vetorial 2D completo (consolidando as 5 partes parciais de componentes, gráficos, janelas MDI, overlays, DevMode e `SkColorExtensions`).
- [**RenderContext**](Rendering/RenderContext.md) — Contexto imutável passado a cada ciclo de desenho (`Canvas`, `Theme`, `ThemeManager`, `InputState`, `DevModeManager`, limites).
- [**AnimationEngine**](Rendering/AnimationEngine.md) — Motor de animações e tweens (`AnimationEngine`, `FormigaAnimation`, `FromToAnimationOptions`, `AnimationProperty`, `AnimationEasing`).

---

## 9. DevTools — Modo Desenvolvimento Visual e Área de Transferência

Responsável pelo inspetor visual em tempo de execução (`DevMode`) e acesso multiplataforma à área de transferência.

- [**DevModeManager**](DevTools/DevModeManager.md) — Realce visual, arraste de componentes, janela externa de inspeção e copiar/colar coordenadas em C#.
- [**IClipboardService**](DevTools/IClipboardService.md) — Contrato `IClipboardService` e implementação `SdlClipboardService` com fallback em memória.

---

## 10. Platform — Abstração Multiplataforma, Diálogos e Runtime

Responsável pelas adaptações específicas de Windows, Linux e macOS, diálogos nativos de abertura/salvamento de arquivos e carregamento automático de dependências embutidas na DLL standalone.

- [**IPlatformAdapter**](Platform/IPlatformAdapter.md) — Contrato multiplataforma para nome do SO, fonte padrão e visibilidade do console.
- [**PlatformFactory**](Platform/PlatformFactory.md) — Fábrica estática que instancia o adaptador compatível com o sistema operacional atual.
- [**WinPlatform**](Platform/WinPlatform.md) — Implementação Windows com controle nativo de console via Win32 P/Invoke.
- [**LinuxPlatform**](Platform/LinuxPlatform.md) — Implementação Linux com fonte padrão `DejaVu Sans`.
- [**MacOsPlatform**](Platform/MacOsPlatform.md) — Implementação macOS com fonte padrão `Helvetica Neue`.
- [**FileDialogService**](Platform/FileDialogService.md) — Diálogos nativos de abrir/salvar arquivo e utilitários de exportação (`IFileDialogService`, `SdlFileDialogService`, `FormigaFileInfo`, `FileDialogFilter`, `OpenFileDialogOptions`, `SaveFileDialogOptions`, `FileDialogResult`, `FileExportResult`).
- [**FormigaRuntimeResolver**](Platform/FormigaRuntimeResolver.md) — Resolvedor automático (`internal static`) de assemblies gerenciados e bibliotecas nativas (`SDL3`, `SkiaSharp`) embutidos na DLL standalone.
