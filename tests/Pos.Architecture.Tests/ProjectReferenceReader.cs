using System.Xml.Linq;

namespace Pos.Architecture.Tests;

/// <summary>
/// Reads the <c>ProjectReference</c> items declared by the module projects.
/// <c>Condition</c> attributes are not evaluated: a conditional reference counts too.
/// </summary>
public static class ProjectReferenceReader
{
    public static IReadOnlyList<ProjectReference> ReadModuleReferences(string repositoryRoot)
    {
        RejectSharedReferences(repositoryRoot);

        var modulesDirectory = Path.Combine(repositoryRoot, "src", "Modules");
        if (!Directory.Exists(modulesDirectory))
        {
            return [];
        }

        return
        [
            .. Directory.EnumerateFiles(modulesDirectory, "*.csproj", SearchOption.AllDirectories)
                .SelectMany(project => ReadProject(repositoryRoot, project)),
        ];
    }

    // A reference declared in an imported file applies to projects without appearing in them.
    private static void RejectSharedReferences(string repositoryRoot)
    {
        var sourceDirectory = Path.Combine(repositoryRoot, "src");
        var files = Directory.EnumerateFiles(repositoryRoot, "*", SearchOption.TopDirectoryOnly);
        if (Directory.Exists(sourceDirectory))
        {
            files = files.Concat(Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories));
        }

        foreach (var file in files)
        {
            var relative = Relative(repositoryRoot, file);
            var isImport = file.EndsWith(".props", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".targets", StringComparison.OrdinalIgnoreCase);
            var isGenerated = relative.Split('/').Any(segment => segment is "bin" or "obj");

            if (isImport && !isGenerated
                && XDocument.Load(file).Descendants().Any(element => element.Name.LocalName == "ProjectReference"))
            {
                throw new InvalidOperationException(
                    $"{relative}: declare ProjectReference in each .csproj, not in a shared file.");
            }
        }
    }

    private static IEnumerable<ProjectReference> ReadProject(string repositoryRoot, string projectPath)
    {
        var source = Relative(repositoryRoot, projectPath);
        var projectDirectory = Path.GetDirectoryName(projectPath)!;

        var includes = XDocument.Load(projectPath)
            .Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => element.Attribute("Include")?.Value)
            .OfType<string>()
            .SelectMany(value => value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        foreach (var include in includes)
        {
            // A path that cannot be resolved here would silently skip the rule.
            if (include.Contains("$(", StringComparison.Ordinal) || include.Contains('*'))
            {
                throw new InvalidOperationException(
                    $"{source}: ProjectReference '{include}' must be a literal path, without properties or wildcards.");
            }

            // .csproj files usually use '\', which Linux does not treat as a separator.
            var normalized = include.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
            var target = Path.GetFullPath(Path.Combine(projectDirectory, normalized));

            yield return new ProjectReference(source, Relative(repositoryRoot, target));
        }
    }

    private static string Relative(string repositoryRoot, string path) =>
        Path.GetRelativePath(repositoryRoot, path).Replace(Path.DirectorySeparatorChar, '/');
}
