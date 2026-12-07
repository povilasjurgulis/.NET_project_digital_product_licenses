public class AuditEntry
{
    public long Id { get; private set; }
    public string ActorUserId { get; private set; } = "";
    public string Action { get; private set; } = "";
    public string EntityType { get; private set; } = "";
    public string EntityId { get; private set; } = "";
    public DateTime CreatedAtUtc { get; private set; }
    public string Reason { get; private set; } = "";
    public string Before { get; private set; } = "";
    public string After { get; private set; } = "";
    public string CorrelationId { get; private set; } = "";
    private AuditEntry() { }
    public AuditEntry(string actor, string action, string type, string id, string reason,
        string before, string after, string correlationId, DateTime utc)
    {
        ActorUserId = actor; Action = action; EntityType = type; EntityId = id;
        Reason = reason; Before = before; After = after; CorrelationId = correlationId; CreatedAtUtc = utc;
    }
}
