// 01 · fake LLM
// A scripted model inside the platform. No key, no network: the example that always runs.
// Run: npm install && aspire run (after ../../use-kit.sh, until the kit release is out)    Then: the smoke client against http://localhost:7701
import { join } from "node:path";
import { createBuilder } from "./.aspire/modules/aspire.mjs";

// With AGENTICS_AI_KIT_SOURCE set (see ../../use-kit.sh) the platform emulator runs from the kit's source, else from its image.
const kit = process.env.AGENTICS_AI_KIT_SOURCE;

const builder = await createBuilder();

const ai = builder.addAIGateway("ai").runAsEmulator({
    configure: async o => {
        await o.hostPort.set(7701);
        await o.name.set("Tangkraft AI");
        await o.operator.set("Tangkraft IT");
        if (kit) await o.sourceProject.set(join(kit, "src/AIPlatform.Emulator/AIPlatform.Emulator.csproj"));
    },
});

// ---- the upstream: the only part that differs between the examples ----
await ai.withFakeLlm(async m => {
    await m.model("chat-eu", "fake-chat", "fake", ["SE"]).default("chat", "chat-eu");
});
// ------------------------------------------------------------------------

await builder.build().run();
