namespace CleanSlate.Core.Rules;

public sealed class ProtectionRule
{
    public required string Category { get; init; }
    public required List<string> Patterns { get; init; }
    public required string Reason { get; init; }
}

public sealed class RuleSet
{
    public required List<ProtectionRule> Protected { get; init; }
    public required List<ProtectionRule> Caution { get; init; }
    public required List<ProtectionRule> AppxProtected { get; init; }
}
