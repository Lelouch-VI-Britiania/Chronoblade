#!/usr/bin/env bash
# System libraries for the Unity 6 Linux editor and headless batch mode.
set -euo pipefail

export DEBIAN_FRONTEND=noninteractive

sudo apt-get update
sudo apt-get install -y --no-install-recommends \
  ca-certificates \
  curl \
  xz-utils \
  python3 \
  xvfb \
  cpio \
  libasound2t64 \
  libc6-dev \
  libcap2 \
  libglu1-mesa \
  libgtk-3-0t64 \
  libncurses6 \
  libnotify4 \
  libnss3 \
  libvulkan1 \
  mesa-vulkan-drivers \
  libxtst6 \
  libxss1
