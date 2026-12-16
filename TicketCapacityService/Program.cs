using TicketCapacityService.Services;

var builder = WebApplication.CreateBuilder(args);

// Register gRPC
builder.Services.AddGrpc();

// Register Capacity Manager
builder.Services.AddSingleton<CapacityManager>();

var app = builder.Build();

// Map gRPC Service
app.MapGrpcService<TicketCapacityService.Services.TicketCapacityService>();

app.MapGet("/", () => "Ticket Capacity Service is running.");

app.Run();