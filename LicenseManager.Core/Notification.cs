public class Notification
{
    public long Id { get; set; }
    public string ClientId { get; set; } = "";
    public string EventKey { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? SupersededAtUtc { get; set; }
    public DateTime? ReadAtUtc { get; set; }
}
