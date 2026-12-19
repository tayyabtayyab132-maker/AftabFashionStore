using System.Security.Claims;
using AftabFashionStore.Data;
using AftabFashionStore.Models;
using AftabFashionStore.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AftabFashionStore.Controllers;

public class ShopController : Controller
{
    private readonly ApplicationDbContext _db;
    public ShopController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search, int? categoryId, string sort = "newest")
    {
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Include(p => p.Reviews)
            .Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Description.Contains(search));

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        query = sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price),
            "price-desc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var model = new ShopViewModel
        {
            Products = await query.ToListAsync(),
            Categories = await _db.Categories.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(),
            Search = search,
            CategoryId = categoryId,
            Sort = sort
        };
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Include(p => p.Reviews).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

        if (product is null) return NotFound();

        product.Reviews = product.Reviews.OrderByDescending(r => r.CreatedAt).ToList();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var canReview = false;
        var alreadyReviewed = false;
        if (userId is not null)
        {
            alreadyReviewed = product.Reviews.Any(r => r.UserId == userId);
            canReview = !alreadyReviewed && await _db.OrderItems.AnyAsync(i =>
                i.ProductId == id &&
                i.Order!.UserId == userId &&
                i.Order.Status != OrderStatus.Cancelled);
        }

        var related = await _db.Products
            .Include(p => p.Category).Include(p => p.Variants).Include(p => p.Reviews)
            .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != id)
            .Take(4)
            .ToListAsync();

        return View(new ProductDetailsViewModel
        {
            Product = product,
            RelatedProducts = related,
            CanReview = canReview,
            AlreadyReviewed = alreadyReviewed
        });
    }
}
