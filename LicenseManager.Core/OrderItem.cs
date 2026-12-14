using System;
using System.Dynamic;

public class OrderItem
{
    public string? PriceProvenance { get; set; }
    public int OrderItemId { get; private set; }
    public decimal PriceAtTheTime { get; private set; }
    public int ProductId { get; private set; }
    public int OrderId { get; private set; }
    public string ProductName { get; set; } = "";
    public string PlanName { get; set; } = "Standartinis";
    public int DownloadLimit { get; set; } = 3;
    public int? ValidityDays { get; set; }
    public int? LicensePlanIdSnapshot { get; set; }
    public int CategoryId { get; set; } = 1;
    public int? CartItemId { get; set; }
    public int? BundleCartItemId {get;set;}
    public int? BundleIdSnapshot {get;set;}
    public string? BundleNameSnapshot {get;set;}
    public long? BundleTotalMinorSnapshot {get;set;}

    public void Snapshot(Product product)
    {
        ProductName = product.Name;
        LicensePlanIdSnapshot = product.DefaultLicensePlanId;
        PlanName = product.DefaultLicensePlan.Name;
        DownloadLimit = product.DefaultLicensePlan.DownloadLimit;
        ValidityDays = product.DefaultLicensePlan.ValidityDays;
        CategoryId = product.CategoryId;
    }
    // Order Order ir Product Product yra EF core navigation properties.
    // Jos leidžia iš OrderItem objekto lengvai pasiekti su juo susijusį Order ir Product.
    public Order Order { get; private set; } = null!;
    public Product Product { get; private set; } = null!;


    public OrderItem(int newProductId, decimal newPriceAtTheTime)
    {
        if(newProductId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(newProductId),
                "Produkto ID turi būti didesnis už nulį.");
        }

        if(newPriceAtTheTime < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(newPriceAtTheTime),
                "Kaina negali būti neigiama.");
        }

        ProductId = newProductId;
        PriceAtTheTime = newPriceAtTheTime;

        // OrderItemId suteiks duomenų bazė.
    }

    // EF Core naudos šį konstruktorių duomenims nuskaityti.
    private OrderItem()
    {
    }
}
