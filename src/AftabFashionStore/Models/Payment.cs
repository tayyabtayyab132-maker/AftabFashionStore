using System.ComponentModel.DataAnnotations;

namespace AftabFashionStore.Models;

/// <summary>Cash on Delivery payment record. No card details are ever stored.</summary>
public class Payment
{
    public int Id { get; set; }

    [Required]
    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.CashOnDelivery;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }
    public DateTime? PaidAt { get; set; }
}
