#!/usr/bin/env bash
# Сборка State/Logic как в Unity (C# 9, netstandard2.1) и прогон EditMode-тестов Logic без Unity.
# Требует .NET SDK 8: ~/.dotnet/dotnet (ставится dotnet-install.sh --channel 8.0 --install-dir ~/.dotnet).
# Вывод: ошибки компиляции, упавшие тесты с причиной, итог.
set -uo pipefail
cd "$(dirname "$0")"
DOTNET="${DOTNET:-$HOME/.dotnet/dotnet}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"$DOTNET" test FotF.Logic.Tests.csproj --nologo -v q --logger "console;verbosity=normal" "$@" 2>&1 \
  | grep -v -E '^\s+(Пройден|Passed) ' | grep -v -E '^\s*$'
exit "${PIPESTATUS[0]}"
