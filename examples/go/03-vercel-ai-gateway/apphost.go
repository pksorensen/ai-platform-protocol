// 03 · Vercel AI Gateway
// Needs a key: set Parameters__vercel-ai-gateway-key (or enter it in the dashboard when Aspire asks).
// Run: aspire run (after ../../use-kit.sh, until the kit release is out)    Then: the smoke client against http://localhost:7703
package main

import (
	"log"
	"os"
	"path/filepath"

	"apphost/modules/aspire"
)

func main() {
	builder, err := aspire.CreateBuilder()
	if err != nil {
		log.Fatal(aspire.FormatError(err))
	}

	// With AGENTICS_AI_KIT_SOURCE set (see ../../use-kit.sh) the platform emulator runs from the kit's source, else from its image.
	kit := os.Getenv("AGENTICS_AI_KIT_SOURCE")

	ai := builder.AddAIGateway("ai").RunAsEmulator(aspire.RunAsEmulatorConfigure(func(o aspire.AIGatewayEmulatorOptions) {
		port := 7703
		o.SetHostPort(&port)
		o.SetName("Tangkraft AI")
		o.SetOperator("Tangkraft IT")
		if kit != "" {
			emulator := filepath.Join(kit, "src", "AIPlatform.Emulator", "AIPlatform.Emulator.csproj")
			o.SetSourceProject(&emulator)
		}
	}))

	// ---- the upstream: the only part that differs between the examples ----
	// a routing gateway does not say where a request is processed.
	ai.WithDataBoundary([]string{"global"})
	ai.WithVercelAIGateway(builder.AddParameter("vercel-ai-gateway-key", aspire.AddParameterSecret(true)), func(m aspire.AIModelCatalogBuilder) {
		m.Model("chat-any", "openai/gpt-5-mini", "gpt-5-mini", []string{"global"}).Default("chat", "chat-any")
		m.Model("code-any", "anthropic/claude-sonnet-4.5", "claude-sonnet", []string{"global"}, aspire.ModelProtocols{"openai.chat", "anthropic.messages"})
	})
	// ------------------------------------------------------------------------

	app, err := builder.Build()
	if err != nil {
		log.Fatal(aspire.FormatError(err))
	}
	if err := app.Run(); err != nil {
		log.Fatal(aspire.FormatError(err))
	}
}
