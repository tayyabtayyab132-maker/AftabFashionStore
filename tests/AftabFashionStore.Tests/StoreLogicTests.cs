using AftabFashionStore.Services;
using Xunit;

namespace AftabFashionStore.Tests;

public class StoreLogicTests
{
    [Fact]
    public void Subtotal_SumsPriceTimesQuantity()
    {
        var subtotal = StoreLogic.CalculateSubtotal(new[] { (1000m, 2), (500m, 3) });
        Assert.Equal(3500m, subtotal);
    }

    [Fact]
    public void DeliveryFee_IsChargedBelowThreshold()
    {
        Assert.Equal(250m, StoreLogic.CalculateDeliveryFee(4999m));
        Assert.Equal(5249m, StoreLogic.CalculateTotal(4999m));
    }

    [Fact]
    public void DeliveryFee_IsFreeAtOrAboveThreshold()
    {
        Assert.Equal(0m, StoreLogic.CalculateDeliveryFee(5000m));
        Assert.Equal(0m, StoreLogic.CalculateDeliveryFee(12000m));
        Assert.Equal(0m, StoreLogic.CalculateDeliveryFee(0m));
    }

    [Theory]
    [InlineData(10, 1, true)]
    [InlineData(10, 10, true)]
    [InlineData(10, 11, false)]
    [InlineData(0, 1, false)]
    [InlineData(10, 0, false)]
    [InlineData(10, -2, false)]
    public void CanFulfill_ChecksStock(int stock, int requested, bool expected)
    {
        Assert.Equal(expected, StoreLogic.CanFulfill(stock, requested));
    }

    [Fact]
    public void OrderNumber_HasExpectedFormat()
    {
        var number = StoreLogic.GenerateOrderNumber(new DateTime(2026, 12, 16), "8f3k2qxyz");
        Assert.Equal("AFS-20261216-8F3K2Q", number);
    }

    [Fact]
    public void ParseVariantLines_ParsesSizeColourStock()
    {
        var variants = StoreLogic.ParseVariantLines("M|Black|20\nL|White|5\nbad-line\nS|Red|notanumber");
        Assert.Equal(3, variants.Count);
        Assert.Equal(("M", "Black", 20), variants[0]);
        Assert.Equal(("L", "White", 5), variants[1]);
        Assert.Equal(("S", "Red", 0), variants[2]);
    }

    [Fact]
    public void ParseVariantLines_EmptyText_ReturnsEmpty()
    {
        Assert.Empty(StoreLogic.ParseVariantLines(null));
        Assert.Empty(StoreLogic.ParseVariantLines("   "));
    }
}
