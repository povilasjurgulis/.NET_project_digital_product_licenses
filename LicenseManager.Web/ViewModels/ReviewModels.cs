using System.ComponentModel.DataAnnotations;

namespace LicenseManager.Web.ViewModels;

public class ReviewForm
{
    [Range(1,5)] public int Rating { get; set; }
    [Required, StringLength(2000)] public string Text { get; set; } = "";
}
public class ReviewQuery : SearchQuery
{
    [EnumDataType(typeof(ReviewStatus))] public ReviewStatus? Status { get; set; } = ReviewStatus.Pending;
}
public class ReviewModerationForm
{
    [Required, RegularExpression("^[a-f0-9]{32}$")] public string Revision {get;set;}="";
    [Required, StringLength(500)] public string Reason { get; set; } = "";
}
public record ReviewList(List<Review> Items, ReviewQuery Query, bool HasNext)
{public HashSet<int> UnreadIds {get;init;}=new();}
public record ProductReviews(List<Review> Items, Review? Own, bool CanReview, int Count, double Average, SearchQuery Query, bool HasNext);
public record ProductDetailsViewModel(Product Product, ProductReviews Reviews,List<ProductMedia>? Media=null);
