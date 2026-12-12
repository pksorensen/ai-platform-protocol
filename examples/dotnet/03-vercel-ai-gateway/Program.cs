// 03 · Vercel AI Gateway
// Needs a key: dotnet user-secrets set Parameters:vercel-ai-gateway-key ... (or Aspire asks for it at start).
// Run: aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7703
var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7703;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
var vercelKey = builder.AddParameter("vercel-ai-gateway-key", secret: true);
ai.WithDataBoundary("global")     // a routing gateway does not say where a request is processed
  .WithVercelAIGateway(vercelKey, m => m
    .Model("chat-any", "openai/gpt-5-mini", "gpt-5-mini", ["global"])
    .Model("code-any", "anthropic/claude-sonnet-4.5", "claude-sonnet", ["global"], "declared", "openai.chat", "anthropic.messages")
    .Default("chat", "chat-any"));
// ------------------------------------------------------------------------

builder.Build().Run();
