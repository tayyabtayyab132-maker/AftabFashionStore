using System.ComponentModel.DataAnnotations;

namespace AftabFashionStore.Models;

public class Address
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(200), Display(Name = "Address")]
    public string Line1 { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string City { get; set; } = string.Empty;

    [StringLength(20), Display(Name = "Postal code")]
    public string? PostalCode { get; set; }

    [Required, StringLength(80)]
    public string Country { get; set; } = "Pakistan";

    [Display(Name = "Default address")]
    public bool IsDefault { get; set; }

    public string Summary => $"{Line1}, {City}{(string.IsNullOrWhiteSpace(PostalCode) ? "" : " " + PostalCode)}, {Country}";
}
