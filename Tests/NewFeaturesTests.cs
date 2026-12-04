using System.Text;
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using FormigaPresentationView.app.Event;
using FormigaPresentationView.app.Page;
using SDL3;
using SkiaSharp;
using Xunit;

namespace FormigaPresentationView.Tests;

public sealed class NewFeaturesTests
{
    private sealed class MockFileDialogService : IFileDialogService
    {
        public Func<OpenFileDialogOptions, FileDialogResult>? OnOpen { get; set; }
        public Func<SaveFileDialogOptions, FileDialogResult>? OnSave { get; set; }
        public OpenFileDialogOptions? LastOpenOptions { get; private set; }
        public SaveFileDialogOptions? LastSaveOptions { get; private set; }
        public int OpenCallCount { get; private set; }
        public int SaveCallCount { get; private set; }

        public void ShowOpenFileDialog(
            IntPtr nativeWindowHandle,
            OpenFileDialogOptions options,
            Action<FileDialogResult> onCompleted)
        {
            OpenCallCount++;
            LastOpenOptions = options;
            FileDialogResult result = OnOpen?.Invoke(options) ?? FileDialogResult.CreateCancelled();
            onCompleted(result);
        }

        public void ShowSaveFileDialog(
            IntPtr nativeWindowHandle,
            SaveFileDialogOptions options,
            Action<FileDialogResult> onCompleted)
        {
            SaveCallCount++;
            LastSaveOptions = options;
            FileDialogResult result = OnSave?.Invoke(options) ?? FileDialogResult.CreateCancelled();
            if (result.Success && result.FirstPath is not null)
                result = FileDialogResult.FromPaths([options.EnsureExtension(result.FirstPath)], result.SelectedFilterIndex);
            onCompleted(result);
        }
    }

    private static string CreateTempDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "FormigaTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void TryDeleteDir(string dir)
    {
        try
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
        catch
        {
            // Ignora erro de limpeza de diretório temporário
        }
    }

    [Fact]
    public void Opacity_ConfigurableViaOptionsAndRuntime_AffectsRenderedPixels()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage(new PageOptions
        {
            Title = "OpacityTest",
            Width = 400,
            Height = 200,
            BackgroundColor = FormigaColor.White
        });

        // Painel 100% opaco vermelho puro
        FormigaPanel opaquePanel = api.CreatePanel(page, new PanelOptions
        {
            X = 20,
            Y = 20,
            Width = 80,
            Height = 80,
            CornerRadius = 0f,
            BackgroundColor = new FormigaColor(255, 0, 0),
            BorderColor = new FormigaColor(255, 0, 0),
            Opacity = 1.0f
        });

        // Painel 50% opaco vermelho puro sobre fundo branco
        FormigaPanel semiPanel = api.CreatePanel(page, new PanelOptions
        {
            X = 140,
            Y = 20,
            Width = 80,
            Height = 80,
            CornerRadius = 0f,
            BackgroundColor = new FormigaColor(255, 0, 0),
            BorderColor = new FormigaColor(255, 0, 0),
            Opacity = 0.5f
        });

        // Painel 0% opaco (invisível)
        FormigaPanel hiddenPanel = api.CreatePanel(page, new PanelOptions
        {
            X = 260,
            Y = 20,
            Width = 80,
            Height = 80,
            CornerRadius = 0f,
            BackgroundColor = new FormigaColor(255, 0, 0),
            BorderColor = new FormigaColor(255, 0, 0),
            Opacity = 0.0f
        });

        // Testa limites e SetOpacity + composição com ViewStyle.Opacity
        api.SetOpacity(opaquePanel, 1.5f);
        Assert.Equal(1.0f, opaquePanel.Opacity);
        api.SetOpacity(hiddenPanel, -0.3f);
        Assert.Equal(0.0f, hiddenPanel.Opacity);
        Assert.Equal(0.5f, semiPanel.Opacity);

        var button = api.CreateButton(page, new ButtonOptions { Text = "Teste", X = 20, Y = 120, Opacity = 0.8f });
        api.ThemeView(button, new ViewStyle { Opacity = 0.5f });
        Assert.Equal(0.4f, button.GetEffectiveOpacity(api.Application.ThemeManager.GetViewStyle(button)), 3);

        using var surface = SKSurface.Create(new SKImageInfo(400, 200, SKColorType.Bgra8888, SKAlphaType.Premul));
        var ctx = new RenderContext
        {
            Canvas = surface.Canvas,
            Theme = api.Application.ThemeManager.CurrentTheme,
            ThemeManager = api.Application.ThemeManager,
            LogicalWidth = 400,
            LogicalHeight = 200
        };
        api.Application.Renderer.RenderRootPage(page, ctx);

        using SKBitmap bitmap = SKBitmap.FromImage(surface.Snapshot());
        SKColor pxOpaque = bitmap.GetPixel(60, 60);
        SKColor pxSemi = bitmap.GetPixel(180, 60);
        SKColor pxHidden = bitmap.GetPixel(300, 60);

        // Vermelho sólido: R=255, G=0, B=0
        Assert.Equal(255, pxOpaque.Red);
        Assert.True(pxOpaque.Green < 10 && pxOpaque.Blue < 10);

        // Vermelho 50% sobre branco: R=255, G≈127, B≈127
        Assert.Equal(255, pxSemi.Red);
        Assert.InRange(pxSemi.Green, 110, 145);
        Assert.InRange(pxSemi.Blue, 110, 145);

        // 0% opaco: permanece branco puro do fundo
        Assert.Equal(255, pxHidden.Red);
        Assert.Equal(255, pxHidden.Green);
        Assert.Equal(255, pxHidden.Blue);
    }

    [Fact]
    public void FromToAnimation_EventTriggered_InterpolatesOnClickAndCompletes()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("AnimEventTest", 800, 500);

        FormigaButton btn = api.CreateButton(page, new ButtonOptions
        {
            Text = "Animar",
            X = 20f,
            Y = 40f,
            Width = 140f,
            Height = 40f,
            Opacity = 0.25f
        });

        bool completed = false;
        api.AnimateOnEvent(btn, ViewEventType.OnClick, new FromToAnimationOptions
        {
            Property = AnimationProperty.X,
            From = 20f,
            To = 220f,
            DurationSeconds = 0.4f,
            Easing = AnimationEasing.Linear,
            OnComplete = () => completed = true
        });

        api.AnimateOnEvent(btn, ViewEventType.OnClick, new FromToAnimationOptions
        {
            Property = AnimationProperty.Opacity,
            From = 0.25f,
            To = 1.0f,
            DurationSeconds = 0.4f,
            Easing = AnimationEasing.Linear
        });

        // Antes do clique, nenhuma animação "from → to" ativa
        Assert.Equal(0, api.Application.AnimationEngine.ActiveFromToAnimationCount);

        // Dispara o evento OnClick no botão
        api.Application.InputManager.HandlePointerDown(page, btn.Bounds.CenterX, btn.Bounds.CenterY);
        api.Application.InputManager.HandlePointerUp(page, btn.Bounds.CenterX, btn.Bounds.CenterY);

        Assert.Equal(2, api.Application.AnimationEngine.ActiveFromToAnimationCount);

        // Avança metade (0.2s = 4 quadros de 0.05s)
        for (int i = 0; i < 4; i++)
            api.Application.AnimationEngine.Update(0.05f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.InRange(btn.Layout.X, 115f, 125f);
        Assert.InRange(btn.Opacity, 0.60f, 0.65f);
        Assert.False(completed);

        // Avança o restante até concluir
        for (int i = 0; i < 6; i++)
            api.Application.AnimationEngine.Update(0.05f, api.Application.WindowManager.OpenPages, 0.2f);

        Assert.Equal(220f, btn.Layout.X, 2);
        Assert.Equal(1.0f, btn.Opacity, 2);
        Assert.True(completed);
        Assert.Equal(0, api.Application.AnimationEngine.ActiveFromToAnimationCount);
    }

    [Fact]
    public void FromToAnimation_ContinuousWithAutoReverse_LoopsAndSupportsPauseResumeStop()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("AnimContinuousTest", 640, 400);
        FormigaPanel panel = api.CreatePanel(page, new PanelOptions { X = 20, Y = 20, Width = 120, Height = 60 });

        FormigaAnimation anim = api.Animate(panel, new FromToAnimationOptions
        {
            Property = AnimationProperty.Opacity,
            From = 0.2f,
            To = 1.0f,
            DurationSeconds = 0.4f,
            Easing = AnimationEasing.Linear,
            Continuous = true,
            AutoReverse = true
        });

        Assert.True(anim.IsRunning);
        Assert.Equal(0.2f, panel.Opacity, 2);

        // 0.4s -> atinge To (1.0f) e inicia reverso
        for (int i = 0; i < 4; i++)
            api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);
        Assert.Equal(1.0f, panel.Opacity, 2);
        Assert.True(anim.IsRunning);

        // +0.4s -> retorna a From (0.2f) completando 1 ciclo contínuo
        for (int i = 0; i < 4; i++)
            api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);
        Assert.Equal(0.2f, panel.Opacity, 2);
        Assert.Equal(1, anim.CompletedCycles);
        Assert.True(anim.IsRunning);

        // Pausa -> valor não muda ao avançar tempo
        anim.Pause();
        api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);
        Assert.Equal(0.2f, panel.Opacity, 2);

        // Retoma -> volta a animar
        anim.Resume();
        api.Application.AnimationEngine.Update(0.1f, api.Application.WindowManager.OpenPages, 0.2f);
        Assert.True(panel.Opacity > 0.35f);

        // Para -> sai do motor
        api.StopAnimation(anim);
        Assert.False(anim.IsRunning);
        Assert.Equal(0, api.Application.AnimationEngine.ActiveFromToAnimationCount);
    }

    [Fact]
    public void CardList_DragAndDrop_ReordersCards_FeedsTargetList_AndAcceptsDraggableViews()
    {
        using var api = new FormigaAPI();
        FormigaPage page = api.CreatePage("CardDragTest", 800, 500);

        int reorderCount = 0;
        CardDropEventArgs? lastDrop = null;
        bool viewDropEventFired = false;

        FormigaCardList sourceList = api.CreateCardList(page, new CardListOptions
        {
            Title = "Origem",
            X = 20,
            Y = 20,
            Width = 240,
            Height = 300,
            CardHeight = 54,
            CardSpacing = 8,
            Cards =
            [
                new CardItem("Card A", "Primeiro"),
                new CardItem("Card B", "Segundo"),
                new CardItem("Card C", "Terceiro")
            ],
            OnCardReordered = _ => reorderCount++
        });

        FormigaCardList targetList = api.CreateCardList(page, new CardListOptions
        {
            Title = "Destino",
            X = 300,
            Y = 20,
            Width = 240,
            Height = 300,
            CardHeight = 54,
            CardSpacing = 8,
            OnCardDropped = args => lastDrop = args
        });

        api.OnEvent(targetList, ViewEventType.OnDrop, _ => viewDropEventFired = true);

        // 1. Reordena Card A (índice 0) para depois de Card C (índice 2) na mesma lista
        RectF cardARect = sourceList.GetCardRect(0);
        RectF cardCRect = sourceList.GetCardRect(2);
        api.Application.InputManager.HandlePointerDown(page, cardARect.CenterX, cardARect.CenterY);
        api.Application.InputManager.HandlePointerMove(page, cardCRect.CenterX, cardCRect.Bottom + 4f);
        api.Application.InputManager.HandlePointerUp(page, cardCRect.CenterX, cardCRect.Bottom + 4f);

        Assert.Equal(1, reorderCount);
        Assert.Equal("Card B", sourceList.Cards[0].Title);
        Assert.Equal("Card C", sourceList.Cards[1].Title);
        Assert.Equal("Card A", sourceList.Cards[2].Title);

        // 2. Arrasta "Card B" (agora índice 0 da lista Origem) para alimentar a lista Destino
        RectF cardBRect = sourceList.GetCardRect(0);
        api.Application.InputManager.HandlePointerDown(page, cardBRect.CenterX, cardBRect.CenterY);
        api.Application.InputManager.HandlePointerMove(page, targetList.Bounds.CenterX, targetList.Bounds.CenterY);
        Assert.True(api.Application.InputManager.State.IsDraggingItem);
        Assert.True(targetList.IsDragOver);
        api.Application.InputManager.HandlePointerUp(page, targetList.Bounds.CenterX, targetList.Bounds.CenterY);

        Assert.False(api.Application.InputManager.State.IsDraggingItem);
        Assert.False(targetList.IsDragOver);
        Assert.Equal(2, sourceList.Cards.Count);
        Assert.Single(targetList.Cards);
        Assert.Equal("Card B", targetList.Cards[0].Title);
        Assert.NotNull(lastDrop);
        Assert.False(lastDrop!.IsSameList);
        Assert.Same(sourceList, lastDrop.SourceList);
        Assert.Same(targetList, lastDrop.TargetList);
        Assert.True(viewDropEventFired);

        // 3. Arrasta um botão genérico (IsDraggable = true) para dentro da lista Destino
        FormigaButton draggableBtn = api.CreateButton(page, new ButtonOptions
        {
            Text = "Bloco Extra",
            X = 20,
            Y = 350,
            Width = 150,
            Height = 36
        });
        draggableBtn.IsDraggable = true;
        draggableBtn.DragData = "Texto do Bloco Extra";

        api.Application.InputManager.HandlePointerDown(page, draggableBtn.Bounds.CenterX, draggableBtn.Bounds.CenterY);
        api.Application.InputManager.HandlePointerMove(page, targetList.Bounds.CenterX, targetList.Bounds.Bottom - 20f);
        api.Application.InputManager.HandlePointerUp(page, targetList.Bounds.CenterX, targetList.Bounds.Bottom - 20f);

        Assert.Equal(2, targetList.Cards.Count);
        Assert.Equal("Texto do Bloco Extra", targetList.Cards[1].Title);
    }

    [Fact]
    public void ExternalFileDrop_IdentifiesDroppedFiles_FiltersExtensions_AndSupportsPageDrop()
    {
        string tempDir = CreateTempDir();
        try
        {
            string txtPath = Path.Combine(tempDir, "mensagem.txt");
            string binPath = Path.Combine(tempDir, "dados.bin");
            File.WriteAllText(txtPath, "Olá vindo do PC!", Encoding.UTF8);
            File.WriteAllBytes(binPath, [1, 2, 3, 4]);

            using var api = new FormigaAPI();
            FormigaPage page = api.CreatePage("FileDropTest", 700, 420);

            FormigaFileInfo? receivedByPicker = null;
            IReadOnlyList<FormigaFileInfo>? rejectedByPicker = null;

            FormigaFilePicker picker = api.CreateFilePicker(page, new FilePickerOptions
            {
                X = 20,
                Y = 20,
                Width = 340,
                Height = 100,
                AcceptedExtensions = [".txt"],
                OnFileSelected = f => receivedByPicker = f,
                OnFilesRejected = rejected => rejectedByPicker = rejected
            });

            FileDropEventArgs? pageDropArgs = null;
            api.OnFileDrop(page, args => pageDropArgs = args);

            // Drag over no picker ativa destaque visual
            api.Application.InputManager.HandleExternalFileDragOver(page, picker.Bounds.CenterX, picker.Bounds.CenterY);
            Assert.True(picker.IsFileDragOver);

            // Solta .txt e .bin sobre o picker -> aceita .txt e rejeita .bin
            api.Application.InputManager.HandleExternalFilesDropped(page, [txtPath, binPath], picker.Bounds.CenterX, picker.Bounds.CenterY);

            Assert.False(picker.IsFileDragOver);
            Assert.NotNull(receivedByPicker);
            Assert.Equal("mensagem.txt", receivedByPicker!.FileName);
            Assert.Equal(".txt", receivedByPicker.Extension);
            Assert.True(receivedByPicker.Exists);
            Assert.True(receivedByPicker.SizeBytes > 0);
            Assert.Equal("Olá vindo do PC!", receivedByPicker.ReadAllText());
            Assert.Equal("Drag and Drop", picker.LastSource);
            Assert.NotNull(rejectedByPicker);
            Assert.Single(rejectedByPicker!);
            Assert.Equal("dados.bin", rejectedByPicker![0].FileName);

            // Solta arquivo em área livre da página -> dispara handler da página
            api.Application.InputManager.HandleExternalFilesDropped(page, [txtPath], 550f, 350f);
            Assert.NotNull(pageDropArgs);
            Assert.Single(pageDropArgs!.Files);
            Assert.Equal(txtPath, pageDropArgs.Files[0].FullPath);
        }
        finally
        {
            TryDeleteDir(tempDir);
        }
    }

    [Fact]
    public void FilePicker_And_ExportTextFile_OpenNativeDialogsAndReadWriteTxtFiles()
    {
        string tempDir = CreateTempDir();
        try
        {
            string inputFile = Path.Combine(tempDir, "entrada.txt");
            string outputWithoutExt = Path.Combine(tempDir, "saida_exportada");
            string expectedOutputWithExt = outputWithoutExt + ".txt";
            File.WriteAllText(inputFile, "Conteúdo importado pelo navegador do sistema.", Encoding.UTF8);

            var mockDialogs = new MockFileDialogService
            {
                OnOpen = _ => FileDialogResult.FromPaths([inputFile]),
                OnSave = _ => FileDialogResult.FromPaths([outputWithoutExt])
            };

            using var api = new FormigaAPI(new FormigaApplication(fileDialogService: mockDialogs));
            FormigaPage page = api.CreatePage("DialogTest", 700, 420);

            string? loadedContent = null;
            FormigaFilePicker picker = api.CreateFilePicker(page, new FilePickerOptions
            {
                X = 20,
                Y = 20,
                Width = 360,
                Height = 100,
                OnFileSelected = file => loadedContent = file.ReadAllText()
            });

            // 1. Clicar no componente FilePicker abre o navegador de arquivos (Abrir arquivo)
            api.Application.InputManager.HandlePointerDown(page, picker.Bounds.CenterX, picker.Bounds.CenterY);
            api.Application.InputManager.HandlePointerUp(page, picker.Bounds.CenterX, picker.Bounds.CenterY);

            Assert.Equal(1, mockDialogs.OpenCallCount);
            Assert.Equal("Conteúdo importado pelo navegador do sistema.", loadedContent);
            Assert.Equal("Navegador de arquivos", picker.LastSource);
            Assert.Equal("entrada.txt", picker.SelectedFile?.FileName);

            // 2. Exportar arquivo .txt abrindo o navegador de arquivos (Salvar arquivo)
            FileExportResult? exportResult = null;
            string textToExport = "Linha 1: Texto escrito no Formiga\nLinha 2: Exportado com extensão .txt!";
            api.ExportTextFile(page, textToExport, new SaveFileDialogOptions
            {
                DefaultFileName = "minha_nota.txt",
                DefaultExtension = ".txt"
            }, res => exportResult = res);

            Assert.Equal(1, mockDialogs.SaveCallCount);
            Assert.NotNull(exportResult);
            Assert.True(exportResult!.Success);
            Assert.False(exportResult.Cancelled);
            Assert.Equal(expectedOutputWithExt, exportResult.FilePath);
            Assert.True(File.Exists(expectedOutputWithExt));
            Assert.Equal(textToExport, File.ReadAllText(expectedOutputWithExt, Encoding.UTF8));

            // 3. Cancelamento no diálogo de salvar não grava arquivo
            mockDialogs.OnSave = _ => FileDialogResult.CreateCancelled();
            FileExportResult? cancelResult = null;
            api.ExportTextFile(page, "não salvar", onCompleted: res => cancelResult = res);
            Assert.NotNull(cancelResult);
            Assert.True(cancelResult!.Cancelled);
            Assert.False(cancelResult.Success);
        }
        finally
        {
            TryDeleteDir(tempDir);
        }
    }

    [Theory]
    [InlineData(ThemePreset.MacOsMojaveLight)]
    [InlineData(ThemePreset.WindowsVistaAero)]
    [InlineData(ThemePreset.MacOsMojaveDark)]
    public void TextWritingStudio_EndToEnd_WritesText_DragsCards_DropsAndExportsTxt_AndRendersAllThemes(ThemePreset preset)
    {
        string tempDir = CreateTempDir();
        try
        {
            string exportedTargetPath = Path.Combine(tempDir, "relatorio_studio");
            string expectedTxtPath = exportedTargetPath + ".txt";

            var mockDialogs = new MockFileDialogService
            {
                OnSave = _ => FileDialogResult.FromPaths([exportedTargetPath]),
                OnOpen = _ => FileDialogResult.FromPaths([expectedTxtPath])
            };

            using var api = new FormigaAPI(new FormigaApplication(fileDialogService: mockDialogs));
            api.ThemeApp(preset);

            var (page, studio) = TextStudioPage.CreateWithEvents(api, outside: true);

            Assert.NotNull(studio.EditorRichBox);
            Assert.NotNull(studio.IdeasList);
            Assert.NotNull(studio.ScriptList);
            Assert.NotNull(studio.FilePicker);
            Assert.NotNull(studio.EditorCard);
            Assert.NotNull(studio.ContinuousPulseAnimation);

            // 1. Função de escrever textos: limpa e digita múltiplas linhas via InputManager
            studio.ClearEditor();
            Assert.Equal(string.Empty, studio.EditorRichBox!.Text);

            api.Application.InputManager.HandlePointerDown(page, studio.EditorRichBox.Bounds.CenterX, studio.EditorRichBox.Bounds.CenterY);
            api.Application.InputManager.HandlePointerUp(page, studio.EditorRichBox.Bounds.CenterX, studio.EditorRichBox.Bounds.CenterY);
            api.Application.InputManager.HandleTextInput(page, "Relatório Formiga");
            api.Application.InputManager.HandleKeyDown(page, (uint)SDL.Keycode.Return);
            api.Application.InputManager.HandleTextInput(page, "Texto escrito e testado com sucesso!");

            Assert.Equal("Relatório Formiga\nTexto escrito e testado com sucesso!", studio.EditorRichBox.Text);
            Assert.Contains("Linhas: 2", studio.MetricsText!.Text);

            // 2. Opacidade configurável em tempo real
            studio.ApplyEditorOpacity(60f);
            Assert.Equal(0.6f, studio.EditorCard!.Opacity, 2);

            // 3. Animação contínua + animação por evento "from → to"
            float pulseBefore = studio.PulseBadge!.Opacity;
            studio.TriggerHighlightAnimation();
            for (int i = 0; i < 6; i++)
                api.Application.AnimationEngine.Update(0.05f, api.Application.WindowManager.OpenPages, 0.2f);
            Assert.NotEqual(pulseBefore, studio.PulseBadge.Opacity);
            Assert.True(studio.ContinuousPulseAnimation!.IsRunning);

            // 4. Cria card a partir do texto escrito e arrasta para alimentar a lista "Roteiro do Texto"
            int ideasBefore = studio.IdeasList!.Cards.Count;
            studio.CreateCardFromEditorText();
            Assert.Equal(ideasBefore + 1, studio.IdeasList.Cards.Count);

            // Arrasta o primeiro card de Ideias para ScriptList
            RectF firstIdeaRect = studio.IdeasList.GetCardRect(0);
            api.Application.InputManager.HandlePointerDown(page, firstIdeaRect.CenterX, firstIdeaRect.CenterY);
            api.Application.InputManager.HandlePointerMove(page, studio.ScriptList!.Bounds.CenterX, studio.ScriptList.Bounds.CenterY);
            api.Application.InputManager.HandlePointerUp(page, studio.ScriptList.Bounds.CenterX, studio.ScriptList.Bounds.CenterY);

            Assert.Single(studio.ScriptList.Cards);
            Assert.Contains("Introdução:", studio.EditorRichBox.Text);

            string fullWrittenText = studio.EditorRichBox.Text;

            // 5. Exporta o texto escrito para .txt abrindo o navegador de arquivos (Salvar arquivo)
            FileExportResult? saved = null;
            studio.ExportEditorTextToTxt(r => saved = r);
            Assert.NotNull(saved);
            Assert.True(saved!.Success);
            Assert.Equal(expectedTxtPath, saved.FilePath);
            Assert.Equal(fullWrittenText, File.ReadAllText(expectedTxtPath, Encoding.UTF8));

            // 6. Limpa o editor e arrasta o arquivo .txt do PC (Drag and Drop) para dentro do FilePicker
            studio.ClearEditor();
            Assert.Equal(string.Empty, studio.EditorRichBox.Text);
            api.Application.InputManager.HandleExternalFilesDropped(
                page,
                [expectedTxtPath],
                studio.FilePicker!.Bounds.CenterX,
                studio.FilePicker.Bounds.CenterY);
            Assert.Equal(fullWrittenText, studio.EditorRichBox.Text);

            // 7. Limpa novamente e reabre o arquivo .txt clicando no componente Abrir arquivo
            studio.ClearEditor();
            api.Application.InputManager.HandlePointerDown(page, studio.FilePicker.Bounds.CenterX, studio.FilePicker.Bounds.CenterY);
            api.Application.InputManager.HandlePointerUp(page, studio.FilePicker.Bounds.CenterX, studio.FilePicker.Bounds.CenterY);
            Assert.Equal(fullWrittenText, studio.EditorRichBox.Text);

            // 8. Renderiza a página completa em todos os temas (incluindo drag ghost e file-drop hover)
            using var surface = SKSurface.Create(new SKImageInfo(page.Width, page.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
            var ctx = new RenderContext
            {
                Canvas = surface.Canvas,
                Theme = api.Application.ThemeManager.CurrentTheme,
                ThemeManager = api.Application.ThemeManager,
                LogicalWidth = page.Width,
                LogicalHeight = page.Height,
                DraggingCard = studio.ScriptList.Cards[0],
                DragPointer = new PointF(420f, 240f)
            };
            api.Application.Renderer.RenderRootPage(page, ctx);

            using SKImage snapshot = surface.Snapshot();
            Assert.Equal(page.Width, snapshot.Width);
            Assert.Equal(page.Height, snapshot.Height);
        }
        finally
        {
            TryDeleteDir(tempDir);
        }
    }
}
