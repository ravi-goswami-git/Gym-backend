namespace GymManagement.Api.Dtos;

public record Activity(string Kind, string Name, DateTime At, decimal? Amount);
