namespace Pos.Kernel.Results;

/// <summary>
/// An expected business failure. Carries only a code and its arguments: the text shown to the
/// user lives in the interface resources.
/// </summary>
public sealed record Error
{
    public Error(string code, IReadOnlyDictionary<string, string>? args = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
        Args = args;
    }

    public string Code { get; }

    public IReadOnlyDictionary<string, string>? Args { get; }
}
