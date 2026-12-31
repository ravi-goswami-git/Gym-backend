namespace GymManagement.Api.Data.Entities;

public class Payment : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string? Reference { get; set; }
    public DateTime PaidAt { get; set; }
    public int ReceivedByUserId { get; set; }
    public AppUser ReceivedByUser { get; set; } = null!;
}
