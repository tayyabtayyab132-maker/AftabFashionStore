using System.Security.Claims;
using AftabFashionStore.Data;
using AftabFashionStore.Models;
using AftabFashionStore.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AftabFashionStore.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _db;
    public ReviewsController(ApplicationDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReviewFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please give a rating (1-5) and write a short comment.";
            return RedirectToAction("Details", "Shop", new { id = model.ProductId });
        }

        var purchased = await _db.OrderItems.AnyAsync(i =>
            i.ProductId == model.ProductId &&
            i.Order!.UserId == UserId &&
            i.Order.Status != OrderStatus.Cancelled);
        if (!purchased)
        {
            TempData["Error"] = "Only customers who purchased this product can review it.";
            return RedirectToAction("Details", "Shop", new { id = model.ProductId });
        }

        if (await _db.Reviews.AnyAsync(r => r.ProductId == model.ProductId && r.UserId == UserId))
        {
            TempData["Error"] = "You have already reviewed this product.";
            return RedirectToAction("Details", "Shop", new { id = model.ProductId });
        }

        _db.Reviews.Add(new Review
        {
            ProductId = model.ProductId,
            UserId = UserId,
            Rating = model.Rating,
            Comment = model.Comment.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thank you! Your review has been published.";
        return RedirectToAction("Details", "Shop", new { id = model.ProductId });
    }
}
