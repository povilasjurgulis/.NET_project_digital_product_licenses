using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LicenseManager.Web.Services;

public class ReportQuery
{
    [DataType(DataType.Date)] public DateTime From {get;set;}=DateTime.UtcNow.Date.AddDays(-30);
    [DataType(DataType.Date)] public DateTime To {get;set;}=DateTime.UtcNow.Date.AddDays(1);
    [Range(1,int.MaxValue)] public int? ProductId {get;set;}
    [EnumDataType(typeof(OrderPaymentStatus))] public OrderPaymentStatus? Status {get;set;}
    public void Validate() => UtcDateRange.Validate(From, To, 366);
}
public record RevenueRow(string Currency,long Orders,long SubtotalMinor,long DiscountMinor, string Kind="Purchase")
{
    public long TotalMinor=>SubtotalMinor-DiscountMinor;
}
public record PopularRow(int ProductId,string ProductName,string Currency,long Units,long GrossMinor);
public record DenialRow(string Reason,long Count);
public record ReportPage(ReportQuery Query,List<RevenueRow> Revenue,List<PopularRow> Popular,List<DenialRow> Denials,
    long Orders,long ActiveLicenses,long SuspendedLicenses,long ExpiredLicenses,long TransferStarts,long Rejections,long OpenSupport)
{public List<LicenseManager.Web.ViewModels.NamedChoice> Products {get;init;}=[];}

public class ReportService(AppDbContext db, TimeProvider clock)
{
    public async Task<ReportPage> ReadAsync(ReportQuery query)
    {
        query.Validate();
        // Money columns are INTEGER minor units in SQLite. No REAL casts or client-side sums of all records.
        const string orderFilter="o.Origin=0 AND o.OrderCreationDate >= $from AND o.OrderCreationDate < $to AND ($status IS NULL OR o.PaymentStatus=$status) AND ($product IS NULL OR EXISTS(SELECT 1 FROM OrderItems fi WHERE fi.OrderId=o.OrderId AND fi.ProductId=$product))";
        var revenue=await ReadRowsAsync($"SELECT o.Currency,COUNT(*),COALESCE(SUM((SELECT SUM(i.PriceAtTheTime) FROM OrderItems i WHERE i.OrderId=o.OrderId)),0),COALESCE(SUM(o.Discount),0) FROM Orders o WHERE {orderFilter} AND o.PaymentStatus=1 GROUP BY o.Currency ORDER BY o.Currency",query,r=>new RevenueRow(r.GetString(0),r.GetInt64(1),r.GetInt64(2),r.GetInt64(3)));
        var renewalRevenue = await ReadRowsAsync("SELECT o.Currency,COUNT(*),SUM(r.AmountMinor) FROM RenewalPurchase r JOIN Orders o ON o.OrderId=r.OrderId JOIN Licenses l ON l.LicenseId=r.LicenseId WHERE o.Origin=2 AND o.PaymentStatus=1 AND o.OrderCreationDate >= $from AND o.OrderCreationDate < $to AND ($status IS NULL OR o.PaymentStatus=$status) AND ($product IS NULL OR l.ProductId=$product) GROUP BY o.Currency ORDER BY o.Currency", query, r=>new RevenueRow(r.GetString(0),r.GetInt64(1),r.GetInt64(2),0,"Renewal"));
        revenue.AddRange(renewalRevenue);
        var popular=await ReadRowsAsync($"SELECT i.ProductId,i.ProductName,o.Currency,COUNT(*),SUM(i.PriceAtTheTime) FROM OrderItems i JOIN Orders o ON o.OrderId=i.OrderId WHERE {orderFilter} AND o.PaymentStatus=1 AND ($product IS NULL OR i.ProductId=$product) GROUP BY i.ProductId,i.ProductName,o.Currency ORDER BY COUNT(*) DESC,i.ProductId LIMIT 100",query,r=>new PopularRow(r.GetInt32(0),r.GetString(1),r.GetString(2),r.GetInt64(3),r.GetInt64(4)));
        var orders=await ReadRowsAsync($"SELECT COUNT(*) FROM Orders o WHERE {orderFilter}",query,r=>r.GetInt64(0));
        var licenses=await ReadRowsAsync("SELECT SUM(CASE WHEN l.IsActive=1 AND (l.ExpiresAtUtc IS NULL OR l.ExpiresAtUtc > $now) THEN 1 ELSE 0 END),SUM(CASE WHEN l.IsActive=0 THEN 1 ELSE 0 END),SUM(CASE WHEN l.IsActive=1 AND l.ExpiresAtUtc <= $now THEN 1 ELSE 0 END) FROM Licenses l JOIN OrderItems i ON i.OrderItemId=l.OrderItemId JOIN Orders o ON o.OrderId=i.OrderId WHERE o.PaymentStatus=1 AND o.OrderCreationDate >= $from AND o.OrderCreationDate < $to AND ($status IS NULL OR o.PaymentStatus=$status) AND ($product IS NULL OR i.ProductId=$product)",query,r=>new[]{Number(r,0),Number(r,1),Number(r,2)});
        var attempts=await ReadRowsAsync("SELECT d.Result,COUNT(*) FROM DownloadAttempts d LEFT JOIN Licenses l ON l.LicenseId=d.LicenseId LEFT JOIN OrderItems i ON i.OrderItemId=l.OrderItemId LEFT JOIN Orders o ON o.OrderId=i.OrderId WHERE d.CreatedAtUtc >= $from AND d.CreatedAtUtc < $to AND ($product IS NULL OR l.ProductId=$product) AND ($status IS NULL OR o.PaymentStatus=$status) GROUP BY d.Result ORDER BY d.Result",query,r=>new DenialRow(((DownloadResult)r.GetInt32(0)).ToString(),r.GetInt64(1)));
        var support=await ReadRowsAsync("SELECT COUNT(*) FROM SupportTicket s LEFT JOIN Licenses l ON l.LicenseId=s.LicenseId LEFT JOIN OrderItems i ON i.OrderItemId=l.OrderItemId LEFT JOIN Orders o ON o.OrderId=i.OrderId WHERE s.CreatedAtUtc >= $from AND s.CreatedAtUtc < $to AND s.Status IN (0,1) AND ($product IS NULL OR l.ProductId=$product) AND ($status IS NULL OR o.PaymentStatus=$status)",query,r=>r.GetInt64(0));
        return new(query,revenue,popular,attempts.Where(x=>x.Reason!="TransferStarted").ToList(),orders.Single(),licenses.Single()[0],licenses.Single()[1],licenses.Single()[2],
            attempts.Where(x=>x.Reason=="TransferStarted").Sum(x=>x.Count),attempts.Where(x=>x.Reason!="TransferStarted").Sum(x=>x.Count),support.Single()){Products=await new NamedChoicesService(db).ProductsAsync(query.ProductId)};
    }
    private static long Number(DbDataReader r,int i)=>r.IsDBNull(i)?0:r.GetInt64(i);
    private async Task<List<T>> ReadRowsAsync<T>(string sql,ReportQuery query,Func<DbDataReader,T> map)
    {
        await db.Database.OpenConnectionAsync();
        try {
            await using var command=db.Database.GetDbConnection().CreateCommand(); command.CommandText=sql;
            command.Transaction=db.Database.CurrentTransaction?.GetDbTransaction();
            Add(command,"$from",query.From.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture));
            Add(command,"$to",query.To.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture));
            Add(command,"$now",clock.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.fffffff",CultureInfo.InvariantCulture));
            Add(command,"$product",query.ProductId); Add(command,"$status",query.Status.HasValue?(int)query.Status.Value:null);
            var result=new List<T>(); await using var reader=await command.ExecuteReaderAsync();
            while(await reader.ReadAsync())result.Add(map(reader)); return result;
        } finally {await db.Database.CloseConnectionAsync();}
    }
    private static void Add(DbCommand command,string name,object? value)
    {var parameter=command.CreateParameter(); parameter.ParameterName=name;parameter.Value=value??DBNull.Value;command.Parameters.Add(parameter);}
    public static byte[] Csv(ReportPage report)
    {
        var csv=new StringBuilder("Section,Currency,ProductId,Label,Count,SubtotalMinor,DiscountMinor,TotalMinor,Precision\r\n");
        foreach(var row in report.Revenue) Row(csv,"Revenue",row.Currency,"",row.Kind=="Renewal"?"License renewals":"Product purchases",row.Orders,row.SubtotalMinor,row.DiscountMinor,row.TotalMinor,2);
        foreach(var row in report.Popular) Row(csv,"Popular products",row.Currency,row.ProductId,row.ProductName,row.Units,row.GrossMinor,"","",2);
        foreach(var row in report.Denials) Row(csv,"Denials","","",row.Reason,row.Count,"","","","");
        Row(csv,"Metrics","","","Orders",report.Orders,"","","","");
        Row(csv,"Metrics","","","Active licenses",report.ActiveLicenses,"","","","");
        Row(csv,"Metrics","","","Suspended licenses",report.SuspendedLicenses,"","","","");
        Row(csv,"Metrics","","","Expired licenses",report.ExpiredLicenses,"","","","");
        Row(csv,"Metrics","","","Download attempts",report.TransferStarts,"","","","");
        Row(csv,"Metrics","","","Denied requests",report.Rejections,"","","","");
        Row(csv,"Metrics","","","Open support",report.OpenSupport,"","","","");
        return new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }
    private static void Row(StringBuilder output,params object[] values)=>output.AppendLine(string.Join(',',values.Select(Escape)));
    private static string Escape(object value)
    {
        string text=Convert.ToString(value,CultureInfo.InvariantCulture)??"";
        if(value is string && text.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n')text="'"+text;
        return "\""+text.Replace("\"","\"\"")+"\"";
    }
}
