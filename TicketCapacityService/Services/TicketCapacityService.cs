using Grpc.Core;

namespace TicketCapacityService.Services;
public class TicketCapacityService
    : TicketCapacity.TicketCapacityBase
{
    private readonly CapacityManager _manager;

    public TicketCapacityService(CapacityManager manager)
    {
        _manager = manager;
    }

    public override Task<AvailabilityResponse> GetAvailability(
        AvailabilityRequest request,
        ServerCallContext context)
    {
        var result = _manager.GetAvailability(request.ResourceId);

        if (result is null)
            throw new RpcException(
                new Status(StatusCode.NotFound, "Resource not found."));

        return Task.FromResult(new AvailabilityResponse
        {
            ResourceId = request.ResourceId,
            TotalCapacity = result.Total,
            AvailableCapacity = result.Available
        });
    }

    public override Task<CapacityResponse> Reserve(
        ReservationRequest request,
        ServerCallContext context)
    {
        return Task.FromResult(ToResponse(
            _manager.Reserve(
                request.TransactionId,
                request.ResourceId,
                request.Seats)));
    }

    public override Task<CapacityResponse> Adjust(
        AdjustRequest request,
        ServerCallContext context)
    {
        return Task.FromResult(ToResponse(
            _manager.Adjust(request.TransactionId, request.NewSeats)));
    }

    public override Task<CapacityResponse> Release(
        ReleaseRequest request,
        ServerCallContext context)
    {
        return Task.FromResult(ToResponse(
            _manager.Release(request.TransactionId)));
    }

    public override Task<CapacityResponse> Reset(
        ResetRequest request,
        ServerCallContext context)
    {
        _manager.Reset();

        return Task.FromResult(new CapacityResponse
        {
            Success = true,
            Message = "Capacity has been reset."
        });
    }

    private static CapacityResponse ToResponse(CapacityResult result)
    {
        return new CapacityResponse
        {
            Success = result.Success,
            Message = result.Message,
            RemainingCapacity = result.Remaining
        };
    }
}