// 06 · Hetzner Inference API
// Needs a key: dotnet user-secrets set Parameters:hetzner-key ... (or Aspire asks for it at start).
// Run: aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7706
var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7706;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
var hetznerKey = builder.AddParameter("hetzner-key", secret: true);
ai.WithHetzner(hetznerKey, m => m   // the upstream model id as the provider names it; check its model list
    .Model("chat-eu", "zai-org/GLM-5.3-Flash", "glm-5.3-flash", ["EU"])
    .Default("chat", "chat-eu"));
// ------------------------------------------------------------------------

builder.Build().Run();
