#!/usr/bin/env bash
# Lista, uno por línea, los proyectos que muta el job mutation (Kitpymes.X con su Kitpymes.X.Tests al lado).
# Falla si un proyecto de tests no tiene su librería al lado, o si una librería no tiene proyecto de tests
# y no está en .github/mutacion-sin-tests.txt (una librería nueva sin tests no puede pasar en verde).
# Los proyectos de apoyo de la carpeta tests/ no cuentan. Uso: check-proyectos-mutacion.sh <raíz del repo>
set -euo pipefail
cd "$1"
excluidos=.github/mutacion-sin-tests.txt
fallo=0
for t in $(git ls-files '*.Tests.csproj' | grep -v -E '(^|/)tests/'); do
  src=$(basename "$t" .Tests.csproj)
  if [ "$t" != "$src.Tests/$src.Tests.csproj" ] || [ ! -f "$src/$src.csproj" ]; then
    echo "::error::$t no está junto a su librería $src/$src.csproj: no se mutaría." >&2; fallo=1
  else
    echo "$src"
  fi
done
for p in $(git ls-files '*.csproj' | grep -v -E '(^|/)tests/|\.Tests\.csproj$'); do
  src=$(basename "$p" .csproj)
  [ -f "$src.Tests/$src.Tests.csproj" ] && continue
  if [ -f "$excluidos" ] && grep -qx "$src" "$excluidos"; then continue; fi
  echo "::error::$src no tiene proyecto de tests ($src.Tests) ni está en $excluidos." >&2; fallo=1
done
exit $fallo
