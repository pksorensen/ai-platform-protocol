// 07 · several providers behind one platform
// Two fakes always (so it runs keyless); Scaleway and Hetzner join when their keys are set. One catalogue, routed per model.
// Run: aspire run (after ../../use-kit.sh, until the kit release is out)    Then: the smoke client against http://localhost:7707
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
		port := 7707
		o.SetHostPort(&port)
		o.SetName("Tangkraft AI")
		o.SetOperator("Tangkraft IT")
		if kit != "" {
			emulator := filepath.Join(kit, "src", "AIPlatform.Emulator", "AIPlatform.Emulator.csproj")
			o.SetSourceProject(&emulator)
		}
	}))

	// ---- the upstream: the only part that differs between the examples ----
	ai.WithFakeLlm(func(m aspire.AIModelCatalogBuilder) {
		m.Model("chat-eu", "fake-chat", "fake", []string{"SE"}).Default("chat", "chat-eu")
	}, aspire.FakeLlmName("fake-se"))
	ai.WithFakeLlm(func(m aspire.AIModelCatalogBuilder) {
		m.Model("chat-large-de", "fake-chat-large", "fake", []string{"DE"}, aspire.ModelProtocols{"openai.chat", "anthropic.messages"})
	}, aspire.FakeLlmName("fake-de"), aspire.FakeLlmReply("fake-de ({model}) answers: {prompt}"))
	// Keyed upstreams only when their key is set (Parameters__scaleway-key / Parameters__hetzner-key), so the example never prompts.
	if os.Getenv("Parameters__scaleway-key") != "" {
		ai.WithScaleway(builder.AddParameter("scaleway-key", aspire.AddParameterSecret(true)), func(m aspire.AIModelCatalogBuilder) {
			m.Model("llama-fr", "llama-3.3-70b-instruct", "llama-3.3", []string{"FR"})
		})
	}
	if os.Getenv("Parameters__hetzner-key") != "" {
		ai.WithHetzner(builder.AddParameter("hetzner-key", aspire.AddParameterSecret(true)), func(m aspire.AIModelCatalogBuilder) {
			m.Model("glm-eu", "zai-org/GLM-5.3-Flash", "glm-5.3-flash", []string{"EU"})
		})
	}
	// ------------------------------------------------------------------------

	app, err := builder.Build()
	if err != nil {
		log.Fatal(aspire.FormatError(err))
	}
	if err := app.Run(); err != nil {
		log.Fatal(aspire.FormatError(err))
	}
}
