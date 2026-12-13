#!/usr/bin/env bash
# Removes what `aspire deploy` of this example created in the resource group, then purges the soft-deleted
# API Management service and Foundry account so their names and quota are free again. The resource group itself
# is never deleted (the deployment only ever had rights inside it).
#
#   ./teardown.sh            list what would be deleted
#   ./teardown.sh --yes      delete and purge
#
# The resource group and subscription come from AZURE_RESOURCE_GROUP / AZURE_SUBSCRIPTION_ID, or from this
# AppHost's user-secrets (Azure:ResourceGroup, Azure:SubscriptionId), the same place `aspire deploy` reads them.
# What is deleted: every resource tagged purpose=aipp-test, plus every resource listed as an output of the
# deployments Aspire made (named after the AppHost's resources, "ai-*"), which also covers any that went untagged.
set -euo pipefail
shopt -s inherit_errexit 2>/dev/null || true
cd "$(dirname "$0")"

apply=false
[[ "${1:-}" == "--yes" ]] && apply=true

secret() { dotnet user-secrets list 2>/dev/null | sed -n "s/^$1 = //p"; }
rg="${AZURE_RESOURCE_GROUP:-$(secret 'Azure:ResourceGroup')}"
sub="${AZURE_SUBSCRIPTION_ID:-$(secret 'Azure:SubscriptionId')}"
tag="${TEARDOWN_TAG:-purpose=aipp-test}"
prefix="${TEARDOWN_DEPLOYMENT_PREFIX:-ai-}"
[[ -n "$rg" && -n "$sub" ]] || { echo "Set Azure:ResourceGroup and Azure:SubscriptionId (user-secrets) or the env vars." >&2; exit 1; }
az_() { az "$@" --subscription "$sub"; }

location="$(az_ group show -n "$rg" --query location -o tsv)"
echo "Resource group $rg ($location), tag $tag, deployments $prefix*"

ids="$( {
  # az refuses --tag together with -g; the group filter below keeps only this group's resources.
  az_ resource list --tag "$tag" --query '[].id' -o tsv
  for d in $(az_ deployment group list -g "$rg" --query "[?starts_with(name, '$prefix')].name" -o tsv); do
    az_ deployment group show -g "$rg" -n "$d" --query 'properties.outputResources[].id' -o tsv
  done
} | tr -d '\r' | awk 'NF' | sort -u)"

# Only top-level resources: a child goes with its parent. And only resources inside this group.
top="$(echo "$ids" | grep -i "/resourceGroups/$rg/providers/" | awk -F/ 'NF==9' || true)"
if [[ -z "$top" ]]; then echo "Nothing to delete."; else echo "$top" | sed 's/^/  /'; fi

apim="$(echo "$top" | awk -F/ 'tolower($7)=="microsoft.apimanagement" && tolower($8)=="service" {print $9}')"
cog="$(echo "$top" | awk -F/ 'tolower($7)=="microsoft.cognitiveservices" && tolower($8)=="accounts" {print $9}')"

if ! $apply; then
  echo "Dry run. Run with --yes to delete these and purge API Management: ${apim:-none}, Foundry: ${cog:-none}."
  exit 0
fi

# Dependants first: apps before their environment, the gateway before the model it calls, identities last.
order=(microsoft.app/containerapps microsoft.app/managedenvironments microsoft.apimanagement/service
       microsoft.cognitiveservices/accounts microsoft.insights/components microsoft.operationalinsights/workspaces
       microsoft.containerregistry/registries microsoft.storage/storageaccounts microsoft.managedidentity/userassignedidentities)
delete() { [[ -z "$1" ]] && return 0; echo "$1" | while read -r id; do echo "delete $id"; az_ resource delete --ids "$id" -o none || echo "  failed: $id" >&2; done; }
rest="$top"
for type in "${order[@]}"; do
  batch="$(echo "$rest" | awk -F/ -v t="$type" 'tolower($7"/"$8)==t')"
  delete "$batch"
  rest="$(echo "$rest" | awk -F/ -v t="$type" 'tolower($7"/"$8)!=t')"
done
delete "$rest"

# Soft delete: API Management keeps a deleted service 48 hours, Foundry/Cognitive Services keeps an account 48
# hours, both holding the name (and the account its quota). Purging is a subscription-scope operation; with
# rights only in the resource group it may be refused, and the names are then free after 48 hours.
for name in $apim; do
  echo "purge API Management $name"
  az_ apim deletedservice purge --service-name "$name" --location "$location" -o none || echo "  purge refused or not needed: $name" >&2
done
for name in $cog; do
  echo "purge Foundry account $name"
  az_ cognitiveservices account purge -n "$name" -g "$rg" -l "$location" -o none || echo "  purge refused or not needed: $name" >&2
done

# The deployment records only hold names and outputs; removing them keeps the next teardown's list honest.
for d in $(az_ deployment group list -g "$rg" --query "[?starts_with(name, '$prefix')].name" -o tsv); do
  az_ deployment group delete -g "$rg" -n "$d" --no-wait -o none || true
done

echo "Left in $rg:"; az_ resource list -g "$rg" --query '[].id' -o tsv | sed 's/^/  /'
echo "Aspire remembers the deployment locally; deploy afresh with: aspire deploy --clear-cache"
