using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

/// <param name="Image">A new JPEG in base64. Null keeps the current one.</param>
public record PostRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? Body,
    bool IsActive,
    [MaxLength(2_000_000, ErrorMessage = "The picture is too large.")] byte[]? Image,
    bool RemoveImage,
    DateOnly? ForDate = null);
