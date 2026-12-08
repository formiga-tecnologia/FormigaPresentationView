#!/usr/bin/env bash
set -euo pipefail

CONFIGURATION="${1:-Release}"
RIDS="${2:-win-x64+win-x86+win-arm64+linux-x64+linux-arm64+osx-x64+osx-arm64+osx}"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
CSPROJ="$REPO_ROOT/FormigaPresentationView.csproj"
DIST_ROOT="$REPO_ROOT/dist"
STANDALONE_DIR="$DIST_ROOT/standalone"
NUGET_DIR="$DIST_ROOT/nuget"
LIB_DIR="$DIST_ROOT/lib"

echo "==> Limpando pasta dist..."
rm -rf "$DIST_ROOT"
mkdir -p "$STANDALONE_DIR" "$NUGET_DIR" "$LIB_DIR"

echo "==> [1/3] Gerando DLL modular + runtimes em dist/lib..."
dotnet build "$CSPROJ" -c "$CONFIGURATION" -o "$LIB_DIR" -p:FormigaBundleDependencies=false

cat > "$LIB_DIR/FormigaPresentationView.targets" <<'EOF'
<Project>
  <ItemGroup>
    <Reference Include="FormigaPresentationView">
      <HintPath>$(MSBuildThisFileDirectory)FormigaPresentationView.dll</HintPath>
    </Reference>
    <Reference Include="SDL3-CS">
      <HintPath>$(MSBuildThisFileDirectory)SDL3-CS.dll</HintPath>
    </Reference>
    <Reference Include="SkiaSharp">
      <HintPath>$(MSBuildThisFileDirectory)SkiaSharp.dll</HintPath>
    </Reference>
    <None Include="$(MSBuildThisFileDirectory)runtimes\**\*">
      <Link>runtimes\%(RecursiveDir)%(Filename)%(Extension)</Link>
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
      <Visible>false</Visible>
    </None>
  </ItemGroup>
</Project>
EOF

echo "==> [2/3] Gerando pacote NuGet (.nupkg) em dist/nuget..."
dotnet pack "$CSPROJ" -c "$CONFIGURATION" -o "$NUGET_DIR" -p:FormigaBundleDependencies=false

echo "==> [3/3] Gerando DLL standalone (arquivo unico) em dist/standalone..."
TEMP_OUT="$REPO_ROOT/obj/formiga-standalone-out"
rm -rf "$TEMP_OUT"
dotnet build "$CSPROJ" -c "$CONFIGURATION" -o "$TEMP_OUT" -p:FormigaBundleDependencies=true -p:FormigaBundleRids="$RIDS" --no-incremental

cp "$TEMP_OUT/FormigaPresentationView.dll" "$STANDALONE_DIR/"
[ -f "$TEMP_OUT/FormigaPresentationView.xml" ] && cp "$TEMP_OUT/FormigaPresentationView.xml" "$STANDALONE_DIR/"
[ -f "$TEMP_OUT/FormigaPresentationView.pdb" ] && cp "$TEMP_OUT/FormigaPresentationView.pdb" "$STANDALONE_DIR/"
rm -rf "$TEMP_OUT"

echo ""
echo "Empacotamento concluido com sucesso!"
echo "  - DLL Standalone: $STANDALONE_DIR/FormigaPresentationView.dll"
echo "  - Pacote NuGet:   $NUGET_DIR"
echo "  - DLL Modular:    $LIB_DIR"
