// 07 · several providers behind one platform
// Two fakes always (so it runs keyless); Scaleway and Hetzner join when their keys are set. One catalogue, routed per model.
// Run: aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7707
var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7707;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
ai.WithFakeLlm(m => m
        .Model("chat-eu", "fake-chat", "fake", ["SE"])
        .Default("chat", "chat-eu"), name: "fake-se")
  .WithFakeLlm(m => m
        .Model("chat-large-de", "fake-chat-large", "fake", ["DE"], "declared", "openai.chat", "anthropic.messages"),
        name: "fake-de", reply: "fake-de ({model}) answers: {prompt}");
if (HasKey("scaleway-key"))
    ai.WithScaleway(builder.AddParameter("scaleway-key", secret: true), m => m
        .Model("llama-fr", "llama-3.3-70b-instruct", "llama-3.3", ["FR"]));
if (HasKey("hetzner-key"))
    ai.WithHetzner(builder.AddParameter("hetzner-key", secret: true), m => m
        .Model("glm-eu", "zai-org/GLM-5.3-Flash", "glm-5.3-flash", ["EU"]));

bool HasKey(string parameter) => !string.IsNullOrEmpty(builder.Configuration[$"Parameters:{parameter}"]);
// ------------------------------------------------------------------------

builder.Build().Run();
