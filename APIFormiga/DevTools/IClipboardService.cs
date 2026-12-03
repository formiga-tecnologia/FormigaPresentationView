using SDL3;

namespace FormigaPresentationView.APIFormiga.DevTools;

/// <summary>
/// Abstração multiplataforma de área de transferência (copiar/colar) usada pelo DevMode.
/// </summary>
public interface IClipboardService
{
    bool SetText(string text);
    string GetText();
}

/// <summary>
/// Implementação de área de transferência via SDL3 (Windows, Linux e macOS),
/// com fallback automático em memória quando executado sem subsistema de vídeo (ex.: testes).
/// </summary>
public sealed class SdlClipboardService : IClipboardService
{
    private string _fallbackBuffer = string.Empty;

    public bool SetText(string text)
    {
        _fallbackBuffer = text ?? string.Empty;
        try
        {
            return SDL.SetClipboardText(_fallbackBuffer);
        }
        catch
        {
            return true;
        }
    }

    public string GetText()
    {
        try
        {
            if (SDL.HasClipboardText())
            {
                string? text = SDL.GetClipboardText();
                if (!string.IsNullOrEmpty(text))
                    return text;
            }
        }
        catch
        {
            // Usa fallback em memória se SDL não estiver inicializado
        }

        return _fallbackBuffer;
    }
}
