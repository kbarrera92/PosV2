namespace Pos.Architecture.Tests;

public class ModuleReferenceRuleTests
{
    private const string Sales = "src/Modules/Sales/Pos.Sales/Pos.Sales.csproj";
    private const string SalesContracts = "src/Modules/Sales/Pos.Sales.Contracts/Pos.Sales.Contracts.csproj";
    private const string Inventory = "src/Modules/Inventory/Pos.Inventory/Pos.Inventory.csproj";
    private const string InventoryContracts = "src/Modules/Inventory/Pos.Inventory.Contracts/Pos.Inventory.Contracts.csproj";
    private const string Cash = "src/Modules/Cash/Pos.Cash/Pos.Cash.csproj";

    [Theory]
    [InlineData(Sales, InventoryContracts)]
    [InlineData(SalesContracts, InventoryContracts)]
    [InlineData(Sales, SalesContracts)]
    [InlineData(Sales, "src/Shared/Pos.Kernel/Pos.Kernel.csproj")]
    [InlineData("src/Host/Pos.Server/Pos.Server.csproj", Sales)]
    public void FindViolations_AllowedReference_ReturnsNothing(string source, string target)
    {
        var violations = ModuleReferenceRule.FindViolations([new ProjectReference(source, target)]);

        Assert.Empty(violations);
    }

    [Theory]
    [InlineData(Sales, Inventory)]
    [InlineData(SalesContracts, Inventory)]
    [InlineData(Sales, "src/Modules/Inventory/Pos.Cash.Contracts/Pos.Cash.Contracts.csproj")]
    [InlineData(Sales, "src/Modules/Inventory/Pos.Inventory/Pos.Inventory.Contracts.csproj")]
    [InlineData(Sales, "src/modules/inventory/Pos.Inventory/Pos.Inventory.csproj")]
    public void FindViolations_OtherModuleImplementation_ReturnsReference(string source, string target)
    {
        var reference = new ProjectReference(source, target);

        var violations = ModuleReferenceRule.FindViolations([reference]);

        Assert.Equal([reference], violations);
    }

    [Fact]
    public void FindViolations_SeveralViolations_ReturnsAll()
    {
        ProjectReference[] references =
        [
            new(Sales, Inventory),
            new(Sales, InventoryContracts),
            new(Sales, Cash),
        ];

        var violations = ModuleReferenceRule.FindViolations(references);

        Assert.Equal([references[0], references[2]], violations);
    }
}
