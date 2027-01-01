using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GymManagement.Api.Data.Converters;

public class UtcConverter() : ValueConverter<DateTime, DateTime>(
    v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
