namespace PlacementPortal.Api.Services;

public static class RandomNicknameGenerator
{
    private static readonly string[] Adjectives =
    [
        "Speedy", "Binary", "Async", "Quantum", "Cyber", "Logic", "Pixel", "Turbo", "Agile", "Atomic",
        "Cloud", "Hyper", "Crypto", "Data", "Dynamic", "Echo", "Flux", "Glitch", "Iron", "Kernel",
        "Linear", "Macro", "Matrix", "Micro", "Nano", "Neural", "Nexus", "Noble", "Omega", "Optic",
        "Prime", "Proto", "Proxy", "Pulse", "Radix", "Rapid", "Rusty", "Secure", "Server", "Shadow",
        "Silent", "Smart", "Solar", "Static", "Sync", "Techno", "Ultra", "Vector", "Vivid", "Zero"
    ];

    private static readonly string[] Nouns =
    [
        "Falcon", "Ninja", "Dev", "Coder", "Byte", "Pixel", "Bit", "Buffer", "Circuit", "Daemon",
        "Drive", "Echo", "Engine", "Fiber", "Forge", "Gateway", "Geek", "Glitch", "Hacker", "Host",
        "Hub", "Knight", "Laser", "Loop", "Matrix", "Mesh", "Node", "Packet", "Phantom", "Pilot",
        "Pioneer", "Processor", "Protocol", "Radar", "Ranger", "Router", "Rover", "Runner", "Script", "Sensor",
        "Server", "Socket", "Spark", "Syntax", "Thread", "Titan", "Trace", "Viper", "Voyager", "Wizard"
    ];

    public static string Generate()
    {
        var adj = Adjectives[Random.Shared.Next(Adjectives.Length)];
        var noun = Nouns[Random.Shared.Next(Nouns.Length)];
        var number = Random.Shared.Next(10, 100);
        return $"{adj}{noun}_{number}";
    }
}
