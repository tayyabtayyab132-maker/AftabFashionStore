using AftabFashionStore.Data;
using AftabFashionStore.Models;
using AftabFashionStore.Services;
using AftabFashionStore.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AftabFashionStore.Controllers;

/// <summary>Admin area: dashboard, catalogue, customers, orders, reviews, reports.</summary>
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _env = env;
    }

    // ----- Dashboard (Module 9) -----

    public async Task<IActionResult> Dashboard()
    {
        var customers = await _userManager.GetUsersInRoleAsync("Customer");
        var model = new AdminDashboardViewModel
        {
            TotalCustomers = customers.Count,
            TotalProducts = await _db.Products.CountAsync(),
            TotalOrders = await _db.Orders.CountAsync(),
            TotalSales = await _db.Orders
                .Where(o => o.Status != OrderStatus.Cancelled)
                .SumAsync(o => (decimal?)o.Total) ?? 0,
            PendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
            LowStockVariants = await _db.ProductVariants.CountAsync(v => v.StockQuantity <= 3),
            RecentOrders = await _db.Orders.Include(o => o.User)
                .OrderByDescending(o => o.PlacedAt).Take(8).ToListAsync()
        };
        return View(model);
    }

    // ----- Products (Module 3) -----

    public async Task<IActionResult> Products(string? search)
    {
        var query = _db.Products.Include(p => p.Category).Include(p => p.Variants).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search));
        ViewBag.Search = search;
        return View(await query.OrderByDescending(p => p.CreatedAt).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> CreateProduct()
    {
        var model = new ProductFormViewModel();
        await FillCategoryOptionsAsync(model);
        return View("ProductForm", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(ProductFormViewModel model)
    {
        ValidateImage(model.ImageFile);
        if (!ModelState.IsValid)
        {
            await FillCategoryOptionsAsync(model);
            return View("ProductForm", model);
        }

        var product = new Product
        {
            Name = model.Name.Trim(),
            Description = model.Description.Trim(),
            Price = model.Price,
            CompareAtPrice = model.CompareAtPrice,
            CategoryId = model.CategoryId,
            IsActive = model.IsActive,
            IsFeatured = model.IsFeatured,
            ImageUrl = await SaveImageAsync(model.ImageFile) ?? "/images/products/placeholder.svg"
        };
        ApplyVariants(product, model.VariantsText);

        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Product '{product.Name}' created.";
        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> EditProduct(int id)
    {
        var product = await _db.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();

        var model = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            CompareAtPrice = product.CompareAtPrice,
            CategoryId = product.CategoryId,
            CurrentImageUrl = product.ImageUrl,
            IsActive = product.IsActive,
            IsFeatured = product.IsFeatured,
            VariantsText = string.Join("\n",
                product.Variants.Select(v => $"{v.Size}|{v.Colour}|{v.StockQuantity}"))
        };
        await FillCategoryOptionsAsync(model);
        return View("ProductForm", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(int id, ProductFormViewModel model)
    {
        var product = await _db.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();
        model.Id = id;
        model.CurrentImageUrl = product.ImageUrl;

        ValidateImage(model.ImageFile);
        if (!ModelState.IsValid)
        {
            await FillCategoryOptionsAsync(model);
            return View("ProductForm", model);
        }

        product.Name = model.Name.Trim();
        product.Description = model.Description.Trim();
        product.Price = model.Price;
        product.CompareAtPrice = model.CompareAtPrice;
        product.CategoryId = model.CategoryId;
        product.IsActive = model.IsActive;
        product.IsFeatured = model.IsFeatured;

        var newImage = await SaveImageAsync(model.ImageFile);
        if (newImage is not null) product.ImageUrl = newImage;

        SyncVariants(product, model.VariantsText);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Product '{product.Name}' updated.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();
        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Product '{product.Name}' deleted.";
        return RedirectToAction(nameof(Products));
    }

    // ----- Categories (Module 4) -----

    public async Task<IActionResult> Categories()
    {
        var categories = await _db.Categories
            .Include(c => c.Products)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(categories);
    }

    [HttpGet]
    public IActionResult CreateCategory() => View("CategoryForm", new CategoryFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory(CategoryFormViewModel model)
    {
        if (await _db.Categories.AnyAsync(c => c.Name == model.Name.Trim()))
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
        if (!ModelState.IsValid) return View("CategoryForm", model);

        _db.Categories.Add(new Category
        {
            Name = model.Name.Trim(),
            Description = model.Description,
            IsActive = model.IsActive
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category created.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> EditCategory(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        return View("CategoryForm", new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(int id, CategoryFormViewModel model)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        model.Id = id;

        if (await _db.Categories.AnyAsync(c => c.Name == model.Name.Trim() && c.Id != id))
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
        if (!ModelState.IsValid) return View("CategoryForm", model);

        category.Name = model.Name.Trim();
        category.Description = model.Description;
        category.IsActive = model.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category updated.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _db.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound();
        if (category.Products.Count > 0)
        {
            TempData["Error"] = "This category still has products. Move or delete those products first.";
            return RedirectToAction(nameof(Categories));
        }
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category deleted.";
        return RedirectToAction(nameof(Categories));
    }

    // ----- Customers -----

    public async Task<IActionResult> Customers()
    {
        var customers = await _userManager.GetUsersInRoleAsync("Customer");
        ViewBag.OrderCounts = await _db.Orders
            .GroupBy(o => o.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);
        return View(customers.OrderByDescending(c => c.CreatedAt).ToList());
    }

    public async Task<IActionResult> CustomerDetails(string id)
    {
        var customer = await _userManager.FindByIdAsync(id);
        if (customer is null) return NotFound();
        ViewBag.Orders = await _db.Orders.Include(o => o.Items)
            .Where(o => o.UserId == id)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync();
        ViewBag.Addresses = await _db.Addresses.Where(a => a.UserId == id).ToListAsync();
        return View(customer);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCustomerLock(string id)
    {
        var customer = await _userManager.FindByIdAsync(id);
        if (customer is null) return NotFound();

        var isLocked = customer.LockoutEnd.HasValue && customer.LockoutEnd > DateTimeOffset.UtcNow;
        await _userManager.SetLockoutEndDateAsync(customer,
            isLocked ? null : DateTimeOffset.UtcNow.AddYears(100));
        TempData["Success"] = isLocked
            ? $"Customer {customer.Email} unlocked."
            : $"Customer {customer.Email} locked.";
        return RedirectToAction(nameof(Customers));
    }

    // ----- Orders (Module 7) -----

    public async Task<IActionResult> Orders(OrderStatus? status)
    {
        var query = _db.Orders.Include(o => o.User).Include(o => o.Items).Include(o => o.Payment).AsQueryable();
        if (status.HasValue) query = query.Where(o => o.Status == status.Value);
        ViewBag.Status = status;
        return View(await query.OrderByDescending(o => o.PlacedAt).ToListAsync());
    }

    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await _db.Orders
            .Include(o => o.User).Include(o => o.Items).Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int id, OrderStatus status, PaymentStatus paymentStatus)
    {
        var order = await _db.Orders
            .Include(o => o.Items).ThenInclude(i => i.ProductVariant)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        // Cancelling restores stock; un-cancelling takes it again if available.
        if (status == OrderStatus.Cancelled && order.Status != OrderStatus.Cancelled)
        {
            foreach (var item in order.Items)
                if (item.ProductVariant is not null)
                    item.ProductVariant.StockQuantity += item.Quantity;
        }
        else if (status != OrderStatus.Cancelled && order.Status == OrderStatus.Cancelled)
        {
            foreach (var item in order.Items)
            {
                if (item.ProductVariant is not null &&
                    !StoreLogic.CanFulfill(item.ProductVariant.StockQuantity, item.Quantity))
                {
                    TempData["Error"] = "Cannot reopen this order: not enough stock available.";
                    return RedirectToAction(nameof(OrderDetails), new { id });
                }
            }
            foreach (var item in order.Items)
                if (item.ProductVariant is not null)
                    item.ProductVariant.StockQuantity -= item.Quantity;
        }

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;
        if (order.Payment is not null)
        {
            order.Payment.Status = paymentStatus;
            order.Payment.PaidAt = paymentStatus == PaymentStatus.Paid ? DateTime.UtcNow : null;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Order {order.OrderNumber} updated to {status}.";
        return RedirectToAction(nameof(OrderDetails), new { id });
    }

    // ----- Reviews moderation (Module 11) -----

    public async Task<IActionResult> Reviews()
    {
        var reviews = await _db.Reviews
            .Include(r => r.Product).Include(r => r.User)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
        return View(reviews);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review is null) return NotFound();
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Review deleted.";
        return RedirectToAction(nameof(Reviews));
    }

    // ----- Reports (Module 12) -----

    public async Task<IActionResult> Reports()
    {
        var validOrders = _db.Orders.Where(o => o.Status != OrderStatus.Cancelled);

        var productSales = await _db.OrderItems
            .Where(i => i.Order!.Status != OrderStatus.Cancelled)
            .GroupBy(i => i.ProductName)
            .Select(g => new
            {
                ProductName = g.Key,
                QuantitySold = g.Sum(i => i.Quantity),
                Revenue = g.Sum(i => i.UnitPrice * i.Quantity)
            })
            .OrderByDescending(x => x.Revenue)
            .ToListAsync();

        var statusSummary = await _db.Orders
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count(), Amount = g.Sum(o => o.Total) })
            .ToListAsync();

        var model = new ReportsViewModel
        {
            TotalSales = await validOrders.SumAsync(o => (decimal?)o.Total) ?? 0,
            TotalOrders = await validOrders.CountAsync(),
            ProductSales = productSales
                .Select(x => (x.ProductName, x.QuantitySold, x.Revenue)).ToList(),
            StatusSummary = Enum.GetValues<OrderStatus>()
                .Select(s =>
                {
                    var row = statusSummary.FirstOrDefault(x => x.Status == s);
                    return (s, row?.Count ?? 0, row?.Amount ?? 0m);
                }).ToList(),
            RecentOrders = await _db.Orders.Include(o => o.User)
                .OrderByDescending(o => o.PlacedAt).Take(10).ToListAsync()
        };
        return View(model);
    }

    // ----- Helpers -----

    private async Task FillCategoryOptionsAsync(ProductFormViewModel model)
    {
        model.CategoryOptions = await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToListAsync();
    }

    private static void ApplyVariants(Product product, string variantsText)
    {
        var parsed = StoreLogic.ParseVariantLines(variantsText);
        if (parsed.Count == 0) parsed.Add(("Free Size", "Default", 0));
        foreach (var (size, colour, stock) in parsed)
            product.Variants.Add(new ProductVariant { Size = size, Colour = colour, StockQuantity = stock });
    }

    private void SyncVariants(Product product, string variantsText)
    {
        var parsed = StoreLogic.ParseVariantLines(variantsText);
        if (parsed.Count == 0) parsed.Add(("Free Size", "Default", 0));

        // Update matching variants, add new ones, remove ones no longer listed.
        foreach (var (size, colour, stock) in parsed)
        {
            var existing = product.Variants.FirstOrDefault(v =>
                string.Equals(v.Size, size, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(v.Colour, colour, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
                product.Variants.Add(new ProductVariant { Size = size, Colour = colour, StockQuantity = stock });
            else
                existing.StockQuantity = stock;
        }

        var toRemove = product.Variants
            .Where(v => !parsed.Any(p =>
                string.Equals(p.Size, v.Size, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(p.Colour, v.Colour, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        foreach (var variant in toRemove)
            _db.ProductVariants.Remove(variant);
    }

    private void ValidateImage(IFormFile? file)
    {
        if (file is null || file.Length == 0) return;
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".svg", ".gif" };
        if (!allowed.Contains(Path.GetExtension(file.FileName).ToLowerInvariant()))
            ModelState.AddModelError(nameof(ProductFormViewModel.ImageFile),
                "Only image files (jpg, png, webp, svg, gif) are allowed.");
        if (file.Length > 5 * 1024 * 1024)
            ModelState.AddModelError(nameof(ProductFormViewModel.ImageFile),
                "Image must be smaller than 5 MB.");
    }

    private async Task<string?> SaveImageAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return null;

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        var uploads = Path.Combine(_env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(uploads);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        await using var stream = new FileStream(Path.Combine(uploads, fileName), FileMode.Create);
        await file.CopyToAsync(stream);
        return $"/uploads/products/{fileName}";
    }
}
