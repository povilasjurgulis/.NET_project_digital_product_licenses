using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace LicenseManager.Web.Services;

public record CheckoutReview(string Client, int? ProductId, string Currency, string Fingerprint, DateTime ExpiresUtc);
public class CheckoutReviewService(IDataProtectionProvider protection, TimeProvider clock)
{
    private readonly IDataProtector protector=protection.CreateProtector("CreatorVault.CheckoutReview.v1");
    public string Create(string client,int? product,PriceQuote quote)=>protector.Protect(JsonSerializer.Serialize(
        new CheckoutReview(client,product,quote.Currency,quote.Fingerprint,clock.GetUtcNow().UtcDateTime.AddMinutes(30))));
    public CheckoutReview Read(string? token,string client,int? product)
    {
        try
        {
            var data=JsonSerializer.Deserialize<CheckoutReview>(protector.Unprotect(token ?? ""));
            if(data is null || data.Client!=client || data.ProductId!=product || data.ExpiresUtc<=clock.GetUtcNow().UtcDateTime)throw new CryptographicException();
            return data;
        }
        catch(Exception ex) when(ex is CryptographicException or JsonException or ArgumentException)
        {throw new BusinessException("Review the current total before creating an unpaid order.");}
    }
}
