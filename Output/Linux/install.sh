#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LIBS_DIR="$SCRIPT_DIR/libs"
TEMPLATE_SRC="$SCRIPT_DIR/template"

if ! command -v dotnet >/dev/null 2>&1; then
    echo "[ERRO] .NET 9 SDK nao encontrado no PATH."
    echo "Instale o .NET 9 SDK em: https://dotnet.microsoft.com/download/dotnet/9.0"
    exit 1
fi

INSTALL_ROOT="${XDG_DATA_HOME:-$HOME/.local/share}/FormigaPresentationView/template"

if [ -d "$INSTALL_ROOT" ]; then
    echo "==> Instalacao anterior detectada em $INSTALL_ROOT. Atualizando para a nova versao..."
    dotnet new uninstall "$INSTALL_ROOT" >/dev/null 2>&1 || true
    rm -rf "$INSTALL_ROOT"
fi

echo "==> Copiando biblioteca (Linux) e template para $INSTALL_ROOT..."
mkdir -p "$INSTALL_ROOT/libs"
cp -R "$TEMPLATE_SRC/." "$INSTALL_ROOT/"
cp "$LIBS_DIR/FormigaPresentationView.dll" "$INSTALL_ROOT/libs/"
if [ -f "$LIBS_DIR/FormigaPresentationView.xml" ]; then
    cp "$LIBS_DIR/FormigaPresentationView.xml" "$INSTALL_ROOT/libs/"
fi

echo "==> Registrando template 'dotnet new formiga'..."
dotnet new install "$INSTALL_ROOT" --force

echo ""
echo "Instalacao concluida com sucesso!"
echo "Agora voce pode criar projetos do zero em qualquer pasta (independente de IDE):"
echo "  dotnet new formiga -n MeuApp"
echo "  cd MeuApp"
echo "  dotnet run"