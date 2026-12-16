# PlatformFactory

- **Finalidade:** Fábrica estática responsável por detectar o sistema operacional atual em tempo de execução e instanciar o `IPlatformAdapter` correspondente.
- **Namespace:** `FormigaPresentationView.APIFormiga.Platform`
- **Arquivo fonte:** `APIFormiga\Platform\PlatformFactory.cs`
- **Herança / Interfaces:** `public static class PlatformFactory`

---

## Visão Geral

`PlatformFactory` centraliza a seleção automática da implementação concreta de `IPlatformAdapter` com base nos métodos `OperatingSystem.IsWindows()` e `OperatingSystem.IsMacOS()`, usando `LinuxPlatform` como padrão para Linux e demais ambientes Unix-like.

É chamada automaticamente no construtor de `FormigaApplication` quando nenhum adaptador customizado é fornecido.

---

## Propriedades e Eventos

`PlatformFactory` é uma classe utilitária estática sem propriedades ou eventos.

---

## Métodos

### CreateCurrent

```csharp
public static IPlatformAdapter CreateCurrent()
```

- **Para que serve:** Detecta o sistema operacional hospedeiro e retorna a instância adequada de `IPlatformAdapter`:
  - `OperatingSystem.IsWindows()` → `new WinPlatform()`
  - `OperatingSystem.IsMacOS()` → `new MacOsPlatform()`
  - Caso contrário → `new LinuxPlatform()`
- **Parâmetros:** Nenhum.
- **Retorno:** `IPlatformAdapter` configurado para o sistema operacional em execução.
- **Como usar:**

```csharp
IPlatformAdapter platform = PlatformFactory.CreateCurrent();
Console.WriteLine($"SO: {platform.PlatformName} | Fonte: {platform.DefaultFontFamily}");
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.ThemeManager;

IPlatformAdapter platform = PlatformFactory.CreateCurrent();

FormigaTheme tema = FormigaTheme.FromPreset(ThemePreset.Dark, platform.DefaultFontFamily);

FormigaAPI.Run(api =>
{
    api.ThemeApp(tema);
    var page = api.CreatePage($"Executando em {platform.PlatformName}", 640, 360);
    api.CreateText(page, $"Fonte padrão detectada: {platform.DefaultFontFamily}", x: 24, y: 24, fontSize: 16);
});
```
