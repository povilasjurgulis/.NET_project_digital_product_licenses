using LicenseManager.Web.Services;

namespace LicenseManager.Web.ViewModels;

public record CartPage(List<CartItem> Items,PriceQuote? Quote,string Currency,string? CouponCode,string? Error) {public List<BundleCartItem> Bundles {get;init;}=[];}
public record CheckoutPage(PriceQuote Quote,string CheckoutKey,string ReviewToken,int? ProductId=null);
