using System.Reflection;

/// <summary>Where the hosting kit's source is, when the example is built against a checkout of it
/// (AGENTICS_AI_KIT_SOURCE). Null when the kit comes from NuGet: the emulators then run from their images.</summary>
internal static class Kit
{
    private static readonly string? Source = typeof(Kit).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(m => m.Key == "AgenticsAiKitSource")?.Value;

    /// <summary>The ai-platform/1 emulator's project, for <c>RunAsEmulator(o => o.SourceProject = ...)</c>.</summary>
    public static string? Emulator => Source is null ? null : Path.Combine(Source, "src", "AIPlatform.Emulator", "AIPlatform.Emulator.csproj");

    /// <summary>The Foundry emulator's project (example 04).</summary>
    public static string? FoundryEmulator => Source is null ? null : Path.Combine(Source, "src", "Foundry.Emulator", "Foundry.Emulator.csproj");

    /// <summary>The upstream emulators of 10-13, for <c>RunAsEmulator(e => e.FromSource(...))</c>. Null from NuGet: the
    /// emulator then runs from its container image.</summary>
    public static string? HetznerEmulator => Project("Hetzner.Emulator");
    public static string? AnthropicEmulator => Project("Anthropic.Emulator");
    public static string? OpenAIEmulator => Project("OpenAIOrganization.Emulator");
    public static string? VercelEmulator => Project("VercelAIGateway.Emulator");

    private static string? Project(string name) => Source is null ? null : Path.Combine(Source, "src", name, name + ".csproj");
}
