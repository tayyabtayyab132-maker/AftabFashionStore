using System.ComponentModel.DataAnnotations;
using AftabFashionStore.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AftabFashionStore.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalSales { get; set; }
    public int PendingOrders { get; set; }
    public int LowStockVariants { get; set; }
    public List<Order> RecentOrders { get; set; } = new();
}

public class ProductFormViewModel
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

    [Required, Display(Name = "Category")]
    public int CategoryId { get; set; }

    public string? CurrentImageUrl { get; set; }

    [Display(Name = "Product image")]
    public IFormFile? ImageFile { get; set; }

    [Display(Name = "Visible in shop")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Featured on home page")]
    public bool IsFeatured { get; set; }

    /// <summary>One variant per line: Size|Colour|Stock</summary>
    [Display(Name = "Variants (Size|Colour|Stock, one per line)")]
    public string VariantsText { get; set; } = "M|Default|10";

    public List<SelectListItem> CategoryOptions { get; set; } = new();
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [Display(Name = "Visible in shop")]
    public bool IsActive { get; set; } = true;
}

public class ReportsViewModel
{
    public decimal TotalSales { get; set; }
    public int TotalOrders { get; set; }
    public List<(string ProductName, int QuantitySold, decimal Revenue)> ProductSales { get; set; } = new();
    public List<(OrderStatus Status, int Count, decimal Amount)> StatusSummary { get; set; } = new();
    public List<Order> RecentOrders { get; set; } = new();
}
