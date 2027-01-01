#!/usr/bin/env bash
# Install Unity 6000.3.31f1 and WebGL support. Safe to rerun.
# License activation is not done here. The editor stays unlicensed until
# the account owner signs in.
set -euo pipefail

VERSION="6000.3.31f1"
CHANGESET="52445af23368"
ROOT="/opt/unity/${VERSION}"
CACHE="/var/tmp/unity-install"
EDITOR_URL="https://download.unity3d.com/download_unity/${CHANGESET}/LinuxEditorInstaller/Unity-${VERSION}.tar.xz"
WEBGL_URL="https://download.unity3d.com/download_unity/${CHANGESET}/LinuxEditorTargetInstaller/UnitySetup-WebGL-Support-for-Editor-${VERSION}.tar.xz"

download() {
  local url="$1"
  local dest="$2"
  if [[ -f "$dest" ]]; then
    return 0
  fi
  curl -fL --retry 4 --retry-delay 4 --retry-all-errors -o "${dest}.partial" "$url"
  mv "${dest}.partial" "$dest"
}

sudo mkdir -p "$ROOT" "$CACHE"

if [[ ! -x "$ROOT/Editor/Unity" ]]; then
  download "$EDITOR_URL" "$CACHE/Unity-${VERSION}.tar.xz"
  sudo rm -rf "$ROOT"
  sudo mkdir -p "$ROOT"
  sudo tar --no-same-owner -xJf "$CACHE/Unity-${VERSION}.tar.xz" -C "$ROOT"
fi

if [[ ! -d "$ROOT/Editor/Data/PlaybackEngines/WebGLSupport" ]]; then
  download "$WEBGL_URL" "$CACHE/UnitySetup-WebGL-Support-for-Editor-${VERSION}.tar.xz"
  sudo tar --no-same-owner -xJf "$CACHE/UnitySetup-WebGL-Support-for-Editor-${VERSION}.tar.xz" -C "$ROOT"
fi

if [[ ! -x "$ROOT/Editor/Unity" ]]; then
  echo "Unity editor binary is missing after install." >&2
  exit 1
fi

sudo ln -sfn "$ROOT/Editor/Unity" /usr/local/bin/unity-editor
echo "Unity ${VERSION} is installed at ${ROOT}/Editor/Unity"
