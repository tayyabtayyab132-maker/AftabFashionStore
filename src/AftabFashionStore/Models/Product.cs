using System.ComponentModel.DataAnnotations;

namespace AftabFashionStore.Models;

public class Product
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Range(1, 10000000), Display(Name = "Price (Rs.)")]
    public decimal Price { get; set; }

    [Range(1, 10000000), Display(Name = "Old price (Rs., optional)")]
    public decimal? CompareAtPrice { get; set; }

    [StringLength(500), Display(Name = "Image")]
    public string? ImageUrl { get; set; }

    [Required, Display(Name = "Category")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Display(Name = "Visible in shop")]
    public bool IsActive { get; set; } = true;

    public bool IsFeatured { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ProductVariant> Variants { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();

    public int TotalStock => Variants.Sum(v => v.StockQuantity);
    public bool InStock => TotalStock > 0;
    public double AverageRating => Reviews.Count == 0 ? 0 : Reviews.Average(r => r.Rating);
}
