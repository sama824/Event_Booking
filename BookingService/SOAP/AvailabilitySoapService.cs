using CoreWCF;
using TicketCapacityService;

namespace BookingService.Soap;

public class AvailabilitySoapService : IAvailabilitySoapService
{
    private readonly TicketCapacity.TicketCapacityClient _client;

    public AvailabilitySoapService(
        TicketCapacity.TicketCapacityClient client)
    {
        _client = client;
    }

    public async Task<AvailabilitySoapResponse> GetAvailability(
        AvailabilitySoapRequest request)
    {
        var result = await _client.GetAvailabilityAsync(
            new AvailabilityRequest
            {
                ResourceId = request.ResourceId
            });

        return new AvailabilitySoapResponse
        {
            TotalCapacity = result.TotalCapacity,
            AvailableCapacity = result.AvailableCapacity
        };
    }
}