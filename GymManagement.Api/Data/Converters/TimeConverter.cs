using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GymManagement.Api.Data.Converters;

public class TimeConverter() : ValueConverter<TimeOnly, TimeSpan>(
    v => v.ToTimeSpan(), v => TimeOnly.FromTimeSpan(v));
