using BookingService.Repositories;
using BookingService.Soap;
using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Description;
using CoreWCF.Configuration;
using TicketCapacityService;
using BookingService.WebSockets;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<BookingRepository>();

builder.Services.AddGrpcClient<TicketCapacity.TicketCapacityClient>(options =>
{
    options.Address = new Uri(
        builder.Configuration["TicketCapacityService:Url"]!);
});

// SOAP
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<AvailabilitySoapService>();

// WebSocket
builder.Services.AddTransient<WebSocketHandler>();

var app = builder.Build();
app.UseWebSockets();
app.Map("/ws", async (HttpContext context) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    var handler = context.RequestServices
        .GetRequiredService<WebSocketHandler>();

    using var webSocket =
        await context.WebSockets.AcceptWebSocketAsync();

    await handler.HandleAsync(webSocket);
});
var metadata = app.Services.GetRequiredService<ServiceMetadataBehavior>();
metadata.HttpGetEnabled = true;
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();

// SOAP endpoint
app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<AvailabilitySoapService>();

    serviceBuilder.AddServiceEndpoint<AvailabilitySoapService,
        IAvailabilitySoapService>(
        new BasicHttpBinding(BasicHttpSecurityMode.None),
        "/AvailabilityService.svc");
});

await app.RunAsync();