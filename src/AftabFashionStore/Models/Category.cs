using System.ComponentModel.DataAnnotations;

namespace AftabFashionStore.Models;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public List<Product> Products { get; set; } = new();
}
