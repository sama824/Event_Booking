using System.ComponentModel.DataAnnotations;

namespace BookingService.Models;

public class Booking
{
    public Guid Id { get; set; }

    [Required]
    public string ResourceId { get; set; } = string.Empty;

    [Range(1, 3, ErrorMessage = "Seats must be between 1 and 3.")]
    public int Seats { get; set; }
}