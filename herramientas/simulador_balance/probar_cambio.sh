#!/usr/bin/env bash
# Mide un cambio de reglas sin tocar el juego: copia Core a una carpeta temporal, aplica ahí el cambio y corre el simulador.
#   ./probar_cambio.sh SALIDA MODO [opciones del simulador] -- Archivo.cs 'texto viejo' 'texto nuevo' [Archivo.cs viejo nuevo ...]
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
out="$(realpath -m "$1")"; mode="$2"; shift 2
options=()
while [[ $# -gt 0 && "$1" != "--" ]]; do options+=("$1"); shift; done
shift || true
work="$(mktemp -d)"; trap 'rm -rf "$work"' EXIT
cp -r "$here/../../Juego/Assets/Scripts/Core" "$work/Core"
mkdir "$work/sim"; cp "$here"/*.cs "$here"/*.csproj "$work/sim/"
while [[ $# -ge 3 ]]; do
  python3 - "$work/Core/$1" "$2" "$3" <<'PY'
import sys
path, old, new = sys.argv[1:]
text = open(path, encoding='utf-8').read()
if text.count(old) != 1: sys.exit(f"{path}: «{old}» aparece {text.count(old)} veces y tiene que ser una")
open(path, 'w', encoding='utf-8').write(text.replace(old, new))
PY
  shift 3
done
dotnet build "$work/sim/SimuladorBalance.csproj" -c Release -p:CoreDir="$work/Core" -v q --nologo >"$work/build.log" 2>&1 || { grep error "$work/build.log" | sort -u; exit 1; }
SIMULADOR_ASSETS="$here/../../Juego/Assets" dotnet "$work/sim/bin/Release/net8.0/SimuladorBalance.dll" "$mode" --salida "$out" "${options[@]}"
