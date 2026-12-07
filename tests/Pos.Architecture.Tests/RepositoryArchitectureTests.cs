namespace Pos.Architecture.Tests;

public class RepositoryArchitectureTests
{
    [Fact]
    public void ModuleProjects_ReferencesToOtherModules_UseOnlyContracts()
    {
        var references = ProjectReferenceReader.ReadModuleReferences(FindRepositoryRoot());

        var violations = ModuleReferenceRule.FindViolations(references);

        Assert.True(
            violations.Count == 0,
            "Un módulo solo puede referenciar los .Contracts de otro:" + Environment.NewLine +
            string.Join(Environment.NewLine, violations.Select(v => $"  {v.Source} referencia {v.Target}")));
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Pos.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"Pos.slnx not found above {AppContext.BaseDirectory}.");
    }
}
