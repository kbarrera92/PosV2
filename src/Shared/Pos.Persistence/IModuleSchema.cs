namespace Pos.Persistence;

/// <summary>Declares the PostgreSQL schema a module owns, readable before its context exists.</summary>
public interface IModuleSchema
{
    static abstract string Schema { get; }
}
