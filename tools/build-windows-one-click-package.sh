#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
if [[ -z "${DOTNET:-}" ]]; then
  DOTNET="$ROOT/.tools/dotnet/dotnet"
fi
DIST_DIR="$ROOT/dist"
PACKAGE_NAME="AnkiSpireLinkSts2-Windows-OneClick"
PACKAGE_DIR="$DIST_DIR/$PACKAGE_NAME"
ZIP_NAME="AnkiSpireLinkSts2-Windows-OneClick-With-BaseLib.zip"
MANUAL_PACKAGE_DIR="$DIST_DIR/windows-manual-install"
MANUAL_ZIP_NAME="AnkiSpireLinkSts2-windows-manual-install.zip"
BUILD_MODS_DIR="/tmp/anki-spire-link-sts2-win-package/mods"
DEFAULT_BASELIB_SOURCE="${HOME}/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/BaseLib"
BASELIB_SOURCE="${BASELIB_SOURCE:-$DEFAULT_BASELIB_SOURCE}"

if [[ ! -x "$DOTNET" ]]; then
  echo "dotnet not found at $DOTNET" >&2
  exit 1
fi

for required in BaseLib.dll BaseLib.json BaseLib.pck; do
  if [[ ! -f "$BASELIB_SOURCE/$required" ]]; then
    echo "BaseLib payload missing: $BASELIB_SOURCE/$required" >&2
    echo "Set BASELIB_SOURCE to a folder that contains BaseLib.dll, BaseLib.json, and BaseLib.pck." >&2
    exit 1
  fi
done

rm -rf "$PACKAGE_DIR" "$MANUAL_PACKAGE_DIR" "$BUILD_MODS_DIR"
mkdir -p "$DIST_DIR" "$BUILD_MODS_DIR"

"$DOTNET" build "$ROOT/src/AnkiSpireLinkSts2.Mod/AnkiSpireLinkSts2.Mod.csproj" \
  -c Release \
  -t:Rebuild \
  -warnaserror \
  /p:DebugType=none \
  /p:DebugSymbols=false \
  /p:ModsPath="$BUILD_MODS_DIR/" \
  /p:BaseLibPath="$BASELIB_SOURCE/BaseLib.dll"

mkdir -p "$PACKAGE_DIR/mods"
cp -R "$ROOT/packaging/windows-one-click/." "$PACKAGE_DIR/"
cp -R "$BUILD_MODS_DIR/AnkiSpireLinkSts2" "$PACKAGE_DIR/mods/AnkiSpireLinkSts2"
mkdir -p "$PACKAGE_DIR/mods/BaseLib"
cp "$BASELIB_SOURCE/BaseLib.dll" "$PACKAGE_DIR/mods/BaseLib/BaseLib.dll"
cp "$BASELIB_SOURCE/BaseLib.json" "$PACKAGE_DIR/mods/BaseLib/BaseLib.json"
cp "$BASELIB_SOURCE/BaseLib.pck" "$PACKAGE_DIR/mods/BaseLib/BaseLib.pck"

mkdir -p "$MANUAL_PACKAGE_DIR"
cp -R "$BUILD_MODS_DIR/AnkiSpireLinkSts2" "$MANUAL_PACKAGE_DIR/AnkiSpireLinkSts2"

find "$PACKAGE_DIR" "$MANUAL_PACKAGE_DIR" -name ".DS_Store" -delete

create_zip() {
  local zip_path="$1"
  local entry_name="$2"

  rm -f "$zip_path"
  if command -v python3 >/dev/null 2>&1; then
    python3 - "$zip_path" "$entry_name" <<'PY'
import os
import stat
import sys
import zipfile

zip_path = sys.argv[1]
entry_name = sys.argv[2].rstrip("/")

def write_directory(zf, path, arcname):
    if not arcname.endswith("/"):
        arcname += "/"
    info = zipfile.ZipInfo(arcname)
    info.external_attr = (os.stat(path).st_mode & 0xFFFF) << 16
    zf.writestr(info, b"")

with zipfile.ZipFile(zip_path, "w", compression=zipfile.ZIP_DEFLATED) as zf:
    write_directory(zf, entry_name, entry_name)
    for root, dirs, files in os.walk(entry_name):
        dirs[:] = sorted(d for d in dirs if d != "__MACOSX")
        files = sorted(f for f in files if f != ".DS_Store")
        for directory in dirs:
            path = os.path.join(root, directory)
            write_directory(zf, path, path)
        for filename in files:
            path = os.path.join(root, filename)
            info = zipfile.ZipInfo.from_file(path, path)
            if stat.S_ISREG(os.stat(path).st_mode):
                with open(path, "rb") as fh:
                    zf.writestr(info, fh.read(), compress_type=zipfile.ZIP_DEFLATED)
PY
  else
    zip -q -r "$zip_path" "$entry_name" -x "*/.DS_Store" "*/__MACOSX/*"
  fi
}

(
  cd "$DIST_DIR"
  create_zip "$ZIP_NAME" "$PACKAGE_NAME"
)

(
  cd "$MANUAL_PACKAGE_DIR"
  create_zip "$DIST_DIR/$MANUAL_ZIP_NAME" "AnkiSpireLinkSts2"
)

echo "$DIST_DIR/$ZIP_NAME"
echo "$DIST_DIR/$MANUAL_ZIP_NAME"
