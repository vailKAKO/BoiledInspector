#!/usr/bin/env bash
set -euo pipefail
check=false
case "${1:-}" in
  --check) check=true ;;
  '') ;;
  --help|-h)
    cat <<'HELP'
Builds the two Roslyn DLLs of the package, runs their tests, and puts them into the package, where Unity loads them as analyzers
(label RoslynAnalyzer, no platform):
  Runtime/Generator/BoiledInspector.SourceGenerator.dll  the source generator behind [KSerializeField] on partial classes, always on
  Analyzers/BoiledInspector.Analyzers.dll                 the KI0005 analyzer, on only with Project Settings > BoiledInspector > Compile-time checks
Needs the .NET SDK 8 or later (DOTNET=<path> to use one that is not on PATH). Users of the package do not: the DLLs are committed.

  Tools/build_source_generator.sh           test, build, copy the DLLs into the package
  Tools/build_source_generator.sh --check   test and build, then compare with the DLLs in the package instead of copying;
                                            exit 1 when one differs (the build is deterministic: same sources, same bytes)
set -euo pipefail
HELP
    exit 0 ;;
  *) echo "Unknown option: $1 (see --help)" >&2; exit 2 ;;
esac

repo="$(cd "$(dirname "$0")/.." && pwd)"
sources="$repo/SourceGenerators~"
package="$repo/Packages/com.kakogames.boiledinspector"
dlls=(
  "BoiledInspector.SourceGenerator|BoiledInspector.SourceGenerator.dll|Runtime/Generator"
  "BoiledInspector.Analyzers|BoiledInspector.Analyzers.dll|Analyzers"
)
dotnet="${DOTNET:-dotnet}"
if ! command -v "$dotnet" >/dev/null 2>&1; then
  echo "No .NET SDK found. Install one (8 or later) or set DOTNET to its dotnet executable." >&2
  exit 2
fi

"$dotnet" test "$sources/BoiledInspector.SourceGenerator.Tests/BoiledInspector.SourceGenerator.Tests.csproj" -c Release --nologo -v quiet
hash() { shasum -a 256 "$1" | cut -d' ' -f1; }
differs=0
for entry in "${dlls[@]}"; do
  IFS='|' read -r project name folder <<< "$entry"
  "$dotnet" build "$sources/$project/$project.csproj" -c Release --nologo -v quiet
  built="$sources/$project/bin/Release/netstandard2.0/$name"
  target="$package/$folder/$name"

  if LC_ALL=C grep -q -F "$repo" "$built"; then
    echo "$name contains the path of this checkout; it must not be committed. Check PathMap in $project.csproj." >&2
    exit 1
  fi

  if "$check"; then
    if [ ! -f "$target" ]; then
      echo "No $name in the package yet: ${target#"$repo"/}" >&2
      differs=1
    elif cmp -s "$built" "$target"; then
      echo "${target#"$repo"/} is the one these sources build: $(hash "$target")"
    else
      echo "${target#"$repo"/} differs from the one these sources build." >&2
      echo "  package: $(hash "$target")" >&2
      echo "  built:   $(hash "$built")" >&2
      differs=1
    fi
    continue
  fi

  mkdir -p "$(dirname "$target")"
  cp "$built" "$target"
  echo "Copied to ${target#"$repo"/}: $(hash "$target")"
done

if "$check"; then exit "$differs"; fi
echo "Unity reimports them on the next focus or 'uloop compile'. A new DLL needs its import settings once (see docs/development.md)."
