using System;

public class Product
{
    public string MediaRevision {get;set;}="initial";

    public bool HasEurPrice { get; set; } = true;
    public List<ProductPrice> CurrencyPrices { get; set; } = new();
    public string Description { get; set; } = "";
    public int CategoryId { get; set; } = 1;
    public Category Category { get; private set; } = null!;
    public string Kind { get; set; } = "Presetai";
    public string Compatibility { get; set; } = "";
    public string RequiredPlugins { get; set; } = "";
    public string CoverPath { get; set; } = "/images/product-cover.svg";
    public bool IsArchived { get; set; }
    public int DefaultLicensePlanId { get; set; } = 1;
    public LicensePlan DefaultLicensePlan { get; private set; } = null!;
    public int Id{ get; set;}
    public string Name{ get; set; }
    public decimal Price{ get; set; }

    public Product( int newId, string newName, decimal newPrice)
    {
        if(newId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(newId), "Produkto Id turi būti teigiamas!");
        }

        if (string.IsNullOrWhiteSpace(newName))
        {
            throw new ArgumentException("Produkto pavadinimas negali būti tuščias!", nameof(newName));
        }

        if(newPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(newPrice), "Produkto kaina negali būti neigiama!");
        }
        
        Id = newId;
        Name =newName;
        Price = newPrice;
    }

    private Product() // šis konstruktorius leidžia EF Core sukurti objektą skaitant duomenis ir užpildyti jo savybes iš duomenų bazės
    {
        Name = string.Empty;
    }

    public Product(string newName, decimal newPrice) // konstruktorius produktui be ID
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            throw new ArgumentException("Produkto pavadinimas negali būti tuščias!", nameof(newName));
        }

        if(newPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(newPrice), "Produkto kaina negali būti neigiama!");
        }
        
        Name =newName;
        Price = newPrice;
    }
}
