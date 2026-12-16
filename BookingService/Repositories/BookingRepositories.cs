using BookingService.Models;

namespace BookingService.Repositories;

public class BookingRepository
{
    private readonly List<Booking> _bookings = new();

    public Booking? GetById(Guid id)
    {
        return _bookings.FirstOrDefault(b => b.Id == id);
    }

    public List<Booking> GetAll()
    {
        return _bookings.ToList();
    }

    public void Add(Booking booking)
    {
        _bookings.Add(booking);
    }

    public bool Update(Booking booking)
    {
        var existing = GetById(booking.Id);

        if (existing is null)
            return false;

        existing.ResourceId = booking.ResourceId;
        existing.Seats = booking.Seats;

        return true;
    }

    public bool Delete(Guid id)
    {
        var booking = GetById(id);

        if (booking is null)
            return false;

        _bookings.Remove(booking);
        return true;
    }
}