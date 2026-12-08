namespace Pos.Persistence.Migrations;

/// <summary>What the application role may do with the tables of a module.</summary>
[Flags]
public enum TablePrivileges
{
    Select = 1,
    Insert = 2,
    Update = 4,
    Delete = 8,
    AppendOnly = Select | Insert,
    All = Select | Insert | Update | Delete,
}
