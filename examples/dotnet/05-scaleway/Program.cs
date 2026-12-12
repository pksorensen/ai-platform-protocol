// 05 · Scaleway Generative APIs
// Needs a key: dotnet user-secrets set Parameters:scaleway-key ... (or Aspire asks for it at start).
// Run: aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7705
var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7705;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
var scalewayKey = builder.AddParameter("scaleway-key", secret: true);
ai.WithScaleway(scalewayKey, m => m
    .Model("chat-eu", "llama-3.3-70b-instruct", "llama-3.3", ["FR"])
    .Default("chat", "chat-eu"));
// ------------------------------------------------------------------------

builder.Build().Run();
