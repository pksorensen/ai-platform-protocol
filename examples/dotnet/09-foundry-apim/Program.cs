// 09 · Foundry behind Azure API Management, deployed with `aspire deploy`
// Run mode: the platform with a fake model, like 01. Nothing in Azure.
//   aspire run    Then: dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7770
// Publish mode: the same platform in Azure. API Management is the origin (/.well-known/ai-platform, /api/v1,
// /openai/v1), a Foundry deployment is the model, the control plane runs on Container Apps and mints an API
// Management product and subscription per registration and key. See README.md for the settings and costs.
//   aspire deploy
using Aspire.Hosting.Foundry;

var builder = DistributedApplication.CreateBuilder(args);

var ai = builder.AddAIGateway("ai").RunAsEmulator(o =>
{
    o.HostPort = 7770;
    o.Name = "Tangkraft AI";
    o.Operator = "Tangkraft IT";
    o.SourceProject = Kit.Emulator;
});

// ---- run mode: the upstream of example 01 ----
ai.WithFakeLlm(m => m
    .Model("chat-eu", "fake-chat", "fake", ["SE"])
    .Default("chat", "chat-eu"));

// ---- publish mode: the platform in Azure ----
ai.PublishAsAzureApiManagement(o =>
{
    o.PublisherEmail = "platform@tangkraft.test";
    // gpt-5-mini, processed inside the EU data zone. 50 = 50,000 tokens per minute for the deployment.
    o.Deployment("gpt-5-mini", FoundryModel.OpenAI.Gpt5Mini, "DataZoneStandard", capacity: 50);
    o.Models(m => m
        .Model("chat-eu", "gpt-5-mini", "gpt-5-mini", ["EU"])
        .Default("chat", "chat-eu"));
    o.Tags["purpose"] = "aipp-test";
    o.Tags["delete-after"] = "2026-12-20";
});

builder.Build().Run();
