#!/usr/bin/env sh
# Chooses where the TypeScript and Go AppHosts get the Agentics hosting kit from.
#
#   ./use-kit.sh /path/to/kit-checkout   reference the kit's project from source (and run its emulator from source)
#   ./use-kit.sh --nuget <version>       reference the published package (the committed state)
#
# Their aspire.config.json lists the kit under "packages". Aspire accepts a NuGet version or a path to a .csproj
# there, but not a variable, so this script rewrites that one value. A source path is absolute and specific to your
# machine: run `./use-kit.sh --nuget <version>` before committing.
set -eu
here="$(cd "$(dirname "$0")" && pwd)"
if [ "${1:-}" = "--nuget" ]; then
  value="${2:?usage: $0 --nuget <version>}"
else
  kit="${1:-${AGENTICS_AI_KIT_SOURCE:-}}"
  if [ -z "$kit" ] || [ ! -f "$kit/src/Aspire.Hosting.AI/Aspire.Hosting.AI.csproj" ]; then
    echo "usage: $0 <kit checkout containing src/Aspire.Hosting.AI> | --nuget <version>" >&2
    exit 2
  fi
  kit="$(cd "$kit" && pwd)"
  value="$kit/src/Aspire.Hosting.AI/Aspire.Hosting.AI.csproj"
fi
for config in "$here"/typescript/*/aspire.config.json "$here"/go/*/aspire.config.json; do
  sed -i.bak -E "s#(\"Agentics\.Extensions\.Aspire\.AI\": )\"[^\"]*\"#\1\"$value\"#" "$config" && rm -f "$config.bak"
  echo "$(basename "$(dirname "$config")") ($(basename "$(dirname "$(dirname "$config")")")): $value"
done
[ "${1:-}" = "--nuget" ] || echo "and for the platform emulator from source: export AGENTICS_AI_KIT_SOURCE=$kit"
