namespace Pos.Sync.Contracts;

public interface IOutbox
{
    /// <summary>
    /// Writes the event in the transaction of the operation that produced it, and throws if there
    /// is none. Call it after saving the change it describes: the row locks of that change are
    /// what keeps two events of the same aggregate in order.
    /// </summary>
    /// <param name="targetNodeId">The only node that must receive it; <c>null</c> for all.</param>
    Task AddAsync<TEvent>(TEvent syncEvent, Guid? targetNodeId, CancellationToken cancellationToken)
        where TEvent : ISyncEvent;
}
