#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LIBS_DIR="$SCRIPT_DIR/libs"
TEMPLATE_SRC="$SCRIPT_DIR/template"

PROJECT_NAME="${1:-}"
DEST_ROOT="${2:-$(pwd)}"

if [ -z "$PROJECT_NAME" ]; then
    read -r -p "Digite o nome do novo projeto (ex: MeuAppFormiga): " PROJECT_NAME
fi

if [[ ! "$PROJECT_NAME" =~ ^[A-Za-z_][A-Za-z0-9_]*$ ]]; then
    echo "[ERRO] Use apenas letras, numeros e '_' comecando por letra (ex: MeuAppFormiga)."
    exit 1
fi

TARGET_DIR="$DEST_ROOT/$PROJECT_NAME"
if [ -e "$TARGET_DIR" ]; then
    echo "[ERRO] A pasta de destino ja existe: $TARGET_DIR"
    exit 1
fi

echo "==> Criando projeto '$PROJECT_NAME' em $TARGET_DIR..."
mkdir -p "$TARGET_DIR/app/Page" "$TARGET_DIR/libs"

sed "s/FormigaProject/$PROJECT_NAME/g" "$TEMPLATE_SRC/FormigaProject.csproj" > "$TARGET_DIR/$PROJECT_NAME.csproj"
sed "s/FormigaProject/$PROJECT_NAME/g" "$TEMPLATE_SRC/Program.cs"            > "$TARGET_DIR/Program.cs"
sed "s/FormigaProject/$PROJECT_NAME/g" "$TEMPLATE_SRC/App.cs"                > "$TARGET_DIR/App.cs"
sed "s/FormigaProject/$PROJECT_NAME/g" "$TEMPLATE_SRC/app/Page/MainPage.cs"  > "$TARGET_DIR/app/Page/MainPage.cs"

cp "$LIBS_DIR/FormigaPresentationView.dll" "$TARGET_DIR/libs/"
if [ -f "$LIBS_DIR/FormigaPresentationView.xml" ]; then
    cp "$LIBS_DIR/FormigaPresentationView.xml" "$TARGET_DIR/libs/"
fi

echo ""
echo "Projeto '$PROJECT_NAME' criado com sucesso!"
echo "Para executar agora (independente de IDE):"
echo "  cd \"$TARGET_DIR\""
echo "  dotnet run"