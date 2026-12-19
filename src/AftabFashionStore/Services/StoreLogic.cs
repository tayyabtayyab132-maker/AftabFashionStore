namespace AftabFashionStore.Services;

/// <summary>
/// Pure business rules kept separate from controllers so they are easy to
/// explain in the viva and easy to unit test.
/// </summary>
public static class StoreLogic
{
    public const decimal FreeDeliveryThreshold = 5000m;
    public const decimal StandardDeliveryFee = 250m;

    public static decimal CalculateSubtotal(IEnumerable<(decimal UnitPrice, int Quantity)> lines)
        => lines.Sum(l => l.UnitPrice * l.Quantity);

    public static decimal CalculateDeliveryFee(decimal subtotal)
        => subtotal <= 0 || subtotal >= FreeDeliveryThreshold ? 0m : StandardDeliveryFee;

    public static decimal CalculateTotal(decimal subtotal)
        => subtotal + CalculateDeliveryFee(subtotal);

    /// <summary>True when the requested quantity can be fulfilled from stock.</summary>
    public static bool CanFulfill(int stockQuantity, int requestedQuantity)
        => requestedQuantity > 0 && requestedQuantity <= stockQuantity;

    /// <summary>Human-friendly unique order number, e.g. AFS-20261216-8F3K2Q.</summary>
    public static string GenerateOrderNumber(DateTime utcNow, string uniqueSuffix)
    {
        var suffix = new string(uniqueSuffix.Where(char.IsLetterOrDigit).Take(6).ToArray()).ToUpperInvariant();
        if (suffix.Length < 6) suffix = suffix.PadRight(6, '0');
        return $"AFS-{utcNow:yyyyMMdd}-{suffix}";
    }

    public static string GenerateOrderNumber()
        => GenerateOrderNumber(DateTime.UtcNow, Guid.NewGuid().ToString("N"));

    /// <summary>Parses admin variant lines: "Size|Colour|Stock" (one per line).</summary>
    public static List<(string Size, string Colour, int Stock)> ParseVariantLines(string? text)
    {
        var result = new List<(string, string, int)>();
        if (string.IsNullOrWhiteSpace(text)) return result;

        foreach (var rawLine in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = rawLine.Split('|', StringSplitOptions.TrimEntries);
            if (parts.Length < 2) continue;
            var size = string.IsNullOrWhiteSpace(parts[0]) ? "Free Size" : parts[0];
            var colour = string.IsNullOrWhiteSpace(parts[1]) ? "Default" : parts[1];
            var stock = parts.Length >= 3 && int.TryParse(parts[2], out var parsed) ? Math.Max(0, parsed) : 0;
            result.Add((size, colour, stock));
        }
        return result;
    }
}
