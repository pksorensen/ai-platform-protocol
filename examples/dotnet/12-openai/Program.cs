// 12 · OpenAI, with the platform holding the keys at OpenAI
// Without keys: OpenAI__Emulated=true aspire start   (the kit's OpenAI organisation emulator; no account, no secret)
// With keys:   dotnet user-secrets set Parameters:openai-admin-key ...   (an organisation admin key; pool and registration)
//              dotnet user-secrets set Parameters:openai-key ...         (a project API key; shared mode only)
// Key mode: OpenAI:UpstreamKeys = registration (default) | pool | shared, in appsettings.json or as
//   OpenAI__UpstreamKeys=pool in the environment; the same toggle works emulated. See README.md.
// Run: aspire start    Then: the conformance probe in README.md (the smoke clients send max_tokens, which OpenAI's
//   current chat models refuse; see README.md).
using System.Globalization;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = builder.Configuration.GetValue("Example:PlatformPort", 7776);
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
// Whatever the mode, an OpenAI key never leaves the platform: apps only ever hold aip_ keys (§9.2).
ai.WithDataBoundary("global");   // OpenAI's models are declared global (o.Geography), outside the default EU boundary
var openai = builder.Configuration.GetSection("OpenAI");
var mode = openai["UpstreamKeys"] ?? "registration";
decimal? Usd(string setting) => string.IsNullOrWhiteSpace(openai[setting]) ? null : decimal.Parse(openai[setting]!, CultureInfo.InvariantCulture);
var spendLimit = Usd("SpendLimitUsd") ?? 1.00m;

void OpenAI(OpenAIOptions o)
{
    o.UpstreamKeys = mode switch
    {
        "shared" => OpenAIUpstreamKeys.Shared,
        "pool" => OpenAIUpstreamKeys.Pool(openai.GetValue("PoolSize", 2),
            openai.GetValue("RotateMinutes", 0) is > 0 and var minutes ? TimeSpan.FromMinutes(minutes) : null, spendLimit),
        "registration" => OpenAIUpstreamKeys.PerRegistration(Usd("UsdPerMillionTokens"), spendLimit),
        _ => throw new InvalidOperationException($"OpenAI:UpstreamKeys is '{mode}'; use shared, pool or registration."),
    };
    // The one project the platform creates and mints in (pool and registration). Keep the aipp-test- prefix in a
    // shared organisation, so test projects are recognisable; OpenAI projects can only be archived, not deleted.
    o.ProjectName = openai["ProjectName"] ?? "aipp-test-example-12";
    o.Instance = openai["Instance"];   // marks the platform's service accounts; default derived from its secret
    o.Models(m => m
        .Add("chat-fast", "gpt-6.1-terra")
        .Add("chat", "gpt-6.2-sol")
        .Embeddings("embed", "text-embedding-3-small"));
}

if (openai.GetValue("Emulated", false))
{
    // OpenAI:Emulated=true: the kit's OpenAI organisation emulator instead of OpenAI. It brings a project key and an
    // admin key, so no parameter here asks for a secret, and in pool and registration mode the platform creates its
    // project, service accounts and keys at the emulator.
    var emulator = builder.AddOpenAIOrganization("openai").RunAsEmulator(e =>
    {
        e.WithPort(builder.Configuration.GetValue("Example:OpenAIPort", 7772));
        if (Kit.OpenAIEmulator is { } project) e.FromSource(project);
    });
    ai.WithOpenAIOrganization(emulator, OpenAI);
}
else
{
    // A project key is asked for only in shared mode; pool and registration mint their own keys with the admin key.
    IResourceBuilder<ParameterResource>? openaiKey = mode == "shared" ? builder.AddParameter("openai-key", secret: true) : null;
    ai.WithOpenAI(openaiKey, (OpenAIOptions o) =>
    {
        // The admin key is asked for only when the platform mints keys. OpenAI:CleanUp=true asks for it in shared mode
        // too: the platform then deletes the service accounts it made in an earlier pool or registration run.
        o.AdminKey = mode == "shared" && !openai.GetValue("CleanUp", false) ? null : builder.AddParameter("openai-admin-key", secret: true);
        OpenAI(o);
    });
}
// ------------------------------------------------------------------------

builder.Build().Run();
