using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

public record MembershipRequest(DateOnly EndDate, MembershipStatus Status, [MaxLength(200)] string? FreezeReason = null);
