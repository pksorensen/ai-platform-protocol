// 10 · Hetzner Inference API, with the platform holding the keys at Hetzner
// Needs: dotnet user-secrets set Parameters:hetzner-key ...         (an inference token; every mode)
//        dotnet user-secrets set Parameters:hetzner-api-token ...   (a Hetzner API token; pool and registration only)
// Key mode: Hetzner:UpstreamKeys = shared (default) | pool | registration, in appsettings.json or as
//   Hetzner__UpstreamKeys=pool in the environment. See README.md for what each mode does at Hetzner.
// Run: aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7778
using System.Globalization;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7778;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
// Whatever the mode, a Hetzner key never leaves the platform: apps only ever hold aip_ keys (§9.2).
var hetzner = builder.Configuration.GetSection("Hetzner");
var mode = hetzner["UpstreamKeys"] ?? "shared";
var costCap = decimal.Parse(hetzner["CostCap"] ?? "1.00", CultureInfo.InvariantCulture);
var hetznerKey = builder.AddParameter("hetzner-key", secret: true);
ai.WithHetzner(hetznerKey, h =>
{
    // Asked for only when the platform mints tokens, so the shared mode needs one secret. Hetzner:CleanUp=true asks
    // for it in shared mode too: the platform then deletes the tokens it minted in an earlier pool or registration run.
    h.ApiToken = mode == "shared" && !hetzner.GetValue("CleanUp", false) ? null : builder.AddParameter("hetzner-api-token", secret: true);
    h.UpstreamKeys = mode switch
    {
        "shared" => HetznerUpstreamKeys.Shared,
        "pool" => HetznerUpstreamKeys.Pool(hetzner.GetValue("PoolSize", 2), costCap: costCap),
        "registration" => HetznerUpstreamKeys.PerRegistration(
            decimal.Parse(hetzner["EurPerMillionTokens"] ?? "0.40", CultureInfo.InvariantCulture), costCap),
        _ => throw new InvalidOperationException($"Hetzner:UpstreamKeys is '{mode}'; use shared, pool or registration."),
    };
    h.Labels["purpose"] = "aipp-example-10";   // on every token the platform mints, beside its own aip-* labels
    h.Models(m => m
        .Add("chat-eu", "zai-org/GLM-5.3-Flash")
        .Add("chat-large-eu", "zai-org/GLM-5.3")
        .Add("chat-de", "Aleph-Alpha/Kolibri-1")
        .Embeddings("embed-eu", "BAAI/bge-m3")
        .Default("chat", "chat-eu"));
});
// ------------------------------------------------------------------------

builder.Build().Run();
