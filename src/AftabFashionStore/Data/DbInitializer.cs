using AftabFashionStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AftabFashionStore.Data;

/// <summary>
/// Seeds roles, demo accounts, categories and products the first time the
/// app runs. Safe to run again: existing data is left untouched.
/// Demo passwords are documented in README.md and MUST be changed.
/// </summary>
public static class DbInitializer
{
    public const string AdminEmail = "admin@aftabfashion.local";
    public const string AdminPassword = "Admin@123";
    public const string CustomerEmail = "customer@demo.local";
    public const string CustomerPassword = "Customer@123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { "Admin", "Customer" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var admin = await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "Store Admin", "Admin");
        var customer = await EnsureUserAsync(userManager, CustomerEmail, CustomerPassword, "Demo Customer", "Customer");

        if (!await db.Addresses.AnyAsync(a => a.UserId == customer.Id))
        {
            db.Addresses.Add(new Address
            {
                UserId = customer.Id,
                FullName = "Demo Customer",
                Phone = "0300-1234567",
                Line1 = "House 12, Street 4, Model Town",
                City = "Lahore",
                PostalCode = "54000",
                Country = "Pakistan",
                IsDefault = true
            });
            await db.SaveChangesAsync();
        }

        if (await db.Categories.AnyAsync())
            return; // Catalogue already seeded.

        var men = new Category { Name = "Men", Description = "Shirts, trousers and everyday essentials for men." };
        var women = new Category { Name = "Women", Description = "Elegant kurtis, dresses and seasonal styles for women." };
        var shoes = new Category { Name = "Shoes", Description = "Sneakers, formal shoes and sandals." };
        var accessories = new Category { Name = "Accessories", Description = "Bags, watches, belts and finishing touches." };
        db.Categories.AddRange(men, women, shoes, accessories);
        await db.SaveChangesAsync();

        var products = new List<Product>
        {
            Make(men, "Classic Oxford Shirt", "Breathable cotton oxford shirt with a clean tailored fit. Perfect for office and smart-casual days.", 3499, 4499, "classic-oxford-shirt.svg", true,
                ("S","White",12),("M","White",20),("L","White",15),("M","Sky Blue",14),("L","Sky Blue",9)),
            Make(men, "Slim Fit Chinos", "Stretch cotton chinos that move with you. Dress them up with a shirt or down with a tee.", 3999, null, "slim-fit-chinos.svg", false,
                ("30","Khaki",10),("32","Khaki",16),("34","Khaki",8),("32","Navy",12)),
            Make(men, "Premium Polo T-Shirt", "Soft pique-knit polo with ribbed collar. A wardrobe staple in rich seasonal colours.", 2499, 2999, "premium-polo.svg", true,
                ("S","Black",14),("M","Black",22),("L","Black",11),("M","Maroon",13)),
            Make(women, "Embroidered Kurti", "Graceful embroidered kurti in premium lawn fabric with delicate neckline detailing.", 4599, 5999, "embroidered-kurti.svg", true,
                ("S","Rose Pink",9),("M","Rose Pink",15),("L","Rose Pink",7),("M","Mint",10)),
            Make(women, "Floral Summer Dress", "Light, flowy floral dress made for warm days and easy evenings.", 5499, null, "floral-summer-dress.svg", true,
                ("S","Floral Blue",8),("M","Floral Blue",12),("L","Floral Blue",6)),
            Make(women, "Elegant Abaya", "Modest, flowing abaya in soft crepe with subtle cuff detailing.", 6999, 8499, "elegant-abaya.svg", false,
                ("S","Black",10),("M","Black",14),("L","Black",9),("M","Charcoal",7)),
            Make(shoes, "Urban Running Sneakers", "Cushioned sole and breathable mesh upper for all-day comfort.", 7999, 9999, "urban-sneakers.svg", true,
                ("41","White",9),("42","White",14),("43","White",11),("42","Grey",8)),
            Make(shoes, "Leather Formal Shoes", "Polished genuine-look leather formal shoes for office and occasions.", 8999, null, "leather-formal-shoes.svg", false,
                ("41","Brown",7),("42","Brown",10),("43","Black",9)),
            Make(shoes, "Comfort Sandals", "Soft footbed sandals with adjustable straps for daily wear.", 2999, 3799, "comfort-sandals.svg", false,
                ("40","Tan",12),("41","Tan",15),("42","Tan",10)),
            Make(accessories, "Minimal Leather Wallet", "Slim bifold wallet with card slots and a clean premium finish.", 1999, 2499, "leather-wallet.svg", true,
                ("Free Size","Brown",25),("Free Size","Black",20)),
            Make(accessories, "Classic Analog Watch", "Timeless analog watch with leather strap and minimalist dial.", 6499, 7999, "classic-watch.svg", true,
                ("Free Size","Brown Strap",8),("Free Size","Black Strap",8)),
            Make(accessories, "Canvas Tote Bag", "Sturdy canvas tote that carries books, groceries and everything between.", 1799, null, "canvas-tote.svg", false,
                ("Free Size","Natural",30),("Free Size","Olive",18)),
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync();

        // One sample review from the demo customer on a featured product.
        var kurti = products.First(p => p.Name == "Embroidered Kurti");
        db.Reviews.Add(new Review
        {
            ProductId = kurti.Id,
            UserId = customer.Id,
            Rating = 5,
            Comment = "Fabric quality is excellent and the embroidery looks premium. Highly recommended!"
        });
        await db.SaveChangesAsync();
    }

    private static Product Make(Category category, string name, string description, decimal price,
        decimal? compareAt, string image, bool featured,
        params (string Size, string Colour, int Stock)[] variants)
    {
        var product = new Product
        {
            Category = category,
            Name = name,
            Description = description,
            Price = price,
            CompareAtPrice = compareAt,
            ImageUrl = $"/images/products/{image}",
            IsActive = true,
            IsFeatured = featured
        };
        foreach (var (size, colour, stock) in variants)
        {
            product.Variants.Add(new ProductVariant
            {
                Size = size,
                Colour = colour,
                StockQuantity = stock,
                Sku = $"{name[..Math.Min(3, name.Length)].ToUpperInvariant()}-{size}-{colour.Replace(" ", "")}".ToUpperInvariant()
            });
        }
        return product;
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager, string email, string password, string fullName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not seed user {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }
}
