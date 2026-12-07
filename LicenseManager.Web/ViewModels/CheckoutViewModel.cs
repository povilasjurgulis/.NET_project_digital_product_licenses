namespace LicenseManager.Web.ViewModels;
// Šiuos duomenis perduosime puslapiui, kuriame klientas patvirtins pasirinktą produktą.
public class CheckoutViewModel
{
    public string CheckoutKey { get; init; } = Guid.NewGuid().ToString("N");
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public decimal Price { get; init; }
}
