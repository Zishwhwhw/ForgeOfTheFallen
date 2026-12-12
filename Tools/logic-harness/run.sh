#!/usr/bin/env bash
# Сборка State/Logic как в Unity (C# 9, netstandard2.1) и прогон EditMode-тестов Logic без Unity.
# Требует .NET SDK 8: ~/.dotnet/dotnet (ставится dotnet-install.sh --channel 8.0 --install-dir ~/.dotnet).
set -euo pipefail
cd "$(dirname "$0")"
DOTNET="${DOTNET:-$HOME/.dotnet/dotnet}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"$DOTNET" test FotF.Logic.Tests.csproj --nologo -v q "$@"
