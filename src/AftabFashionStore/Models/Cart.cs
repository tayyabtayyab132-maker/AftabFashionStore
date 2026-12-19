using System.ComponentModel.DataAnnotations;

namespace AftabFashionStore.Models;

public class Cart
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public List<CartItem> Items { get; set; } = new();
}

public class CartItem
{
    public int Id { get; set; }

    [Required]
    public int CartId { get; set; }
    public Cart? Cart { get; set; }

    [Required]
    public int ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    [Range(1, 99)]
    public int Quantity { get; set; } = 1;
}
