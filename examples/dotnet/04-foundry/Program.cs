// 04 · Foundry
// The Foundry emulator behind the platform: a mirrored key per credential, scripted scenarios. No real Azure key.
// Run: aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7704
var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7704;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// The Foundry emulator: one account, one deployment. The account key is fictional.
const string Account = "tangkraft-se", AccountKey = "tangkraft-local-account-key";
var foundry = Kit.FoundryEmulator is { } foundryProject
    ? builder.AddDotnetProject("foundry", foundryProject, o => o.ExcludeLaunchProfile = true)
        .WithHttpEndpoint(port: 7714, targetPort: 7714, name: "http", isProxied: false)
        .WithEnvironment("FOUNDRY_EMULATOR_JSON", System.Text.Json.JsonSerializer.Serialize(new Aspire.Hosting.Foundry.FoundrySeed(
            Accounts: [new(Account, "00000000-0000-4000-8000-00000000a1a1", "rg-tangkraft-ai", "swedencentral", "AIServices",
                Deployments: [new("gpt-5-mini", "gpt-5-mini", "2025-08-07", "OpenAI", "DataZoneStandard", 100)],
                Keys: [new("key1", AccountKey)])],
            Behaviour: new(RequireAuth: true, AllowSimKeys: true))))
        .WithHttpHealthCheck("/healthz").GetEndpoint("http")
    : builder.AddFoundryEmulator("foundry", o => o.HostPort = 7714)
        .WithAccount(Account, a => { a.WithDeployment("gpt-5-mini", "gpt-5-mini", "2025-08-07", "DataZoneStandard"); a.WithKeys(AccountKey); })
        .GetEndpoint("http");

// ---- the upstream: the only part that differs between the examples ----
ai.WithFoundry(foundry, Account, AccountKey, m => m
    .Model("chat-eu", "gpt-5-mini", "gpt-5-mini", ["SE"])
    .Default("chat", "chat-eu"));
// ------------------------------------------------------------------------

builder.Build().Run();
