using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

/// <param name="StartsAt">In the gym's own time.</param>
/// <param name="Weeks">Used when adding: repeats the session every week, this many times in total.</param>
public record SessionRequest(
    int GymClassId,
    int TrainerId,
    DateTime StartsAt,
    [Range(5, 600)] int Minutes,
    [Range(1, 10_000)] int Capacity,
    bool IsCancelled,
    [Range(1, 52)] int? Weeks = null);
