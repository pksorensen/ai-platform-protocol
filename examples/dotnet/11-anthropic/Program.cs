// 11 · The Anthropic API, with the platform holding the keys at Anthropic
// Needs: dotnet user-secrets set Parameters:anthropic-key ...         (a Console-made API key; every mode)
//        dotnet user-secrets set Parameters:anthropic-key-1 ...       (pool only: further Console-made keys, -1 .. -PoolSize)
//        dotnet user-secrets set Parameters:anthropic-admin-key ...   (only with Anthropic:AdminKey=true)
// Key mode: Anthropic:UpstreamKeys = shared (default) | pool, Anthropic:Attribution = true (default) | false, in
//   appsettings.json or as Anthropic__UpstreamKeys=pool in the environment. See README.md for what each does.
// Run: aspire start    Then: AIP_MODELS=chat-fast dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7771
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7771;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
// Whatever the mode, an Anthropic key never leaves the platform: apps only ever hold aip_ keys (§9.2).
ai.WithDataBoundary("global");   // the kit declares Anthropic's models global (a.Geography), outside the default EU boundary
var anthropic = builder.Configuration.GetSection("Anthropic");
var mode = anthropic["UpstreamKeys"] ?? "shared";
var anthropicKey = builder.AddParameter("anthropic-key", secret: true);
ai.WithAnthropic(anthropicKey, a =>
{
    // The Anthropic API cannot create keys (they are made in the Console), so there is no key per registration here:
    // one key for everything, or a pool of keys you made yourself. Asked for only in the mode that uses them.
    a.UpstreamKeys = mode switch
    {
        "shared" => AnthropicUpstreamKeys.Shared,
        "pool" => AnthropicUpstreamKeys.Pool([.. Enumerable.Range(1, anthropic.GetValue("PoolSize", 1))
            .Select(i => builder.AddParameter($"anthropic-key-{i}", secret: true))]),
        _ => throw new InvalidOperationException($"Anthropic:UpstreamKeys is '{mode}'; use shared or pool."),
    };
    // One Anthropic user profile per registration, sent as anthropic-user-profile-id, so a safety action lands on
    // that registration and not on the whole organisation. Needs a key with the developer role or higher.
    a.Attribution = anthropic.GetValue("Attribution", true);
    // How those profiles are marked: reference_id starts with ReferencePrefix (default aipreg_), metadata aip-platform
    // is Instance (default derived from the platform's secret). Set them when the organisation names test profiles.
    a.ReferencePrefix = anthropic["ReferencePrefix"];
    a.Instance = anthropic["Instance"];
    // Reads usage and cost (per key the platform holds, key-wide; per profile it made), rate limits and key status.
    // One write: an admin's suspend or resume of a pool member sets that key inactive/active in the organisation.
    a.AdminKey = anthropic.GetValue("AdminKey", false) ? builder.AddParameter("anthropic-admin-key", secret: true) : null;
    a.Models(m => m
        .Add("chat-fast", "claude-haiku-5-5", openAIChat: true)
        .Add("chat", "claude-sonnet-5-5")
        .Add("chat-large", "claude-opus-5-5"));
});
// ------------------------------------------------------------------------

builder.Build().Run();
