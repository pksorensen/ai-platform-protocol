// 01 · fake LLM
// A scripted model inside the platform. No key, no network: the example that always runs.
// Run: aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7701
var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7701;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
ai.WithFakeLlm(m => m
    .Model("chat-eu", "fake-chat", "fake", ["SE"])
    .Default("chat", "chat-eu"));
// ------------------------------------------------------------------------

builder.Build().Run();
