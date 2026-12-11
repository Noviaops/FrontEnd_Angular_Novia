using BORahaeHub.API.Services;
using Xunit;

namespace BORahaeHub.API.Tests;

public sealed class SaleCalculationTests
{
    [Theory]
    [InlineData(100000, 2500, 102500)]
    [InlineData(420000, 10500, 430500)]
    [InlineData(100, 2.50, 102.50)]
    [InlineData(1, 0.03, 1.03)]
    public void Ppn_is_2_5_percent_and_total_is_subtotal_plus_ppn(
        decimal subtotal,
        decimal expectedPpn,
        decimal expectedTotal)
    {
        var totals = SaleService.CalculateTotals(subtotal);

        Assert.Equal(decimal.Round(subtotal, 2), totals.Subtotal);
        Assert.Equal(expectedPpn, totals.Ppn);
        Assert.Equal(expectedTotal, totals.Total);
    }

    [Fact]
    public void Ppn_uses_decimal_rounding_to_two_places()
    {
        var totals = SaleService.CalculateTotals(0.20m);

        Assert.Equal(0.01m, totals.Ppn);
        Assert.Equal(0.21m, totals.Total);
    }
}
