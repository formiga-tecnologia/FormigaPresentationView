using FormigaPresentationView.APIFormiga.Components;

namespace FormigaPresentationView.APIFormiga.ThemeManager;

/// <summary>
/// Gerenciador global de temas (ThemeApp) e estilos individuais por componente (ThemeView).
/// Qualquer alteração notifica automaticamente as janelas para atualização em tempo de execução.
/// </summary>
public sealed class ThemeManager
{
    private readonly Dictionary<Guid, ViewStyle> _viewStyles = new();

    /// <summary>Tema ativo global da aplicação.</summary>
    public FormigaTheme CurrentTheme { get; private set; }

    /// <summary>Disparado sempre que o tema global ou o estilo de um componente é alterado.</summary>
    public event Action? ThemeChanged;

    public ThemeManager(FormigaTheme? initialTheme = null)
    {
        CurrentTheme = initialTheme ?? FormigaTheme.FromPreset(ThemePreset.MacOsMojaveLight);
    }

    /// <summary>Define o tema global da aplicação (ThemeApp).</summary>
    public void ApplyAppTheme(FormigaTheme theme)
    {
        CurrentTheme = theme ?? throw new ArgumentNullException(nameof(theme));
        ThemeChanged?.Invoke();
    }

    /// <summary>Define o tema global a partir de um preset pronto.</summary>
    public void ApplyAppTheme(ThemePreset preset, string? defaultFontFamily = null)
    {
        ApplyAppTheme(FormigaTheme.FromPreset(preset, defaultFontFamily));
    }

    /// <summary>Aplica estilo personalizado a um componente específico (ThemeView).</summary>
    public void ApplyViewStyle(FormigaView view, ViewStyle style)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(style);

        _viewStyles[view.Id] = style;
        view.Style = style;
        view.Invalidate();
        ThemeChanged?.Invoke();
    }

    /// <summary>Obtém o estilo customizado de um componente, se existir.</summary>
    public ViewStyle? GetViewStyle(FormigaView view)
    {
        if (view.Style is not null)
            return view.Style;

        return _viewStyles.TryGetValue(view.Id, out ViewStyle? style) ? style : null;
    }

    /// <summary>Remove entradas de estilo de componentes já descartados (usado pelo coletor de ciclo de vida).</summary>
    public void RemoveStyle(Guid viewId)
    {
        _viewStyles.Remove(viewId);
    }

    /// <summary>Quantidade de estilos individuais registrados.</summary>
    public int RegisteredViewStyleCount => _viewStyles.Count;
}
