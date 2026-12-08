@echo off
setlocal
cd /d "%~dp0"
dotnet run --project "FormigaApp.csproj"
if errorlevel 1 (
    echo.
    echo Erro ao executar o projeto. Verifique se o .NET 9 SDK esta instalado.
    pause
    exit /b 1
)