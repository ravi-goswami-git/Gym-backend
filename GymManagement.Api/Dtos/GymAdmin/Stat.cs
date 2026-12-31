namespace GymManagement.Api.Dtos;

/// <param name="Before">The same figure one period earlier.</param>
public record Stat(decimal Now, decimal Before);
