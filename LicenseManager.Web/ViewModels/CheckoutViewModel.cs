namespace LicenseManager.Web.ViewModels;
// Šiuos duomenis perduosime puslapiui, kuriame klientas patvirtins pasirinktą produktą.
public class CheckoutViewModel
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public decimal Price { get; init; }
}