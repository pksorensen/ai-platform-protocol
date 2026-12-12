// 03 · Vercel AI Gateway
// Needs a key: set Parameters__vercel-ai-gateway-key (or enter it in the dashboard when Aspire asks).
// Run: npm install && aspire run (after ../../use-kit.sh, until the kit release is out)    Then: the smoke client against http://localhost:7703
import { join } from "node:path";
import { createBuilder } from "./.aspire/modules/aspire.mjs";

// With AGENTICS_AI_KIT_SOURCE set (see ../../use-kit.sh) the platform emulator runs from the kit's source, else from its image.
const kit = process.env.AGENTICS_AI_KIT_SOURCE;

const builder = await createBuilder();

const ai = builder.addAIGateway("ai").runAsEmulator({
    configure: async o => {
        await o.hostPort.set(7703);
        await o.name.set("Tangkraft AI");
        await o.operator.set("Tangkraft IT");
        if (kit) await o.sourceProject.set(join(kit, "src/AIPlatform.Emulator/AIPlatform.Emulator.csproj"));
    },
});

// ---- the upstream: the only part that differs between the examples ----
await ai.withDataBoundary(["global"])     // a routing gateway does not say where a request is processed
    .withVercelAIGateway(builder.addParameter("vercel-ai-gateway-key", { secret: true }), async m => {
        await m.model("chat-any", "openai/gpt-5-mini", "gpt-5-mini", ["global"]).default("chat", "chat-any");
        await m.model("code-any", "anthropic/claude-sonnet-4.5", "claude-sonnet", ["global"], { protocols: ["openai.chat", "anthropic.messages"] });
    });
// ------------------------------------------------------------------------

await builder.build().run();
