using CoreWCF;

namespace BookingService.Soap;

[ServiceContract]
public interface IAvailabilitySoapService
{
    [OperationContract]
    Task<AvailabilitySoapResponse> GetAvailability(
        AvailabilitySoapRequest request);
}

[MessageContract]
public class AvailabilitySoapRequest
{
    [MessageBodyMember]
    public string ResourceId { get; set; } = string.Empty;
}

[MessageContract]
public class AvailabilitySoapResponse
{
    [MessageBodyMember]
    public int TotalCapacity { get; set; }

    [MessageBodyMember]
    public int AvailableCapacity { get; set; }
}