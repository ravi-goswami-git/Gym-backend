namespace GymManagement.Api.Data;

/// <summary>One gym, chosen by the code instead of by who is signed in. Null means no gym.</summary>
public record FixedGym(int? GymId) : ICurrentGym;
