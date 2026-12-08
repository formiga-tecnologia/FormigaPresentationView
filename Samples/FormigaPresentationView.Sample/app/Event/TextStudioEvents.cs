using System.Text;
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.app.Event;

/// <summary>
/// Controlador da função de escrever textos (<c>TextStudioPage</c>), integrando:
/// escrita de textos multilinha, opacidade por configuração, animação "from → to" (evento e contínua),
/// Drag and Drop de cards alimentando lista, recebimento de arquivos do PC (Drag and Drop e Abrir arquivo)
/// e exportação/salvamento de arquivos <c>.txt</c> pelo navegador de arquivos do sistema.
/// </summary>
public sealed class TextStudioEvents
{
    private readonly FormigaAPI _api;

    public FormigaPage? Page { get; set; }
    public FormigaPanel? EditorCard { get; set; }
    public FormigaPanel? PulseBadge { get; set; }
    public FormigaText? PulseBadgeText { get; set; }
    public FormigaTextBox? FileNameInput { get; set; }
    public FormigaRichBox? EditorRichBox { get; set; }
    public FormigaText? MetricsText { get; set; }
    public FormigaText? StatusText { get; set; }
    public FormigaSlider? OpacitySlider { get; set; }
    public FormigaFilePicker? FilePicker { get; set; }
    public FormigaCardList? IdeasList { get; set; }
    public FormigaCardList? ScriptList { get; set; }
    public FormigaAnimation? ContinuousPulseAnimation { get; set; }

    public string? LastExportedPath { get; private set; }
    public FormigaFileInfo? LastLoadedFile { get; private set; }

    public TextStudioEvents(FormigaAPI api)
    {
        _api = api;
    }

    public void SetStatus(string message)
    {
        if (StatusText is not null && !StatusText.IsDisposed)
            StatusText.Text = message;
    }

    /// <summary>Escreve ou acrescenta texto no editor principal e atualiza métricas.</summary>
    public void WriteText(string text, bool append = false)
    {
        if (EditorRichBox is null || EditorRichBox.IsDisposed)
            return;

        if (append && !string.IsNullOrEmpty(EditorRichBox.Text))
            EditorRichBox.Text = $"{EditorRichBox.Text}\n{text}";
        else
            EditorRichBox.Text = text ?? string.Empty;

        UpdateTextMetrics();
    }

    /// <summary>Atualiza contagem de linhas, palavras e caracteres do texto escrito.</summary>
    public void UpdateTextMetrics()
    {
        if (MetricsText is null || MetricsText.IsDisposed || EditorRichBox is null)
            return;

        string content = EditorRichBox.Text;
        int chars = content.Length;
        int lines = string.IsNullOrEmpty(content) ? 0 : content.Split('\n').Length;
        int words = string.IsNullOrWhiteSpace(content)
            ? 0
            : content.Split([' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries).Length;

        MetricsText.Text = $"Caracteres: {chars}  |  Palavras: {words}  |  Linhas: {lines}";
    }

    /// <summary>Aplica a opacidade configurada (0.2 a 1.0) sobre o painel do editor.</summary>
    public void ApplyEditorOpacity(float sliderPercent)
    {
        float opacity = Math.Clamp(sliderPercent / 100f, 0.1f, 1f);
        if (EditorCard is not null && !EditorCard.IsDisposed)
            _api.SetOpacity(EditorCard, opacity);

        SetStatus($"Opacidade do editor configurada para {opacity * 100f:0}%.");
    }

    /// <summary>Dispara uma animação "from → to" de destaque (escala e opacidade) sobre o editor.</summary>
    public void TriggerHighlightAnimation()
    {
        if (EditorCard is null || EditorCard.IsDisposed)
            return;

        _api.Animate(EditorCard, new FromToAnimationOptions
        {
            Property = AnimationProperty.Scale,
            From = 0.96f,
            To = 1.0f,
            DurationSeconds = 0.35f,
            Easing = AnimationEasing.BounceOut
        });

        _api.Animate(EditorCard, new FromToAnimationOptions
        {
            Property = AnimationProperty.OffsetX,
            From = -14f,
            To = 0f,
            DurationSeconds = 0.35f,
            Easing = AnimationEasing.EaseOutCubic
        });

        SetStatus("Animação \"from → to\" executada por evento no painel de texto.");
    }

    /// <summary>Alterna pausa/retomada da animação contínua do indicador.</summary>
    public void ToggleContinuousPulse()
    {
        if (ContinuousPulseAnimation is null)
            return;

        if (ContinuousPulseAnimation.IsPaused)
        {
            ContinuousPulseAnimation.Resume();
            if (PulseBadgeText is not null) PulseBadgeText.Text = "● ANIMAÇÃO CONTÍNUA";
            SetStatus("Animação contínua retomada.");
        }
        else
        {
            ContinuousPulseAnimation.Pause();
            if (PulseBadgeText is not null) PulseBadgeText.Text = "❚❚ ANIMAÇÃO PAUSADA";
            SetStatus("Animação contínua pausada.");
        }
    }

    /// <summary>Cria um novo card arrastável a partir do texto escrito atualmente no editor.</summary>
    public void CreateCardFromEditorText()
    {
        if (IdeasList is null || EditorRichBox is null)
            return;

        string raw = EditorRichBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            SetStatus("Escreva algum texto antes de criar um card.");
            return;
        }

        string firstLine = raw.Split('\n')[0].Trim();
        string title = firstLine.Length > 28 ? firstLine[..28] + "…" : firstLine;
        string subtitle = raw.Length > 42 ? raw.Replace('\n', ' ')[..42] + "…" : raw.Replace('\n', ' ');

        IdeasList.AddCard(new CardItem(
            title,
            subtitle,
            "Texto",
            FormigaColor.FromHex("#10B981"),
            data: raw));

        SetStatus($"Novo card criado a partir do texto: \"{title}\". Arraste-o para o Roteiro!");
    }

    /// <summary>Trata a soltura (Drop) de um card na lista de roteiro, anexando o trecho ao texto.</summary>
    public void HandleCardDroppedIntoScript(CardDropEventArgs args)
    {
        if (args.IsSameList)
        {
            SetStatus($"Card \"{args.Card.Title}\" reordenado para posição #{args.NewIndex + 1}.");
            return;
        }

        string blockText = args.Card.Data as string ?? $"{args.Card.Title}: {args.Card.Subtitle}";
        WriteText(blockText, append: true);
        SetStatus($"Card \"{args.Card.Title}\" arrastado para o Roteiro e inserido no texto!");
    }

    /// <summary>Monta todo o texto do editor combinando os cards atuais da lista de roteiro.</summary>
    public void ApplyScriptCardsToEditor()
    {
        if (ScriptList is null || EditorRichBox is null)
            return;

        if (ScriptList.Cards.Count == 0)
        {
            SetStatus("Arraste cards para a lista \"Roteiro do Texto\" primeiro.");
            return;
        }

        var sb = new StringBuilder();
        for (int i = 0; i < ScriptList.Cards.Count; i++)
        {
            CardItem card = ScriptList.Cards[i];
            if (i > 0) sb.AppendLine().AppendLine();
            sb.Append(card.Data as string ?? $"{card.Title}\n{card.Subtitle}");
        }

        WriteText(sb.ToString(), append: false);
        SetStatus($"Texto montado a partir de {ScriptList.Cards.Count} card(s) do Roteiro.");
    }

    /// <summary>Identifica e carrega um arquivo recebido (via Abrir arquivo ou Drag and Drop do PC).</summary>
    public void HandleFileReceived(FormigaFileInfo file, string origin)
    {
        LastLoadedFile = file;

        if (FileNameInput is not null && !FileNameInput.IsDisposed)
            FileNameInput.Value = file.FileName;

        if (file.Exists && IsTextLikeExtension(file.Extension))
        {
            try
            {
                string content = file.ReadAllText();
                WriteText(content, append: false);
                SetStatus($"Arquivo identificado ({origin}): {file.FileName} ({file.FormattedSize}) — conteúdo carregado no editor.");
                return;
            }
            catch (Exception ex)
            {
                SetStatus($"Arquivo identificado ({file.FileName}), mas houve erro na leitura: {ex.Message}");
                return;
            }
        }

        SetStatus($"Arquivo identificado ({origin}): {file.FileName} ({file.Extension}, {file.FormattedSize}).");
    }

    /// <summary>Abre o navegador de arquivos do sistema para importar um arquivo de texto.</summary>
    public void OpenTextFileViaDialog()
    {
        if (FilePicker is not null && !FilePicker.IsDisposed)
        {
            FilePicker.OpenDialog();
            return;
        }

        _api.OpenFileDialog(Page, new OpenFileDialogOptions
        {
            Filters =
            [
                new FileDialogFilter("Arquivos de Texto (*.txt)", "txt;md;log;csv"),
                new FileDialogFilter("Todos os arquivos", "*")
            ]
        }, result =>
        {
            if (result.Success && result.FirstFile is not null)
                HandleFileReceived(result.FirstFile, "Navegador de arquivos");
        });
    }

    /// <summary>Exporta o texto escrito abrindo o navegador nativo de "Salvar arquivo" com extensão .txt.</summary>
    public void ExportEditorTextToTxt(Action<FileExportResult>? onFinished = null)
    {
        string fileName = string.IsNullOrWhiteSpace(FileNameInput?.Value)
            ? "meu_texto.txt"
            : FileNameInput.Value.Trim();

        if (!fileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            fileName += ".txt";

        string content = EditorRichBox?.Text ?? string.Empty;

        _api.ExportTextFile(
            Page,
            content,
            new SaveFileDialogOptions
            {
                DefaultFileName = fileName,
                DefaultExtension = ".txt",
                Filters =
                [
                    new FileDialogFilter("Arquivo de Texto (*.txt)", "txt"),
                    new FileDialogFilter("Todos os arquivos", "*")
                ]
            },
            exportResult =>
            {
                if (exportResult.Cancelled)
                {
                    SetStatus("Exportação cancelada pelo usuário.");
                }
                else if (exportResult.Success)
                {
                    LastExportedPath = exportResult.FilePath;
                    SetStatus($"Arquivo salvo com sucesso: {Path.GetFileName(exportResult.FilePath)} ({exportResult.BytesWritten} bytes).");
                }
                else
                {
                    SetStatus($"Falha ao salvar arquivo: {exportResult.ErrorMessage}");
                }

                onFinished?.Invoke(exportResult);
            });
    }

    public void ClearEditor()
    {
        WriteText(string.Empty, append: false);
        SetStatus("Editor limpo. Escreva um novo texto ou arraste um arquivo .txt.");
    }

    public void ApplyTheme(ThemePreset preset)
    {
        _api.ThemeApp(preset);
        SetStatus($"Tema aplicado: {_api.Application.ThemeManager.CurrentTheme.Name}");
    }

    private static bool IsTextLikeExtension(string ext) =>
        ext is ".txt" or ".md" or ".csv" or ".log" or ".json" or ".xml" or ".cs" or "";
}
