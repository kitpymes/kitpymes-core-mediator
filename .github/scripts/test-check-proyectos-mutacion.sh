#!/usr/bin/env bash
# Prueba check-proyectos-mutacion.sh en repos de git temporales: tiene que fallar con un proyecto de tests
# sin su librería y con una librería sin tests que no está en la lista; y pasar si todas tienen tests o están
# en la lista, y sin contar los proyectos de apoyo de tests/.
set -u
script="$(cd "$(dirname "$0")" && pwd)/check-proyectos-mutacion.sh"
dir=$(mktemp -d)
trap 'rm -rf "$dir"' EXIT
fallos=0
repo() { # nombre, ficheros...
  local r="$dir/$1"; shift
  mkdir -p "$r"; git -C "$r" init -q
  for f in "$@"; do mkdir -p "$r/$(dirname "$f")"; : > "$r/$f"; done
  git -C "$r" add -A > /dev/null 2>&1
  echo "$r"
}
espera() { # codigo esperado, repo, salida esperada (o "-")
  local salida; salida=$(bash "$script" "$2" 2> /dev/null); local real=$?
  [ "$real" -ne 0 ] && real=1
  if [ "$real" -ne "$1" ]; then echo "MAL: $(basename "$2") dio $real y se esperaba $1"; fallos=1
  elif [ "$3" != "-" ] && [ "$salida" != "$3" ]; then echo "MAL: $(basename "$2") listó '$salida' y se esperaba '$3'"; fallos=1
  else echo "bien: $(basename "$2") -> $real"; fi
}
espera 0 "$(repo bueno A/A.csproj A.Tests/A.Tests.csproj B/B.csproj B.Tests/B.Tests.csproj tests/Apoyo/Apoyo.csproj)" $'A\nB'
espera 1 "$(repo sin-libreria A.Tests/A.Tests.csproj)" -
espera 1 "$(repo tests-lejos A/A.csproj otra/A.Tests/A.Tests.csproj)" -
espera 1 "$(repo sin-tests A/A.csproj A.Tests/A.Tests.csproj B/B.csproj)" -
r=$(repo excluido A/A.csproj A.Tests/A.Tests.csproj B/B.csproj .github/mutacion-sin-tests.txt); echo B > "$r/.github/mutacion-sin-tests.txt"
espera 0 "$r" A
r=$(repo excluido-otro A/A.csproj A.Tests/A.Tests.csproj B/B.csproj .github/mutacion-sin-tests.txt); echo BB > "$r/.github/mutacion-sin-tests.txt"
espera 1 "$r" -
exit $fallos
