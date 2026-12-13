// 08 · LiteLLM behind the platform
// The AppHost runs a LiteLLM proxy (and its Postgres, so it needs Docker) between the platform and a provider. The
// proxy holds the provider's key; the platform holds the proxy's master key and keeps one virtual key in the proxy
// for every platform key it issues, scoped to the same models (§8.8.1, §9.4). Clients still hold only an aip_ key.
// Needs two secrets: dotnet user-secrets set Parameters:scaleway-key ...   and
//                    dotnet user-secrets set Parameters:litellm-master sk-...   (any value of your own that starts with sk-)
// Run: aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7708
var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7708;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- the upstream: the only part that differs between the examples ----
var scalewayKey = builder.AddParameter("scaleway-key", secret: true);
var litellmMaster = builder.AddParameter("litellm-master", secret: true);
ai.WithScaleway(scalewayKey, m => m
        .Model("chat-eu", "llama-3.3-70b-instruct", "llama-3.3", ["FR"])
        .Default("chat", "chat-eu"))
  // Everything declared above now goes through the proxy: its model_list is written from this catalogue.
  .AsLiteLlm(litellmMaster, o =>
  {
      o.HostPort = 7798;   // where the proxy listens on this machine
      // o.DataPlane = AIDataPlane.Passthrough;   // forward the bytes unparsed; the proxy then enforces the token limit and reports usage
  });

// An organisation that already runs LiteLLM replaces the two calls above with one. The platform then reads the
// proxy's model_list as its catalogue and writes nothing to the proxy's configuration, only its own virtual keys:
//   ai.WithLiteLlmCatalog("litellm", "http://litellm.tangkraft.test:4000", litellmMaster, o => o.Geography = ["FR"]);
// ------------------------------------------------------------------------

builder.Build().Run();
