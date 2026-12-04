using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>
/// Opções de criação do componente de recebimento de arquivos (<see cref="FormigaFilePicker"/>)
/// via API <c>CreateFilePicker</c>. Suporta tanto abrir o navegador de arquivos do sistema
/// quanto arrastar e soltar (Drag and Drop) arquivos diretamente do computador.
/// </summary>
public sealed class FilePickerOptions
{
    public string Title { get; set; } = "Receber arquivo do computador";
    public string Placeholder { get; set; } = "Arraste um arquivo aqui ou clique em \"Abrir arquivo\"";
    public string ButtonText { get; set; } = "Abrir arquivo";
    public bool AllowMultiple { get; set; }
    public bool AcceptFileDrop { get; set; } = true;
    public string? DefaultDirectory { get; set; }

    /// <summary>Filtros exibidos no navegador nativo de arquivos (ex.: .txt, .md, *).</summary>
    public List<FileDialogFilter> Filters { get; set; } =
    [
        new FileDialogFilter("Arquivos de Texto (*.txt)", "txt;md;log;csv"),
        new FileDialogFilter("Todos os arquivos", "*")
    ];

    /// <summary>
    /// Extensões aceitas ao soltar arquivos (ex.: <c>[".txt", ".md"]</c>).
    /// Quando nulo ou vazio, aceita qualquer extensão permitida pelos filtros.
    /// </summary>
    public List<string>? AcceptedExtensions { get; set; }

    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 360f;
    public float Height { get; set; } = 112f;
    public float? CornerRadius { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;

    /// <summary>Disparado quando um único arquivo (ou o primeiro da seleção) é recebido.</summary>
    public Action<FormigaFileInfo>? OnFileSelected { get; set; }

    /// <summary>Disparado com a lista completa de arquivos recebidos.</summary>
    public Action<IReadOnlyList<FormigaFileInfo>>? OnFilesSelected { get; set; }

    /// <summary>Disparado quando arquivos soltos são rejeitados pelo filtro de extensão.</summary>
    public Action<IReadOnlyList<FormigaFileInfo>>? OnFilesRejected { get; set; }
}

/// <summary>
/// Componente visual para receber arquivos do computador:
/// abre o navegador de arquivos do sistema ao clicar e também identifica arquivos
/// arrastados do PC via Drag and Drop.
/// </summary>
public sealed class FormigaFilePicker : FormigaView
{
    private readonly List<FormigaFileInfo> _selectedFiles = new();
    private string _title = "Receber arquivo do computador";
    private string _placeholder = "Arraste um arquivo aqui ou clique em \"Abrir arquivo\"";
    private string _buttonText = "Abrir arquivo";
    private string _statusMessage = string.Empty;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _accentColor;

    public override bool CanFocus => true;

    public string Title
    {
        get => _title;
        set { _title = value ?? string.Empty; Invalidate(); }
    }

    public string Placeholder
    {
        get => _placeholder;
        set { _placeholder = value ?? string.Empty; Invalidate(); }
    }

    public string ButtonText
    {
        get => _buttonText;
        set { _buttonText = value ?? "Abrir arquivo"; Invalidate(); }
    }

    public bool AllowMultiple { get; set; }
    public string? DefaultDirectory { get; set; }
    public List<FileDialogFilter> Filters { get; set; } = new();

    public float? CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; Invalidate(); }
    }

    public FormigaColor? BackgroundColor
    {
        get => _backgroundColor;
        set { _backgroundColor = value; Invalidate(); }
    }

    public FormigaColor? BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public FormigaColor? AccentColor
    {
        get => _accentColor;
        set { _accentColor = value; Invalidate(); }
    }

    /// <summary>Lista de arquivos atualmente selecionados ou recebidos por Drag and Drop.</summary>
    public IReadOnlyList<FormigaFileInfo> SelectedFiles => _selectedFiles;

    /// <summary>Primeiro arquivo selecionado (ou nulo se nenhum).</summary>
    public FormigaFileInfo? SelectedFile => _selectedFiles.Count > 0 ? _selectedFiles[0] : null;

    /// <summary>Origem da última seleção ("Navegador de arquivos" ou "Drag and Drop").</summary>
    public string LastSource { get; private set; } = string.Empty;

    /// <summary>Mensagem informativa exibida no rodapé do componente.</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value ?? string.Empty; Invalidate(); }
    }

    /// <summary>Callback interno conectado pela <see cref="Application.FormigaApplication"/> para abrir o diálogo nativo.</summary>
    internal Action<FormigaFilePicker>? RequestOpenDialogHandler { get; set; }

    public event Action<FormigaFileInfo>? OnFileSelected;
    public event Action<IReadOnlyList<FormigaFileInfo>>? OnFilesSelected;
    public event Action<IReadOnlyList<FormigaFileInfo>>? OnFilesRejected;

    public FormigaFilePicker(FilePickerOptions? options = null)
    {
        AcceptFileDrop = true;

        if (options is null)
            return;

        _title = options.Title ?? "Receber arquivo do computador";
        _placeholder = options.Placeholder ?? "Arraste um arquivo aqui ou clique em \"Abrir arquivo\"";
        _buttonText = options.ButtonText ?? "Abrir arquivo";
        AllowMultiple = options.AllowMultiple;
        AcceptFileDrop = options.AcceptFileDrop;
        DefaultDirectory = options.DefaultDirectory;
        Filters = options.Filters is not null
            ? new List<FileDialogFilter>(options.Filters)
            : new List<FileDialogFilter>();

        if (options.AcceptedExtensions is not null && options.AcceptedExtensions.Count > 0)
            AcceptedFileExtensions = NormalizeExtensions(options.AcceptedExtensions);

        _cornerRadius = options.CornerRadius;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _accentColor = options.AccentColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.OnFileSelected is not null)
            OnFileSelected += options.OnFileSelected;
        if (options.OnFilesSelected is not null)
            OnFilesSelected += options.OnFilesSelected;
        if (options.OnFilesRejected is not null)
            OnFilesRejected += options.OnFilesRejected;
    }

    /// <summary>Retângulo do botão interno "Abrir arquivo".</summary>
    public RectF GetOpenButtonRect()
    {
        float btnW = Math.Clamp(Bounds.Width * 0.34f, 108f, 148f);
        float btnH = Math.Min(32f, Math.Max(24f, Bounds.Height - 24f));
        float x = Bounds.Right - btnW - 12f;
        float y = Bounds.CenterY - btnH * 0.5f;
        return new RectF(x, y, btnW, btnH);
    }

    /// <summary>Abre o navegador de arquivos nativo do sistema vinculado a este componente.</summary>
    public void OpenDialog()
    {
        if (IsDisposed || !IsEnabled)
            return;

        RequestOpenDialogHandler?.Invoke(this);
    }

    /// <summary>Constrói as opções do diálogo nativo de abertura configuradas neste componente.</summary>
    public OpenFileDialogOptions BuildOpenDialogOptions() => new()
    {
        DefaultDirectory = DefaultDirectory,
        AllowMultiple = AllowMultiple,
        Filters = Filters.Count > 0
            ? new List<FileDialogFilter>(Filters)
            : [new FileDialogFilter("Todos os arquivos", "*")]
    };

    /// <summary>Verifica se uma extensão (ex.: ".txt") é aceita por este componente.</summary>
    public bool AcceptsExtension(string? extension)
    {
        if (AcceptedFileExtensions is null || AcceptedFileExtensions.Count == 0)
            return true;

        if (string.IsNullOrWhiteSpace(extension))
            return false;

        string normalized = extension.StartsWith('.') ? extension.ToLowerInvariant() : "." + extension.ToLowerInvariant();
        foreach (string allowed in AcceptedFileExtensions)
        {
            if (allowed == "*" || allowed == ".*" || string.Equals(allowed, normalized, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Aplica arquivos recebidos (pelo navegador de arquivos ou por Drag and Drop),
    /// filtrando extensões permitidas e disparando os eventos configurados.
    /// </summary>
    public IReadOnlyList<FormigaFileInfo> ApplyReceivedFiles(IEnumerable<FormigaFileInfo> files, string source)
    {
        ArgumentNullException.ThrowIfNull(files);

        var accepted = new List<FormigaFileInfo>();
        var rejected = new List<FormigaFileInfo>();

        foreach (FormigaFileInfo file in files)
        {
            if (AcceptsExtension(file.Extension))
            {
                if (AllowMultiple || accepted.Count == 0)
                    accepted.Add(file);
            }
            else
            {
                rejected.Add(file);
            }
        }

        if (rejected.Count > 0)
        {
            OnFilesRejected?.Invoke(rejected);
        }

        if (accepted.Count > 0)
        {
            _selectedFiles.Clear();
            _selectedFiles.AddRange(accepted);
            LastSource = source;
            _statusMessage = accepted.Count == 1
                ? $"{accepted[0].FileName} ({accepted[0].FormattedSize}) • {source}"
                : $"{accepted.Count} arquivos selecionados • {source}";

            Invalidate();
            OnFileSelected?.Invoke(accepted[0]);
            OnFilesSelected?.Invoke(_selectedFiles.AsReadOnly());
        }
        else if (rejected.Count > 0)
        {
            _statusMessage = $"Extensão não permitida: {rejected[0].FileName}";
            Invalidate();
        }

        return accepted;
    }

    /// <summary>Limpa os arquivos selecionados.</summary>
    public void ClearSelection()
    {
        _selectedFiles.Clear();
        LastSource = string.Empty;
        _statusMessage = string.Empty;
        Invalidate();
    }

    private static List<string> NormalizeExtensions(IEnumerable<string> extensions)
    {
        var list = new List<string>();
        foreach (string ext in extensions)
        {
            if (string.IsNullOrWhiteSpace(ext)) continue;
            string trimmed = ext.Trim().ToLowerInvariant();
            if (trimmed is "*" or "*.*")
            {
                list.Add("*");
                continue;
            }
            trimmed = trimmed.TrimStart('*');
            if (!trimmed.StartsWith('.'))
                trimmed = "." + trimmed;
            list.Add(trimmed);
        }
        return list;
    }

    public override void Dispose()
    {
        RequestOpenDialogHandler = null;
        OnFileSelected = null;
        OnFilesSelected = null;
        OnFilesRejected = null;
        _selectedFiles.Clear();
        base.Dispose();
    }
}
