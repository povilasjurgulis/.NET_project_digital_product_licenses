using LicenseManager.Web.ViewModels;

namespace LicenseManager.Web.Services;
// Ši sąsaja nurodo, kokias funkcijas turi turėti LicenseManager sistemos pirkimų valdymo paslauga:
public interface IPurchaseService
{
    Task<CheckoutViewModel?> GetCheckoutAsync(int productId); // Gauna pasirinkto produkto informaciją pirkimo puslapiui

    Task<int?> CreateOrderAsync(string clientId, int productId); // Sukuria užsakymą konkrečiam naudotojui

    Task<OrderDetailsViewModel?> GetOrderAsync(string clientId, int orderId); // Gauna konkretaus naudotojo užsakymo informaciją

    Task<PurchaseOutcome> PayAsync(string clientId, int orderId); // Atlieka užsakymo apmokėjimo operaciją pagal sistemos logiką

    Task<PurchaseOutcome> CancelAsync(string clientId, int orderId); // Atšaukia užsakymą

    Task<List<MyLicenseViewModel>> GetLicensesAsync(string clientId); // Gauna naudotojo licencijų sąrašą
}