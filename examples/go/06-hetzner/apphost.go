// 06 · Hetzner Inference API
// Needs a key: set Parameters__hetzner-key (or enter it in the dashboard when Aspire asks).
// Run: aspire run (after ../../use-kit.sh, until the kit release is out)    Then: the smoke client against http://localhost:7706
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
		port := 7706
		o.SetHostPort(&port)
		o.SetName("Tangkraft AI")
		o.SetOperator("Tangkraft IT")
		if kit != "" {
			emulator := filepath.Join(kit, "src", "AIPlatform.Emulator", "AIPlatform.Emulator.csproj")
			o.SetSourceProject(&emulator)
		}
	}))

	// ---- the upstream: the only part that differs between the examples ----
	ai.WithHetzner(builder.AddParameter("hetzner-key", aspire.AddParameterSecret(true)), func(m aspire.AIModelCatalogBuilder) { // the provider's own model id
		m.Model("chat-eu", "zai-org/GLM-5.3-Flash", "glm-5.3-flash", []string{"EU"}).Default("chat", "chat-eu")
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
