namespace Pos.Audit.Contracts;

public interface IAuditWriter
{
    /// <summary>
    /// Appends the record to the node's hash chain, inside the transaction of the operation; it
    /// throws without one. Audited writes of a node wait for each other until commit, so call it
    /// as the last step of the operation: this keeps the wait short and avoids deadlocks.
    /// </summary>
    Task WriteAsync(AuditRecord record, CancellationToken cancellationToken);
}
