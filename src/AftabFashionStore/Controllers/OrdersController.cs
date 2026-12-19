using System.Security.Claims;
using AftabFashionStore.Data;
using AftabFashionStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AftabFashionStore.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    public OrdersController(ApplicationDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var orders = await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .Where(o => o.UserId == UserId)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync();
        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items).ThenInclude(i => i.ProductVariant)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        if (order is null) return NotFound();

        if (order.Status is not (OrderStatus.Pending or OrderStatus.Confirmed))
        {
            TempData["Error"] = "This order can no longer be cancelled online. Please contact the store.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Restore stock for every ordered variant.
        foreach (var item in order.Items)
        {
            if (item.ProductVariant is not null)
                item.ProductVariant.StockQuantity += item.Quantity;
        }

        order.Status = OrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;
        if (order.Payment is not null && order.Payment.Status == PaymentStatus.Pending)
            order.Payment.Status = PaymentStatus.Failed;

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Order {order.OrderNumber} has been cancelled and stock restored.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
