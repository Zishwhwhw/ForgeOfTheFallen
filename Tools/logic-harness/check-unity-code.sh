#!/usr/bin/env bash
# Компиляция Scripts/Data, View, Editor против заглушек Unity API (unity-stubs). Ловит ошибки наших типов и связей;
# точность самого Unity API проверяется только в Unity.
set -uo pipefail
cd "$(dirname "$0")"
DOTNET="${DOTNET:-$HOME/.dotnet/dotnet}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"$DOTNET" build FotF.UnityCode.csproj --nologo -v q -clp:NoSummary 2>&1 | grep -E "error|warning CS0(162|168|219)|Ошибок|Предупреждений|Build succeeded|Сборка успешно" | sed -e 's#.*/Assets/#Assets/#' -e 's# \[/.*##' | sort -u
code="${PIPESTATUS[0]}"; [ "$code" = 0 ] && echo "OK: Data/View/Editor компилируются против заглушек Unity"; exit "$code"
