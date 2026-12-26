using System.Text.Json;
using CleanSlate.Core.Models;

namespace CleanSlate.Core.Rules;

public sealed class ClassificationEngine
{
    private readonly RuleSet _rules;

    public ClassificationEngine(RuleSet rules)
    {
        _rules = rules;
    }

    public static ClassificationEngine LoadFromFile(string path) => Parse(File.ReadAllText(path));

    public static ClassificationEngine Parse(string json)
    {
        var rules = JsonSerializer.Deserialize<RuleSet>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidDataException("규칙 내용이 비어 있습니다.");

        return new ClassificationEngine(rules);
    }

    public void Classify(InstalledProgram program)
    {
        // 구조적 보호: 업데이트/하위 컴포넌트는 기본 숨김 + 자동 보호
        if (program.SystemComponent || !string.IsNullOrWhiteSpace(program.ParentKeyName))
        {
            program.Classification = Classification.Protected;
            program.ClassificationReason = "시스템 구성요소/하위 컴포넌트(SystemComponent 또는 ParentKeyName)";
            program.IsHiddenByDefault = true;
            return;
        }

        if (TryMatch(_rules.Protected, program.DisplayName, program.Publisher, out var protectedRule))
        {
            program.Classification = Classification.Protected;
            program.ClassificationReason = protectedRule!.Reason;
            return;
        }

        if (TryMatch(_rules.Caution, program.DisplayName, program.Publisher, out var cautionRule))
        {
            program.Classification = Classification.Caution;
            program.ClassificationReason = cautionRule!.Reason;
            return;
        }

        program.Classification = Classification.Removable;
        program.ClassificationReason = "";
    }

    public void Classify(AppxPackageInfo package)
    {
        if (package.NonRemovable || string.Equals(package.SignatureKind, "System", StringComparison.OrdinalIgnoreCase) || package.IsFramework)
        {
            package.Classification = Classification.Protected;
            package.ClassificationReason = "NonRemovable/SignatureKind=System/IsFramework";
            return;
        }

        if (TryMatch(_rules.AppxProtected, package.Name, package.Publisher, out var rule))
        {
            package.Classification = Classification.Protected;
            package.ClassificationReason = rule!.Reason;
            return;
        }

        package.Classification = Classification.Removable;
        package.ClassificationReason = "";
    }

    private static bool TryMatch(List<ProtectionRule> rules, string? name, string? publisher, out ProtectionRule? matched)
    {
        foreach (var rule in rules)
        {
            if (WildcardMatcher.AnyMatch(name, rule.Patterns) || WildcardMatcher.AnyMatch(publisher, rule.Patterns))
            {
                matched = rule;
                return true;
            }
        }

        matched = null;
        return false;
    }
}
