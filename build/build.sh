#!/usr/bin/env bash
# Builds QuickFlow release packages. Works on Linux, macOS (cross-compiling the Windows app) and in CI.
# QuickFlow ships as ONE self-contained exe that installs itself (see build/build.ps1 for why).
# Output (dist/):
#   QuickFlow-<v>-win-x64/QuickFlow.exe    the published single-file app
#   QuickFlow-<v>-win-x64.exe              download: started from Downloads it offers to install itself
#   QuickFlow-<v>-win-x64-portable.zip     portable ZIP (data stays next to the EXE)
#   SHA256SUMS.txt
# Usage: build/build.sh [--skip-tests] [--version X.Y.Z]
set -euo pipefail
cd "$(dirname "$0")/.."
ROOT="$PWD"

SKIP_TESTS=0
VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props | head -1)"
while [[ $# -gt 0 ]]; do
  case "$1" in
    --skip-tests) SKIP_TESTS=1 ;;
    --version) VERSION="${2#v}"; shift ;;
    *) echo "unknown option $1" >&2; exit 2 ;;
  esac
  shift
done
[[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "invalid version '$VERSION'" >&2; exit 2; }

DIST="$ROOT/dist"
NAME="QuickFlow-$VERSION-win-x64"
APPDIR="$DIST/$NAME"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

echo "==> QuickFlow $VERSION"
rm -rf "$DIST"; mkdir -p "$DIST"

if [[ $SKIP_TESTS -eq 0 ]]; then
  echo "==> Tests (cross-platform suite)"
  dotnet test --project tests/QuickFlow.Tests -c Release
fi

echo "==> Publish self-contained single-file win-x64"
dotnet publish src/QuickFlow.App/QuickFlow.App.csproj -c Release -r win-x64 --self-contained true \
  -p:Version="$VERSION" -p:AssemblyVersion="$VERSION.0" -p:FileVersion="$VERSION.0" \
  -p:PublishReadyToRun=false -p:DebugType=none -p:GenerateDocumentationFile=false \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false \
  -o "$APPDIR"
loose="$(find "$APPDIR" -maxdepth 1 -type f ! -name QuickFlow.exe)"
[[ -z "$loose" ]] || { echo "single-file publish left loose files: $loose" >&2; exit 1; }
cp "$APPDIR/QuickFlow.exe" "$DIST/$NAME.exe"

echo "==> Portable ZIP"
PORT="$DIST/portable/QuickFlow"
mkdir -p "$PORT/docs"
cp "$APPDIR/QuickFlow.exe" "$PORT/"
cp LICENSE "$PORT/LICENSE.txt"
cp docs/KULLANIM.md docs/USER_GUIDE.md "$PORT/docs/"
cp README.md README.en.md CHANGELOG.md "$PORT/"
cat > "$PORT/portable.txt" <<'EOF'
Bu dosya varsa QuickFlow taşınabilir modda çalışır: tüm veriler bu klasördeki "Data" klasöründe tutulur.
When this file exists QuickFlow runs in portable mode: all data is kept in the "Data" folder next to it.
EOF
(cd "$DIST/portable" && \
  if command -v zip >/dev/null; then zip -qr -9 "../$NAME-portable.zip" QuickFlow; \
  else python3 -c "import shutil,sys; shutil.make_archive(sys.argv[1], 'zip', '.', 'QuickFlow')" "../$NAME-portable"; fi)
rm -rf "$DIST/portable"

echo "==> Checksums"
(cd "$DIST" && sha256sum ./*.zip ./*.exe | sed 's# \./# #' > SHA256SUMS.txt && cat SHA256SUMS.txt)
echo "Done: $DIST"
