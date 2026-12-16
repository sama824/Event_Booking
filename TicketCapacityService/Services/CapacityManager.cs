namespace TicketCapacityService.Services;

public sealed class CapacityManager
{
    private readonly object _lock = new();

    private readonly Dictionary<string, int> _capacities = new()
    {
        ["147-R1"] = 167,
        ["147-R2"] = 172,
        ["147-R3"] = 177
    };

    private readonly Dictionary<string, Reservation> _reservations = new();

    public CapacitySnapshot? GetAvailability(string resourceId)
    {
        lock (_lock)
        {
            if (!_capacities.TryGetValue(resourceId, out var capacity))
                return null;

            var reserved = _reservations.Values
                .Where(r => r.ResourceId == resourceId)
                .Sum(r => r.Seats);

            return new CapacitySnapshot(capacity, capacity - reserved);
        }
    }

    public CapacityResult Reserve(string transactionId, string resourceId, int seats)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(transactionId))
                return CapacityResult.Fail("Invalid transaction ID.");

            if (!_capacities.ContainsKey(resourceId))
                return CapacityResult.Fail("Resource not found.");

            if (seats <= 0 || seats > 3)
                return CapacityResult.Fail("Seats must be between 1 and 3.");

            if (_reservations.ContainsKey(transactionId))
                return CapacityResult.Fail("Transaction already exists.");

            var availability = GetAvailability(resourceId)!.Available;

            if (seats > availability)
                return CapacityResult.Fail("Insufficient capacity.");

            _reservations.Add(
                transactionId,
                new Reservation(resourceId, seats));

            return CapacityResult.Ok(availability - seats);
        }
    }

    public CapacityResult Adjust(string transactionId, int newSeats)
    {
        lock (_lock)
        {
            if (!_reservations.TryGetValue(transactionId, out var reservation))
                return CapacityResult.Fail("Reservation not found.");

            if (newSeats <= 0 || newSeats > 3)
                return CapacityResult.Fail("Seats must be between 1 and 3.");

            var difference = newSeats - reservation.Seats;

            var availability = GetAvailability(reservation.ResourceId)!.Available;

            if (difference > availability)
                return CapacityResult.Fail("Insufficient capacity.");

            _reservations[transactionId] =
                reservation with { Seats = newSeats };

            return CapacityResult.Ok(availability - difference);
        }
    }

    public CapacityResult Release(string transactionId)
    {
        lock (_lock)
        {
            if (!_reservations.Remove(transactionId, out var reservation))
                return CapacityResult.Fail("Reservation not found or already released.");

            var availability = GetAvailability(reservation.ResourceId)!.Available;

            return CapacityResult.Ok(availability);
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _reservations.Clear();
        }
    }
}

public record Reservation(string ResourceId, int Seats);

public record CapacitySnapshot(int Total, int Available);

public record CapacityResult(bool Success, string Message, int Remaining)
{
    public static CapacityResult Ok(int remaining) =>
        new(true, "Operation successful.", remaining);

    public static CapacityResult Fail(string message) =>
        new(false, message, 0);
}