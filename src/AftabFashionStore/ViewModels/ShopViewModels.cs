using System.ComponentModel.DataAnnotations;
using AftabFashionStore.Models;

namespace AftabFashionStore.ViewModels;

public class ShopViewModel
{
    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string Sort { get; set; } = "newest";
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public List<Product> RelatedProducts { get; set; } = new();
    public bool CanReview { get; set; }
    public bool AlreadyReviewed { get; set; }
}

public class ReviewFormViewModel
{
    public int ProductId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; } = 5;

    [Required, StringLength(1000)]
    public string Comment { get; set; } = string.Empty;
}

public class CartViewModel
{
    public List<CartItem> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }
}

public class CheckoutViewModel
{
    public List<CartItem> Items { get; set; } = new();
    public List<Address> Addresses { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }

    [Display(Name = "Delivery address")]
    public int? AddressId { get; set; }

    // Optional new-address fields, used when AddressId is empty.
    [StringLength(100), Display(Name = "Full name")]
    public string? NewFullName { get; set; }

    [Phone, StringLength(30)]
    public string? NewPhone { get; set; }

    [StringLength(200), Display(Name = "Address")]
    public string? NewLine1 { get; set; }

    [StringLength(80)]
    public string? NewCity { get; set; }

    [StringLength(20), Display(Name = "Postal code")]
    public string? NewPostalCode { get; set; }

    public bool SaveNewAddress { get; set; } = true;
}
