// 05 · Scaleway Generative APIs
// Needs a key: set Parameters__scaleway-key (or enter it in the dashboard when Aspire asks).
// Run: npm install && aspire run (after ../../use-kit.sh, until the kit release is out)    Then: the smoke client against http://localhost:7705
import { join } from "node:path";
import { createBuilder } from "./.aspire/modules/aspire.mjs";

// With AGENTICS_AI_KIT_SOURCE set (see ../../use-kit.sh) the platform emulator runs from the kit's source, else from its image.
const kit = process.env.AGENTICS_AI_KIT_SOURCE;

const builder = await createBuilder();

const ai = builder.addAIGateway("ai").runAsEmulator({
    configure: async o => {
        await o.hostPort.set(7705);
        await o.name.set("Tangkraft AI");
        await o.operator.set("Tangkraft IT");
        if (kit) await o.sourceProject.set(join(kit, "src/AIPlatform.Emulator/AIPlatform.Emulator.csproj"));
    },
});

// ---- the upstream: the only part that differs between the examples ----
await ai.withScaleway(builder.addParameter("scaleway-key", { secret: true }), async m => {
    await m.model("chat-eu", "llama-3.3-70b-instruct", "llama-3.3", ["FR"]).default("chat", "chat-eu");
});
// ------------------------------------------------------------------------

await builder.build().run();
