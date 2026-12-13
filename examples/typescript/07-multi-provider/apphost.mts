// 07 · several providers behind one platform
// Two fakes always (so it runs keyless); Scaleway and Hetzner join when their keys are set. One catalogue, routed per model.
// Run: npm install && aspire run (after ../../use-kit.sh, until the kit release is out)    Then: the smoke client against http://localhost:7707
import { join } from "node:path";
import { createBuilder } from "./.aspire/modules/aspire.mjs";

// With AGENTICS_AI_KIT_SOURCE set (see ../../use-kit.sh) the platform emulator runs from the kit's source, else from its image.
const kit = process.env.AGENTICS_AI_KIT_SOURCE;

const builder = await createBuilder();

const ai = builder.addAIGateway("ai").runAsEmulator({
    configure: async o => {
        await o.hostPort.set(7707);
        await o.name.set("Tangkraft AI");
        await o.operator.set("Tangkraft IT");
        if (kit) await o.sourceProject.set(join(kit, "src/AIPlatform.Emulator/AIPlatform.Emulator.csproj"));
    },
});

// ---- the upstream: the only part that differs between the examples ----
await ai.withFakeLlm(async m => {
    await m.model("chat-eu", "fake-chat", "fake", ["SE"]).default("chat", "chat-eu");
}, { name: "fake-se" });
await ai.withFakeLlm(async m => {
    await m.model("chat-large-de", "fake-chat-large", "fake", ["DE"], { protocols: ["openai.chat", "anthropic.messages"] });
}, { name: "fake-de", reply: "fake-de ({model}) answers: {prompt}" });
// Keyed upstreams only when their key is set (Parameters__scaleway-key / Parameters__hetzner-key), so the example never prompts.
if (process.env["Parameters__scaleway-key"])
    await ai.withScaleway(builder.addParameter("scaleway-key", { secret: true }), async m => {
        await m.model("llama-fr", "llama-3.3-70b-instruct", "llama-3.3", ["FR"]);
    });
if (process.env["Parameters__hetzner-key"])
    await ai.withHetzner(builder.addParameter("hetzner-key", { secret: true }), async m => {
        await m.model("glm-eu", "zai-org/GLM-5.3-Flash", "glm-5.3-flash", ["EU"]);
    });
// ------------------------------------------------------------------------

await builder.build().run();
