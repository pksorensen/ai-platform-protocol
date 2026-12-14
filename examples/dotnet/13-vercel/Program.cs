// 13 · Vercel AI Gateway as the upstream, with the platform holding the gateway keys
// Without keys: Vercel__Emulated=true aspire start   (the kit's AI Gateway emulator; no account, no secret, no credit)
//   It keeps the free tier's 5 requests a minute per model; Vercel__EmulatorPaidPlan=true lifts that.
// With keys:   dotnet user-secrets set Parameters:vercel-key ...     (an AI Gateway key; every mode)
//              dotnet user-secrets set Parameters:vercel-key-2 ...   (pool mode: one more per pool member, -2, -3, …)
// Key mode: Vercel:UpstreamKeys = shared (default) | pool, in appsettings.json or as Vercel__UpstreamKeys=pool in
//   the environment. There is no registration mode: minting AI Gateway keys needs a Vercel account access token.
// Run: aspire start    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7773
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = builder.Configuration.GetValue("Example:PlatformPort", 7773);
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
// Whatever the mode, a Vercel key never leaves the platform: apps only ever hold aip_ keys (§9.2).
ai.WithDataBoundary("global");   // unpinned gateway models are published as global, outside the default EU boundary
var vercel = builder.Configuration.GetSection("Vercel");
var mode = vercel["UpstreamKeys"] ?? "shared";
var poolSize = vercel.GetValue("PoolSize", 2);
if (mode == "registration")
    throw new InvalidOperationException(
        "Vercel:UpstreamKeys is 'registration', which Vercel AI Gateway cannot do here: minting a gateway key per " +
        "registration takes a Vercel account access token (api.vercel.com/v1/api-keys), not an AI Gateway key. Use shared or pool.");
if (mode is not ("shared" or "pool"))
    throw new InvalidOperationException($"Vercel:UpstreamKeys is '{mode}'; use shared or pool.");
if (mode == "pool" && poolSize < 2)
    throw new InvalidOperationException($"Vercel:PoolSize is {poolSize}; a pool needs at least 2 keys (vercel-key, vercel-key-2, …).");
void Vercel(VercelOptions v)
{
    // ai-reporting-user = the registration id (project/app/stage), never a person. Vercel bills each reporting write.
    v.Attribution = vercel.GetValue("Attribution", false);
    // At start the platform checks every id against the gateway's catalogue; "warn" starts anyway.
    v.UnknownModels = vercel["UnknownModels"] == "warn" ? VercelUnknownModels.Warn : VercelUnknownModels.Error;
    // All three answered 200 on a free-tier (hobby) AI Gateway account on 2026-12-13.
    v.Models(m => m
        .Add("chat-fast", "openai/gpt-5-mini")
        .Add("chat-open", "mistral/mistral-small")
        .Embeddings("embed", "mistral/mistral-embed")
        .Default("chat", "chat-fast"));
}

if (vercel.GetValue("Emulated", false))
{
    // Vercel:Emulated=true: the kit's AI Gateway emulator instead of the gateway. It brings its default key and one
    // seeded key per pool member, so no parameter here asks for a secret. It keeps the free tier's 5 requests a minute
    // per model unless Vercel:EmulatorPaidPlan=true; the conformance probe sends more than that, as it did live.
    var emulator = builder.AddVercelAIGateway("vercel").RunAsEmulator(e =>
    {
        e.WithPort(builder.Configuration.GetValue("Example:VercelPort", 7775));
        if (vercel.GetValue("EmulatorPaidPlan", false)) e.WithPaidPlan();
        if (Kit.VercelEmulator is { } project) e.FromSource(project);
    });
    var pool = mode == "pool" ? Enumerable.Range(2, poolSize - 1).Select(i => emulator.AddKey($"pool-{i}")).ToArray() : [];
    ai.WithVercelAIGateway(emulator, v =>
    {
        v.UpstreamKeys = mode == "pool" ? VercelUpstreamKeys.Pool(pool) : VercelUpstreamKeys.Shared;
        Vercel(v);
    });
}
else
{
    var vercelKey = builder.AddParameter("vercel-key", secret: true);
    ai.WithVercelAIGateway(vercelKey, (VercelOptions v) =>
    {
        // The pool's first key is vercel-key; the others are made by you at Vercel and given as vercel-key-2, -3, …
        v.UpstreamKeys = mode == "pool"
            ? VercelUpstreamKeys.Pool([.. Enumerable.Range(2, poolSize - 1).Select(i => builder.AddParameter($"vercel-key-{i}", secret: true))])
            : VercelUpstreamKeys.Shared;
        Vercel(v);
    });
}
// ------------------------------------------------------------------------

builder.Build().Run();
