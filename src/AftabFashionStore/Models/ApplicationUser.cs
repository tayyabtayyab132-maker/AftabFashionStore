using Microsoft.AspNetCore.Identity;

namespace AftabFashionStore.Models;

/// <summary>Login user. Passwords are hashed by ASP.NET Core Identity.</summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public CustomerProfile? Profile { get; set; }
    public List<Address> Addresses { get; set; } = new();
    public Cart? Cart { get; set; }
    public List<Order> Orders { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
}
