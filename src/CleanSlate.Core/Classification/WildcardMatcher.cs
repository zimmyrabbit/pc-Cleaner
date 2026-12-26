using System.Text.RegularExpressions;

namespace CleanSlate.Core.Rules;

public static class WildcardMatcher
{
    public static bool IsMatch(string? input, string wildcardPattern)
    {
        if (string.IsNullOrEmpty(input))
            return false;

        var regexPattern = "^" + Regex.Escape(wildcardPattern).Replace("\\*", ".*") + "$";
        return Regex.IsMatch(input, regexPattern, RegexOptions.IgnoreCase);
    }

    public static bool AnyMatch(string? input, IEnumerable<string> patterns)
        => patterns.Any(p => IsMatch(input, p));
}
