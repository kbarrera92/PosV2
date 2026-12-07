namespace Pos.Architecture.Tests;

public sealed class ProjectReferenceReaderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("pos-arch-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void ReadModuleReferences_NoModulesDirectory_ReturnsNothing()
    {
        Assert.Empty(ProjectReferenceReader.ReadModuleReferences(_root));
    }

    [Theory]
    [InlineData(@"..\..\Inventory\Pos.Inventory\Pos.Inventory.csproj")]
    [InlineData("../../Inventory/Pos.Inventory/Pos.Inventory.csproj")]
    public void ReadModuleReferences_RelativeInclude_ResolvesFromRepositoryRoot(string include)
    {
        WriteSalesProject(include);

        var references = ProjectReferenceReader.ReadModuleReferences(_root);

        var expected = new ProjectReference(
            "src/Modules/Sales/Pos.Sales/Pos.Sales.csproj",
            "src/Modules/Inventory/Pos.Inventory/Pos.Inventory.csproj");
        Assert.Equal([expected], references);
        Assert.Equal([expected], ModuleReferenceRule.FindViolations(references));
    }

    [Fact]
    public void ReadModuleReferences_SemicolonList_ReturnsEachReference()
    {
        WriteSalesProject(@"..\A\A.csproj; ..\B\B.csproj");

        var references = ProjectReferenceReader.ReadModuleReferences(_root);

        Assert.Equal(
            ["src/Modules/Sales/A/A.csproj", "src/Modules/Sales/B/B.csproj"],
            references.Select(reference => reference.Target));
    }

    [Theory]
    [InlineData(@"$(ModulesDir)\Pos.Inventory.csproj")]
    [InlineData(@"..\..\Inventory\**\*.csproj")]
    public void ReadModuleReferences_UnresolvableInclude_Throws(string include)
    {
        WriteSalesProject(include);

        Assert.Throws<InvalidOperationException>(() => ProjectReferenceReader.ReadModuleReferences(_root));
    }

    [Theory]
    [InlineData("Directory.Build.props")]
    [InlineData("src/Modules/Directory.Build.targets")]
    public void ReadModuleReferences_ReferenceInSharedFile_Throws(string relativePath)
    {
        var path = Path.Combine([_root, .. relativePath.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """<Project><ItemGroup><ProjectReference Include="A.csproj" /></ItemGroup></Project>""");

        Assert.Throws<InvalidOperationException>(() => ProjectReferenceReader.ReadModuleReferences(_root));
    }

    private void WriteSalesProject(string include)
    {
        var directory = Path.Combine(_root, "src", "Modules", "Sales", "Pos.Sales");
        Directory.CreateDirectory(directory);
        File.WriteAllText(
            Path.Combine(directory, "Pos.Sales.csproj"),
            $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <ProjectReference Include="{include}" />
              </ItemGroup>
            </Project>
            """);
    }
}
