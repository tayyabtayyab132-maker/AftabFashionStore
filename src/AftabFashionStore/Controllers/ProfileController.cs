using System.Security.Claims;
using AftabFashionStore.Data;
using AftabFashionStore.Models;
using AftabFashionStore.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AftabFashionStore.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public ProfileController(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        ViewBag.Addresses = await _db.Addresses
            .Where(a => a.UserId == user.Id)
            .OrderByDescending(a => a.IsDefault)
            .ToListAsync();
        ViewBag.OrderCount = await _db.Orders.CountAsync(o => o.UserId == user.Id);
        return View(user);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        var profile = await _db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);

        return View(new ProfileEditViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Phone = profile?.Phone ?? user.PhoneNumber,
            DateOfBirth = profile?.DateOfBirth
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProfileEditViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        user.FullName = model.FullName;
        user.PhoneNumber = model.Phone;
        if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
        {
            var emailResult = await _userManager.SetEmailAsync(user, model.Email);
            if (!emailResult.Succeeded)
            {
                foreach (var e in emailResult.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return View(model);
            }
            await _userManager.SetUserNameAsync(user, model.Email);
        }
        await _userManager.UpdateAsync(user);

        var profile = await _db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
        if (profile is null)
        {
            profile = new CustomerProfile { UserId = user.Id };
            _db.CustomerProfiles.Add(profile);
        }
        profile.FullName = model.FullName;
        profile.Phone = model.Phone;
        profile.DateOfBirth = model.DateOfBirth;
        await _db.SaveChangesAsync();

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Password changed successfully.";
        return RedirectToAction(nameof(Index));
    }

    // ----- Delivery addresses -----

    public async Task<IActionResult> Addresses()
    {
        var addresses = await _db.Addresses
            .Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault)
            .ToListAsync();
        return View(addresses);
    }

    [HttpGet]
    public IActionResult CreateAddress() => View("AddressForm", new Address { Country = "Pakistan" });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAddress(Address model)
    {
        model.UserId = UserId;
        ModelState.Remove(nameof(Address.UserId));
        if (!ModelState.IsValid) return View("AddressForm", model);

        if (model.IsDefault)
            await ClearDefaultAddressAsync();
        else if (!await _db.Addresses.AnyAsync(a => a.UserId == UserId))
            model.IsDefault = true;

        _db.Addresses.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Address saved.";
        return RedirectToAction(nameof(Addresses));
    }

    [HttpGet]
    public async Task<IActionResult> EditAddress(int id)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == UserId);
        return address is null ? NotFound() : View("AddressForm", address);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAddress(int id, Address model)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == UserId);
        if (address is null) return NotFound();

        model.Id = id;
        model.UserId = UserId;
        ModelState.Remove(nameof(Address.UserId));
        if (!ModelState.IsValid) return View("AddressForm", model);

        if (model.IsDefault && !address.IsDefault)
            await ClearDefaultAddressAsync();

        address.FullName = model.FullName;
        address.Phone = model.Phone;
        address.Line1 = model.Line1;
        address.City = model.City;
        address.PostalCode = model.PostalCode;
        address.Country = model.Country;
        address.IsDefault = model.IsDefault;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Address updated.";
        return RedirectToAction(nameof(Addresses));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == UserId);
        if (address is null) return NotFound();
        _db.Addresses.Remove(address);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Address deleted.";
        return RedirectToAction(nameof(Addresses));
    }

    private async Task ClearDefaultAddressAsync()
    {
        var defaults = await _db.Addresses.Where(a => a.UserId == UserId && a.IsDefault).ToListAsync();
        foreach (var d in defaults) d.IsDefault = false;
    }
}
