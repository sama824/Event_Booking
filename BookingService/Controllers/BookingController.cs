using Microsoft.AspNetCore.Mvc;
using BookingService.Models;
using BookingService.Repositories;
using BookingService.WebSockets;
using TicketCapacityService;
using Grpc.Core;

namespace BookingService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly BookingRepository _repository;
    private readonly TicketCapacity.TicketCapacityClient _capacityClient;

    public BookingsController(
        BookingRepository repository,
        TicketCapacity.TicketCapacityClient capacityClient)
    {
        _repository = repository;
        _capacityClient = capacityClient;
    }

    [HttpGet("{id}")]
    public IActionResult GetById(Guid id)
    {
        var booking = _repository.GetById(id);

        if (booking is null)
            return NotFound();

        return Ok(booking);
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(_repository.GetAll());
    }

    [HttpPost]
    public async Task<IActionResult> Create(Booking booking)
    {
        booking.Id = Guid.NewGuid();

        try
        {
            var response = await _capacityClient.ReserveAsync(
                new ReservationRequest
                {
                    TransactionId = booking.Id.ToString(),
                    ResourceId = booking.ResourceId,
                    Seats = booking.Seats
                });

            if (!response.Success)
                return BadRequest(response.Message);

            _repository.Add(booking);

            await WebSocketHandler.NotifyResourceAsync(
                booking.ResourceId,
                booking.Id.ToString(),
                "created",
                response.RemainingCapacity);

            return CreatedAtAction(
                nameof(GetById),
                new { id = booking.Id },
                booking);
        }
        catch (RpcException)
        {
            return StatusCode(503, "Ticket Capacity Service is unavailable.");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, Booking updatedBooking)
    {
        var existing = _repository.GetById(id);

        if (existing is null)
            return NotFound();

        if (updatedBooking.ResourceId != existing.ResourceId)
            return BadRequest("Changing ResourceId is not supported.");

        try
        {
            var response = await _capacityClient.AdjustAsync(
                new AdjustRequest
                {
                    TransactionId = id.ToString(),
                    NewSeats = updatedBooking.Seats
                });

            if (!response.Success)
                return BadRequest(response.Message);

            existing.Seats = updatedBooking.Seats;
            _repository.Update(existing);

            await WebSocketHandler.NotifyResourceAsync(
                existing.ResourceId,
                id.ToString(),
                "updated",
                response.RemainingCapacity);

            return Ok(existing);
        }
        catch (RpcException)
        {
            return StatusCode(503, "Ticket Capacity Service is unavailable.");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var booking = _repository.GetById(id);

        if (booking is null)
            return NotFound();

        try
        {
            var response = await _capacityClient.ReleaseAsync(
                new ReleaseRequest
                {
                    TransactionId = id.ToString()
                });

            if (!response.Success)
                return BadRequest(response.Message);

            _repository.Delete(id);

            await WebSocketHandler.NotifyResourceAsync(
                booking.ResourceId,
                id.ToString(),
                "cancelled",
                response.RemainingCapacity);

            return NoContent();
        }
        catch (RpcException)
        {
            return StatusCode(503, "Ticket Capacity Service is unavailable.");
        }
    }
}