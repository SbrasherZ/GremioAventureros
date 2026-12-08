#!/bin/bash
# Compiles Core, Game and the EditMode tests outside Unity and runs them by reflection.
# Usage: bash probar.sh [FixtureNameFilter]   Output: PASS/FAIL per test and a TOTAL line.
D="$(cd "$(dirname "$0")" && pwd)"
OUT="${OUT:-$(cygpath -w "${TEMP:-/tmp}")\gremio_build}"; export OUT; mkdir -p "$(cygpath -u "$OUT")"
[ -f "$D/corredor/out/runner.dll" ] || dotnet build -c Release -o "$D/corredor/out" "$D/corredor/runner.csproj" >/dev/null || exit 1
cd "$D/../../Juego" && python "$D/compilar.py" AdventurersGuild.Core AdventurersGuild.Game AdventurersGuild.Core.Tests || exit 1
cp -n "$D/corredor/out/nunit.framework.dll" "$(cygpath -u "$OUT")/" 2>/dev/null
cd "$(cygpath -u "$OUT")" && dotnet "$D/corredor/out/runner.dll" "$OUT" "$OUT\AdventurersGuild.Core.Tests.dll" "$1"
