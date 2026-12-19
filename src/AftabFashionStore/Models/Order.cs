using System.ComponentModel.DataAnnotations;

namespace AftabFashionStore.Models;

public class Order
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int? AddressId { get; set; }
    public Address? Address { get; set; }

    // Snapshot of delivery details, so later address edits do not change old orders.
    [Required, StringLength(100)]
    public string ShippingName { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string ShippingPhone { get; set; } = string.Empty;

    [Required, StringLength(400)]
    public string ShippingAddress { get; set; } = string.Empty;

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }

    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public List<OrderItem> Items { get; set; } = new();
    public Payment? Payment { get; set; }
}

public class OrderItem
{
    public int Id { get; set; }

    [Required]
    public int OrderId { get; set; }
    public Order? Order { get; set; }

    // Kept nullable so deleting a variant later does not delete order history.
    public int? ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    public int? ProductId { get; set; }

    // Snapshot fields: name/size/colour/price at the time of ordering.
    [Required, StringLength(150)]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(30)]
    public string Size { get; set; } = string.Empty;

    [StringLength(40)]
    public string Colour { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    [Range(1, 999)]
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}
