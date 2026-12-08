public static class Money
{
    public static long Cents(decimal value) => checked((long)decimal.Round(value * 100m, 0, MidpointRounding.AwayFromZero));
    public static decimal Euros(long cents) => cents / 100m;
}

public class CartItem
{
    public int Id { get; set; }
    public string ClientId { get; set; } = "";
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
}

public class CartState
{
    public string ClientId { get; set; } = "";
    public string Currency { get; set; } = "EUR";
    public string? CouponCode { get; set; }
}

public enum CouponKind { Percentage, Fixed }
public class Coupon
{
    public string Currency { get; set; } = "EUR";
    public string MinimumCurrency { get; set; } = "EUR";
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public CouponKind Kind { get; set; }
    public decimal Value { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public decimal MinimumTotal { get; set; }
    public int? GlobalLimit { get; set; }
    public int? PerClientLimit { get; set; }
    public int? ProductId { get; set; }
    public int? CategoryId { get; set; }
    public int UsedCount { get; set; }
}
public class CouponRedemption
{
    public int Id { get; set; }
    public int CouponId { get; set; }
    public string ClientId { get; set; } = "";
    public int OrderId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
