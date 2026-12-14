// 11 · The Anthropic API, with the platform holding the keys at Anthropic
// Without keys: Anthropic__Emulated=true aspire start   (the kit's Anthropic emulator; no account, no secret, no money)
// With keys:   dotnet user-secrets set Parameters:anthropic-key ...         (a Console-made API key; every mode)
//              dotnet user-secrets set Parameters:anthropic-key-1 ...       (pool only: further Console-made keys, -1 .. -PoolSize)
//              dotnet user-secrets set Parameters:anthropic-admin-key ...   (only with Anthropic:AdminKey=true)
// Key mode: Anthropic:UpstreamKeys = shared (default) | pool, Anthropic:Attribution = true (default) | false, in
//   appsettings.json or as Anthropic__UpstreamKeys=pool in the environment; the same toggles work emulated.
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
var poolSize = anthropic.GetValue("PoolSize", 1);
if (mode is not ("shared" or "pool"))
    throw new InvalidOperationException($"Anthropic:UpstreamKeys is '{mode}'; use shared or pool.");
void Anthropic(AnthropicOptions a)
{
    // One Anthropic user profile per registration, sent as anthropic-user-profile-id, so a safety action lands on
    // that registration and not on the whole organisation. Needs a key with the developer role or higher.
    a.Attribution = anthropic.GetValue("Attribution", true);
    // How those profiles are marked: reference_id starts with ReferencePrefix (default aipreg_), metadata aip-platform
    // is Instance (default derived from the platform's secret). Set them when the organisation names test profiles.
    a.ReferencePrefix = anthropic["ReferencePrefix"];
    a.Instance = anthropic["Instance"];
    a.Models(m => m
        .Add("chat-fast", "claude-haiku-5-5", openAIChat: true)
        .Add("chat", "claude-sonnet-5-5")
        .Add("chat-large", "claude-opus-5-5"));
}

if (anthropic.GetValue("Emulated", false))
{
    // Anthropic:Emulated=true: the kit's Anthropic emulator instead of Anthropic. It brings an API key, an admin key
    // and one seeded key per pool member, so no parameter here asks for a secret.
    var emulator = builder.AddAnthropicOrganization("anthropic").RunAsEmulator(e =>
    {
        e.WithPort(builder.Configuration.GetValue("Example:AnthropicPort", 7774));
        if (Kit.AnthropicEmulator is { } project) e.FromSource(project);
    });
    if (mode == "pool")
        for (var i = 1; i <= poolSize; i++) emulator.WithPoolKey(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
    ai.WithAnthropic(emulator, a =>
    {
        a.UpstreamKeys = mode == "pool" ? emulator.PoolUpstreamKeys() : AnthropicUpstreamKeys.Shared;
        Anthropic(a);
    });
}
else
{
    var anthropicKey = builder.AddParameter("anthropic-key", secret: true);
    ai.WithAnthropic(anthropicKey, a =>
    {
        // The Anthropic API cannot create keys (they are made in the Console), so there is no key per registration
        // here: one key for everything, or a pool of keys you made yourself. Asked for only in the mode that uses them.
        a.UpstreamKeys = mode == "pool"
            ? AnthropicUpstreamKeys.Pool([.. Enumerable.Range(1, poolSize)
                .Select(i => builder.AddParameter($"anthropic-key-{i}", secret: true))])
            : AnthropicUpstreamKeys.Shared;
        // Reads usage and cost (per key the platform holds, key-wide; per profile it made), rate limits and key status.
        // One write: an admin's suspend or resume of a pool member sets that key inactive/active in the organisation.
        a.AdminKey = anthropic.GetValue("AdminKey", false) ? builder.AddParameter("anthropic-admin-key", secret: true) : null;
        Anthropic(a);
    });
}
// ------------------------------------------------------------------------

builder.Build().Run();
