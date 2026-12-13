// 06 · Hetzner Inference API
// Needs a key: set Parameters__hetzner-key (or enter it in the dashboard when Aspire asks).
// Run: npm install && aspire run (after ../../use-kit.sh, until the kit release is out)    Then: the smoke client against http://localhost:7706
import { join } from "node:path";
import { createBuilder } from "./.aspire/modules/aspire.mjs";

// With AGENTICS_AI_KIT_SOURCE set (see ../../use-kit.sh) the platform emulator runs from the kit's source, else from its image.
const kit = process.env.AGENTICS_AI_KIT_SOURCE;

const builder = await createBuilder();

const ai = builder.addAIGateway("ai").runAsEmulator({
    configure: async o => {
        await o.hostPort.set(7706);
        await o.name.set("Tangkraft AI");
        await o.operator.set("Tangkraft IT");
        if (kit) await o.sourceProject.set(join(kit, "src/AIPlatform.Emulator/AIPlatform.Emulator.csproj"));
    },
});

// ---- the upstream: the only part that differs between the examples ----
await ai.withHetzner(builder.addParameter("hetzner-key", { secret: true }), async m => {   // the provider's own model id
    await m.model("chat-eu", "zai-org/GLM-5.3-Flash", "glm-5.3-flash", ["EU"]).default("chat", "chat-eu");
});
// ------------------------------------------------------------------------

await builder.build().run();
