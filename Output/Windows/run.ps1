$ErrorActionPreference = "Stop"
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "[ERRO] .NET 9 SDK nao encontrado. Instale em https://dotnet.microsoft.com/download/dotnet/9.0" -ForegroundColor Red
    exit 1
}
Set-Location $PSScriptRoot
dotnet run --project "FormigaApp.csproj"