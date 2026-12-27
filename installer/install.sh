#!/usr/bin/env bash
set -euo pipefail

# Cross-platform installer script for Battery Life (Linux, macOS, WSL, Git Bash/MSYS).
# Downloads the latest GitHub Release bundle including Battery Life.exe, Sound/*.wav, and resources.
#
# Usage:
#   curl -fsSL https://github.com/tharun-kumar-r/Battery-Life/releases/latest/download/install.sh | bash
#   ./install.sh --version v2.0.1 --dir "$HOME/.local/share/Battery-Life"
#   ./install.sh --local
#   ./install.sh --uninstall

REPO="tharun-kumar-r/Battery-Life"
VERSION="latest"
INSTALL_DIR=""
LOCAL_MODE=0
UNINSTALL=0

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]:-$0}")" 2>/dev/null && pwd || pwd)"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --repo)
      REPO="$2"
      shift 2
      ;;
    --version)
      VERSION="$2"
      shift 2
      ;;
    --dir)
      INSTALL_DIR="$2"
      shift 2
      ;;
    --local)
      LOCAL_MODE=1
      shift
      ;;
    --uninstall)
      UNINSTALL=1
      shift
      ;;
    -h|--help)
      sed -n '3,11p' "${BASH_SOURCE[0]:-$0}" | sed 's/^# \{0,1\}//'
      exit 0
      ;;
    *)
      echo "Unknown option: $1" >&2
      exit 1
      ;;
  esac
done

OS_NAME="$(uname -s)"
IS_WINDOWS_ENV=0
case "$OS_NAME" in
  MINGW*|MSYS*|CYGWIN*)
    IS_WINDOWS_ENV=1
    DEFAULT_DIR="${LOCALAPPDATA:-$HOME/AppData/Local}/Programs/Battery Life"
    ;;
  Darwin)
    DEFAULT_DIR="$HOME/Applications/Battery Life"
    ;;
  Linux)
    if grep -qiE "(microsoft|wsl)" /proc/version 2>/dev/null; then
      IS_WINDOWS_ENV=1
    fi
    DEFAULT_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/battery-life"
    ;;
  *)
    DEFAULT_DIR="$HOME/battery-life"
    ;;
esac

if [[ -z "$INSTALL_DIR" ]]; then
  INSTALL_DIR="$DEFAULT_DIR"
fi

# On Windows shells (Git Bash / MSYS / Cygwin), delegate to PowerShell installer if available
if [[ "$OS_NAME" == MINGW* || "$OS_NAME" == MSYS* || "$OS_NAME" == CYGWIN* ]]; then
  if command -v powershell.exe >/dev/null 2>&1 && [[ -f "$SCRIPT_DIR/install.ps1" ]]; then
    PS_ARGS=(-NoProfile -ExecutionPolicy Bypass -File "$SCRIPT_DIR/install.ps1")
    [[ "$LOCAL_MODE" -eq 1 ]] && PS_ARGS+=(-Local)
    [[ "$UNINSTALL" -eq 1 ]] && PS_ARGS+=(-Uninstall)
    [[ "$VERSION" != "latest" ]] && PS_ARGS+=(-Version "$VERSION")
    exec powershell.exe "${PS_ARGS[@]}"
  fi
fi

if [[ "$UNINSTALL" -eq 1 ]]; then
  echo "Removing Battery Life from: $INSTALL_DIR"
  rm -rf "$INSTALL_DIR"
  echo "Uninstall complete."
  exit 0
fi

verify_required_files() {
  local root="$1"
  local missing=0
  for rel in "Battery Life.exe" "Sound/charged.wav" "Sound/uncharged.wav"; do
    if [[ ! -s "$root/$rel" ]]; then
      echo "ERROR: Missing or empty required file: $rel" >&2
      missing=1
    fi
  done
  [[ "$missing" -eq 0 ]]
}

require_cmd() {
  if ! command -v "$1" >/dev/null 2>&1; then
    echo "ERROR: Required command '$1' is not installed." >&2
    exit 1
  fi
}

TMP_DIR=""
cleanup() {
  if [[ -n "$TMP_DIR" && -d "$TMP_DIR" ]]; then
    rm -rf "$TMP_DIR"
  fi
}
trap cleanup EXIT

SOURCE_DIR=""
if [[ "$LOCAL_MODE" -eq 1 || -f "$SCRIPT_DIR/Battery Life.exe" ]]; then
  SOURCE_DIR="$SCRIPT_DIR"
  echo "Installing from local package: $SOURCE_DIR"
else
  require_cmd curl
  require_cmd unzip

  if [[ "$VERSION" == "latest" ]]; then
    API_URL="https://api.github.com/repos/$REPO/releases/latest"
  else
    API_URL="https://api.github.com/repos/$REPO/releases/tags/$VERSION"
  fi

  echo "Fetching release info from: $API_URL"
  RELEASE_JSON="$(curl -fsSL -H "User-Agent: Battery-Life-Installer" "$API_URL")"

  ZIP_URL="$(printf '%s' "$RELEASE_JSON" | grep -oE '"browser_download_url":[[:space:]]*"[^"]*Battery-Life-[^"]*-win-x64\.zip"' | head -n1 | sed -E 's/.*"([^"]+)"$/\1/')"
  if [[ -z "$ZIP_URL" ]]; then
    echo "ERROR: Could not locate Battery-Life-*-win-x64.zip in release '$VERSION'." >&2
    exit 1
  fi

  TMP_DIR="$(mktemp -d)"
  ZIP_PATH="$TMP_DIR/battery-life.zip"
  EXTRACT_DIR="$TMP_DIR/extracted"

  echo "Downloading: $ZIP_URL"
  curl -fSL -o "$ZIP_PATH" "$ZIP_URL"

  echo "Extracting package..."
  unzip -q "$ZIP_PATH" -d "$EXTRACT_DIR"
  SOURCE_DIR="$EXTRACT_DIR"
fi

verify_required_files "$SOURCE_DIR"

mkdir -p "$INSTALL_DIR"
cp -R "$SOURCE_DIR"/. "$INSTALL_DIR"/

verify_required_files "$INSTALL_DIR"

echo ""
echo "Battery Life bundle installed to: $INSTALL_DIR"
echo "Included resources:"
echo "  - Battery Life.exe"
echo "  - Sound/charged.wav"
echo "  - Sound/uncharged.wav"

if [[ "$IS_WINDOWS_ENV" -eq 0 ]]; then
  echo ""
  echo "NOTE: Battery Life is currently a Windows desktop app (.NET 10 WinForms + Win32 power APIs)."
  echo "      It does not run natively on $OS_NAME."
  if command -v wine >/dev/null 2>&1; then
    echo "      Wine was detected. You can try running it with:"
    echo "        wine \"$INSTALL_DIR/Battery Life.exe\""
  else
    echo "      Transfer the folder to a Windows 10/11 PC (with .NET 10 Desktop Runtime) to run it."
  fi
fi
