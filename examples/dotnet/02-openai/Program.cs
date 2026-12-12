// 02 · OpenAI
// Needs a key: dotnet user-secrets set Parameters:openai-key sk-... (or Aspire asks for it at start).
// Run: aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7702
var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7702;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
var openaiKey = builder.AddParameter("openai-key", secret: true);
ai.WithDataBoundary("EU", "US")   // OpenAI processes in the US unless the OpenAI project has EU data residency
  .WithOpenAI(openaiKey, m => m
    .Model("chat-us", "gpt-5-mini", "gpt-5-mini", ["US"])
    .Default("chat", "chat-us"));
// ------------------------------------------------------------------------

builder.Build().Run();
