using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GymManagement.Api.Data.Converters;

public class DateConverter() : ValueConverter<DateOnly, DateTime>(
    v => v.ToDateTime(TimeOnly.MinValue), v => DateOnly.FromDateTime(v));
