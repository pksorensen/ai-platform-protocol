#!/usr/bin/env sh
# Chooses where the TypeScript and Go AppHosts get the Agentics hosting kit from.
#
#   ./use-kit.sh /path/to/kit-checkout   reference the kit's project from source (and run its emulator from source)
#   ./use-kit.sh --nuget <version>       reference the published package (the committed state)
#
# Their aspire.config.json lists the kit under "packages". Aspire accepts a NuGet version or a path to a .csproj
# there, but not a variable, so this script rewrites those values: every Agentics.Extensions.Aspire.<Name> entry
# (AI today; Hetzner, Anthropic, OpenAIOrganization, VercelAIGateway, Foundry … when an AppHost lists them) becomes
# the version, or <kit>/src/Aspire.Hosting.<Name>/Aspire.Hosting.<Name>.csproj. A source path is absolute and
# specific to your machine: run `./use-kit.sh --nuget <version>` before committing.
set -eu
here="$(cd "$(dirname "$0")" && pwd)"
if [ "${1:-}" = "--nuget" ]; then
  version="${2:?usage: $0 --nuget <version>}"
  kit=""
else
  kit="${1:-${AGENTICS_AI_KIT_SOURCE:-}}"
  if [ -z "$kit" ] || [ ! -f "$kit/src/Aspire.Hosting.AI/Aspire.Hosting.AI.csproj" ]; then
    echo "usage: $0 <kit checkout containing src/Aspire.Hosting.AI> | --nuget <version>" >&2
    exit 2
  fi
  kit="$(cd "$kit" && pwd)"
fi
for config in "$here"/typescript/*/aspire.config.json "$here"/go/*/aspire.config.json; do
  [ -f "$config" ] || continue
  names="$(grep -oE '"Agentics\.Extensions\.Aspire\.[A-Za-z0-9]+"[[:space:]]*:' "$config" | sed -E 's/^"Agentics\.Extensions\.Aspire\.([A-Za-z0-9]+)".*/\1/' | sort -u)"
  for name in $names; do
    if [ -n "$kit" ]; then
      value="$kit/src/Aspire.Hosting.$name/Aspire.Hosting.$name.csproj"
      [ -f "$value" ] || { echo "$config: the kit at $kit has no src/Aspire.Hosting.$name" >&2; exit 2; }
    else
      value="$version"
    fi
    sed -i.bak -E "s#(\"Agentics\.Extensions\.Aspire\.$name\"[[:space:]]*:[[:space:]]*)\"[^\"]*\"#\1\"$value\"#" "$config" && rm -f "$config.bak"
    echo "$(basename "$(dirname "$config")") ($(basename "$(dirname "$(dirname "$config")")")): Agentics.Extensions.Aspire.$name = $value"
  done
done
[ -z "$kit" ] || echo "and for the emulators from source: export AGENTICS_AI_KIT_SOURCE=$kit"
