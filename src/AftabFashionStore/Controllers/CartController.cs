using System.Security.Claims;
using AftabFashionStore.Data;
using AftabFashionStore.Models;
using AftabFashionStore.Services;
using AftabFashionStore.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AftabFashionStore.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ApplicationDbContext _db;
    public CartController(ApplicationDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    internal async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await _db.Carts
            .Include(c => c.Items).ThenInclude(i => i.ProductVariant!).ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            _db.Carts.Add(cart);
            await _db.SaveChangesAsync();
        }
        return cart;
    }

    public async Task<IActionResult> Index()
    {
        var cart = await GetOrCreateCartAsync(UserId);
        return View(BuildViewModel(cart));
    }

    internal static CartViewModel BuildViewModel(Cart cart)
    {
        var subtotal = StoreLogic.CalculateSubtotal(
            cart.Items.Select(i => (i.ProductVariant!.Product!.Price, i.Quantity)));
        return new CartViewModel
        {
            Items = cart.Items.ToList(),
            Subtotal = subtotal,
            DeliveryFee = StoreLogic.CalculateDeliveryFee(subtotal),
            Total = StoreLogic.CalculateTotal(subtotal)
        };
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productVariantId, int quantity = 1)
    {
        if (quantity < 1) quantity = 1;

        var variant = await _db.ProductVariants
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == productVariantId && v.Product!.IsActive);
        if (variant is null) return NotFound();

        var cart = await GetOrCreateCartAsync(UserId);
        var existing = cart.Items.FirstOrDefault(i => i.ProductVariantId == productVariantId);
        var wanted = (existing?.Quantity ?? 0) + quantity;

        if (!StoreLogic.CanFulfill(variant.StockQuantity, wanted))
        {
            TempData["Error"] = variant.StockQuantity == 0
                ? $"'{variant.Product!.Name}' ({variant.Label}) is out of stock."
                : $"Only {variant.StockQuantity} piece(s) of '{variant.Product!.Name}' ({variant.Label}) are available.";
            return RedirectToAction("Details", "Shop", new { id = variant.ProductId });
        }

        if (existing is null)
            cart.Items.Add(new CartItem { ProductVariantId = productVariantId, Quantity = quantity });
        else
            existing.Quantity = wanted;

        await _db.SaveChangesAsync();
        TempData["Success"] = $"'{variant.Product!.Name}' added to your cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int cartItemId, int quantity)
    {
        var cart = await GetOrCreateCartAsync(UserId);
        var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId);
        if (item is null) return NotFound();

        if (quantity <= 0)
        {
            _db.CartItems.Remove(item);
        }
        else if (!StoreLogic.CanFulfill(item.ProductVariant!.StockQuantity, quantity))
        {
            TempData["Error"] = $"Only {item.ProductVariant.StockQuantity} piece(s) available for '{item.ProductVariant.Product!.Name}' ({item.ProductVariant.Label}).";
            return RedirectToAction(nameof(Index));
        }
        else
        {
            item.Quantity = quantity;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Cart updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        var cart = await GetOrCreateCartAsync(UserId);
        var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId);
        if (item is null) return NotFound();

        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Item removed from cart.";
        return RedirectToAction(nameof(Index));
    }
}
