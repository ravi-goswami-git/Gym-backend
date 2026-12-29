namespace GymManagement.Api.Common;

public static class Amounts
{
    /// <summary>Rounded as the database stores it, so the invoice total still adds up.</summary>
    public static decimal Money(decimal? value) => Math.Round(value ?? 0, 2, MidpointRounding.AwayFromZero);
}
