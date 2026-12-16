namespace BookingService.Models;

public class Booking
{
    public Guid Id { get; set; }

    public string ResourceId { get; set; } = string.Empty;

    public int Seats { get; set; }
}