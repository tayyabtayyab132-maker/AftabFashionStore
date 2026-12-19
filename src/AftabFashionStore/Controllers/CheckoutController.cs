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
public class CheckoutController : Controller
{
    private readonly ApplicationDbContext _db;
    public CheckoutController(ApplicationDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<Cart?> LoadCartAsync() =>
        await _db.Carts
            .Include(c => c.Items).ThenInclude(i => i.ProductVariant!).ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(c => c.UserId == UserId);

    public async Task<IActionResult> Index()
    {
        var cart = await LoadCartAsync();
        if (cart is null || cart.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty. Add something from the shop first.";
            return RedirectToAction("Index", "Shop");
        }

        var addresses = await _db.Addresses
            .Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault)
            .ToListAsync();

        var subtotal = StoreLogic.CalculateSubtotal(
            cart.Items.Select(i => (i.ProductVariant!.Product!.Price, i.Quantity)));

        return View(new CheckoutViewModel
        {
            Items = cart.Items.ToList(),
            Addresses = addresses,
            Subtotal = subtotal,
            DeliveryFee = StoreLogic.CalculateDeliveryFee(subtotal),
            Total = StoreLogic.CalculateTotal(subtotal),
            AddressId = addresses.FirstOrDefault(a => a.IsDefault)?.Id ?? addresses.FirstOrDefault()?.Id
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
    {
        var cart = await LoadCartAsync();
        if (cart is null || cart.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Shop");
        }

        // Resolve delivery address: saved address OR new address from the form.
        Address? address = null;
        if (model.AddressId.HasValue)
        {
            address = await _db.Addresses.FirstOrDefaultAsync(
                a => a.Id == model.AddressId.Value && a.UserId == UserId);
        }

        if (address is null)
        {
            if (string.IsNullOrWhiteSpace(model.NewFullName) ||
                string.IsNullOrWhiteSpace(model.NewPhone) ||
                string.IsNullOrWhiteSpace(model.NewLine1) ||
                string.IsNullOrWhiteSpace(model.NewCity))
            {
                ModelState.AddModelError(string.Empty,
                    "Please select a saved address or fill in the new delivery address.");
                return await RedisplayAsync(model, cart);
            }

            address = new Address
            {
                UserId = UserId,
                FullName = model.NewFullName.Trim(),
                Phone = model.NewPhone.Trim(),
                Line1 = model.NewLine1.Trim(),
                City = model.NewCity.Trim(),
                PostalCode = model.NewPostalCode,
                Country = "Pakistan",
                IsDefault = !await _db.Addresses.AnyAsync(a => a.UserId == UserId)
            };
            if (model.SaveNewAddress)
                _db.Addresses.Add(address);
        }

        // Final stock validation before placing the order.
        foreach (var item in cart.Items)
        {
            if (!StoreLogic.CanFulfill(item.ProductVariant!.StockQuantity, item.Quantity))
            {
                ModelState.AddModelError(string.Empty,
                    $"'{item.ProductVariant.Product!.Name}' ({item.ProductVariant.Label}) no longer has enough stock. Available: {item.ProductVariant.StockQuantity}.");
                return await RedisplayAsync(model, cart);
            }
        }

        var subtotal = StoreLogic.CalculateSubtotal(
            cart.Items.Select(i => (i.ProductVariant!.Product!.Price, i.Quantity)));
        var deliveryFee = StoreLogic.CalculateDeliveryFee(subtotal);
        var total = subtotal + deliveryFee;

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var order = new Order
            {
                OrderNumber = StoreLogic.GenerateOrderNumber(),
                UserId = UserId,
                Address = model.SaveNewAddress || model.AddressId.HasValue ? address : null,
                ShippingName = address.FullName,
                ShippingPhone = address.Phone,
                ShippingAddress = address.Summary,
                Status = OrderStatus.Pending,
                Subtotal = subtotal,
                DeliveryFee = deliveryFee,
                Total = total,
                PlacedAt = DateTime.UtcNow
            };

            foreach (var item in cart.Items)
            {
                var variant = item.ProductVariant!;
                variant.StockQuantity -= item.Quantity; // inventory reduction
                order.Items.Add(new OrderItem
                {
                    ProductVariantId = variant.Id,
                    ProductId = variant.ProductId,
                    ProductName = variant.Product!.Name,
                    Size = variant.Size,
                    Colour = variant.Colour,
                    UnitPrice = variant.Product.Price,
                    Quantity = item.Quantity
                });
            }

            order.Payment = new Payment
            {
                Method = PaymentMethod.CashOnDelivery,
                Status = PaymentStatus.Pending,
                Amount = total
            };

            _db.Orders.Add(order);
            _db.CartItems.RemoveRange(cart.Items);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] = $"Order {order.OrderNumber} placed successfully! Please keep Rs. {total:N0} ready for Cash on Delivery.";
            return RedirectToAction("Details", "Orders", new { id = order.Id });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<IActionResult> RedisplayAsync(CheckoutViewModel model, Cart cart)
    {
        var subtotal = StoreLogic.CalculateSubtotal(
            cart.Items.Select(i => (i.ProductVariant!.Product!.Price, i.Quantity)));
        model.Items = cart.Items.ToList();
        model.Addresses = await _db.Addresses.Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault).ToListAsync();
        model.Subtotal = subtotal;
        model.DeliveryFee = StoreLogic.CalculateDeliveryFee(subtotal);
        model.Total = StoreLogic.CalculateTotal(subtotal);
        return View("Index", model);
    }
}
