namespace Pos.Architecture.Tests;

/// <summary>A project reference, with both paths relative to the repository root and using '/'.</summary>
public sealed record ProjectReference(string Source, string Target);

/// <summary>
/// A module may reference only the <c>.Contracts</c> project of another module
/// (docs/diseno/11-claude-md-y-plan.md, section 5).
/// </summary>
public static class ModuleReferenceRule
{
    private const string ModulesPrefix = "src/Modules/";

    public static IReadOnlyList<ProjectReference> FindViolations(IEnumerable<ProjectReference> references) =>
        [.. references.Where(IsViolation)];

    private static bool IsViolation(ProjectReference reference)
    {
        var sourceModule = ModuleOf(reference.Source);
        var targetModule = ModuleOf(reference.Target);

        // Case is ignored because Windows resolves paths that way: a reference written
        // with different casing still builds there and must not escape the rule.
        if (sourceModule is null || targetModule is null || Same(sourceModule, targetModule))
        {
            return false;
        }

        var contracts = $"Pos.{targetModule}.Contracts";
        return !Same(reference.Target, $"{ModulesPrefix}{targetModule}/{contracts}/{contracts}.csproj");
    }

    private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static string? ModuleOf(string path) =>
        path.StartsWith(ModulesPrefix, StringComparison.OrdinalIgnoreCase)
            ? path[ModulesPrefix.Length..].Split('/')[0]
            : null;
}
