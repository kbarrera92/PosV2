using Pos.Server.Configuration;

namespace Pos.Integration.Tests.Persistence;

public class DotEnvFileTests
{
    [Fact]
    public void Parse_CommentsQuotesAndBlanks_ReturnsValues()
    {
        var values = DotEnvFile.Parse(
        [
            "# comment",
            "",
            "PLAIN=value",
            " SPACED = padded value  ",
            "QUOTED=\"with # inside\"",
            "SINGLE='x=y'",
            "TRAILING=value # comment",
            "HASH=ab#cd",
            "EMPTY=",
            "not a variable",
        ]);

        Assert.Equal(
            new Dictionary<string, string>
            {
                ["PLAIN"] = "value",
                ["SPACED"] = "padded value",
                ["QUOTED"] = "with # inside",
                ["SINGLE"] = "x=y",
                ["TRAILING"] = "value",
                ["HASH"] = "ab#cd",
                ["EMPTY"] = "",
            },
            values);
    }

    [Fact]
    public void Load_VariableAlreadyDefined_KeepsIt()
    {
        var prefix = $"POS_TEST_{Guid.NewGuid():N}";
        var directory = Directory.CreateTempSubdirectory();
        var nested = directory.CreateSubdirectory(Path.Combine("src", "app"));
        File.WriteAllText(Path.Combine(directory.FullName, "Pos.slnx"), "");
        File.WriteAllLines(Path.Combine(directory.FullName, ".env"), [$"{prefix}_A=file", $"{prefix}_B=file"]);
        Environment.SetEnvironmentVariable($"{prefix}_A", "process");

        try
        {
            DotEnvFile.LoadFromRepository(nested.FullName);

            Assert.Equal("process", Environment.GetEnvironmentVariable($"{prefix}_A"));
            Assert.Equal("file", Environment.GetEnvironmentVariable($"{prefix}_B"));
        }
        finally
        {
            Environment.SetEnvironmentVariable($"{prefix}_A", null);
            Environment.SetEnvironmentVariable($"{prefix}_B", null);
            directory.Delete(recursive: true);
        }
    }
}
