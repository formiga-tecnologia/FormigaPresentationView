#!/usr/bin/env bash
set -euo pipefail

INSTALL_ROOT="${XDG_DATA_HOME:-$HOME/.local/share}/FormigaPresentationView/template"

if command -v dotnet >/dev/null 2>&1; then
    dotnet new uninstall "$INSTALL_ROOT" || true
fi

rm -rf "$INSTALL_ROOT"
echo "Template FormigaPresentationView removido."