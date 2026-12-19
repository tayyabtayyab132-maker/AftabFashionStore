using System.ComponentModel.DataAnnotations;

namespace AftabFashionStore.Models;

/// <summary>One size/colour combination of a product, with its own stock.</summary>
public class ProductVariant
{
    public int Id { get; set; }

    [Required]
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Required, StringLength(30)]
    public string Size { get; set; } = "Free Size";

    [Required, StringLength(40)]
    public string Colour { get; set; } = "Default";

    [StringLength(60)]
    public string? Sku { get; set; }

    [Range(0, 100000), Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }

    public string Label => $"{Size} / {Colour}";
}
