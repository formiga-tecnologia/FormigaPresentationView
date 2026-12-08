#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

if ! command -v dotnet >/dev/null 2>&1; then
    echo "[ERRO] .NET 9 SDK nao encontrado. Instale em https://dotnet.microsoft.com/download/dotnet/9.0"
    exit 1
fi

cd "$SCRIPT_DIR"
dotnet run --project "FormigaApp.csproj"