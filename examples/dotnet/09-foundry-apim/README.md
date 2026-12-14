# 09 · Foundry behind Azure API Management

The same platform as the other examples, in two modes of one AppHost:

- **`aspire run`**: the platform locally with a fake model, as in 01. Nothing in Azure. Port 7770.
- **`aspire deploy`**: the platform in Azure. API Management is the platform's origin, a Microsoft Foundry
  deployment is the model, and the control plane runs on Azure Container Apps. Every registration becomes an
  API Management product and every key a subscription, made by the control plane at runtime with its managed
  identity (`azure-apim` native keys, `keys: caller`).

`ai.PublishAsAzureApiManagement(...)` (kit package `Agentics.Extensions.Aspire.AI.Azure`) adds this
publish-mode shape; `RunAsEmulator` stays the run-mode shape.

## What gets deployed

| Resource | SKU | Role |
| --- | --- | --- |
| API Management | Basic v2, 1 unit | origin: `/.well-known/ai-platform`, `/api/v1/*`, sign-in → control plane; `/openai/*` → Foundry |
| Foundry (AIServices) account | S0, local auth off | the model service |
| model deployment `gpt-5-mini` | DataZoneStandard (EU), 50k TPM | what platform model `chat-eu` routes to |
| Container Apps environment + app `ai-platform` | consumption, 1 replica | the control plane, state on an Azure Files volume at `/data` |
| Container registry | Basic | the control plane's image, built from the kit checkout |
| Application Insights + 2 Log Analytics workspaces | pay per GB | gateway diagnostics, container logs |
| 3 user-assigned identities, 3 role assignments | | gateway → Foundry (Cognitive Services User), control plane → API Management (Service Contributor), apps → registry |

The policies are the ones in the kit's `samples/ai-platform/apim/policies/`: the global one, the
`aip-registration-gate` fragment, and the API policies for `aip-openai` and `aip-platform`. Every resource is
tagged `purpose=aipp-test`, `delete-after=2026-12-20` (change them in `Program.cs`).

## Settings

Kept in user-secrets, never in a file of the repository:

```sh
dotnet user-secrets set Azure:SubscriptionId <subscription-id>
dotnet user-secrets set Azure:Location swedencentral
dotnet user-secrets set Azure:ResourceGroup <existing-resource-group>
dotnet user-secrets set Azure:AllowResourceGroupCreation false
```

The same settings as environment variables, if user-secrets are not picked up: `Azure__SubscriptionId`,
`Azure__Location`, `Azure__ResourceGroup`, `Azure__AllowResourceGroupCreation`.

Rights needed: Owner (or Contributor plus User Access Administrator) on the resource group. Nothing is deployed at
subscription scope. Sign in with `az login` first; `aspire deploy` uses that sign-in.

The subscription must have these resource providers registered (a subscription-scope action that an Owner of
only the resource group cannot do): `Microsoft.ApiManagement`, `Microsoft.App`, `Microsoft.CognitiveServices`,
`Microsoft.ContainerRegistry`, `Microsoft.OperationalInsights`, `Microsoft.Insights`, `Microsoft.Storage`,
`Microsoft.ManagedIdentity`. Check with `az provider show -n <namespace> --query registrationState`.

`aspire publish` writes a subscription-scope `main.bicep` that declares the resource group. `aspire deploy` does
not use it (it deploys each module into the existing group); do not deploy it by hand.

The example builds from a kit checkout (`AGENTICS_AI_KIT_SOURCE`) or from NuGet (`-p:AgenticsAiKitVersion=x.y.z`):
the kit's release pipeline packs `Agentics.Extensions.Aspire.AI.Azure` with the other packages from the first
release after 2026-12-14. It builds on the API Management and Foundry hosting integrations, which are previews in
Aspire 17, so the package depends on their preview versions.

## Deploy, try, remove

```sh
export AGENTICS_AI_KIT_SOURCE=<path to a checkout of the kit>
aspire publish -o ./out      # optional: writes the Bicep, deploys nothing
aspire deploy                # ~10–15 minutes the first time
```

`aspire deploy` ends with the gateway URL (output `ai-apim` → `gatewayUrl`). The conformance probe against it:

```sh
dotnet run --project $AGENTICS_AI_KIT_SOURCE/tests/AIPlatform.ConformanceProbe -- https://<gateway>.azure-api.net
```

Remove everything again (dry run first; the resource group stays):

```sh
./teardown.sh
./teardown.sh --yes
```

## Things to know

- **Sign-in is the demo device page**, limited to one fictional non-admin user (`mikkel.lund@tangkraft.test`).
  Anyone with the URL can sign in as that user, so a deployment is for tests, lives for days, and its token
  limits are the tier caps. Add users with `ai.WithUser(...)`; the probe's kill-switch check needs an admin
  (`--admin-user`) and is skipped without one.
- **The control plane's own URL** (`https://ai-platform.<env>.<region>.azurecontainerapps.io`) also answers. It
  states the gateway URL as its origin, and no inference passes through it, but it is not hidden.
- **Bearer keys**: OpenAI SDKs send `Authorization: Bearer <key>`. A deploy step turns on
  `subscriptionKeyParameterNames.bearer` on `aip-openai` after API Management is provisioned, since the
  Bicep version Aspire writes does not know the property.
- **Costs while it runs** (list prices, Sweden Central): API Management Basic v2 ≈ $0.27/hour, the rest a few
  cents an hour plus tokens. Remove it when done.
