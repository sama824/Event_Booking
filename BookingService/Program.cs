using BookingService.Repositories;
using Grpc.Net.Client;
using TicketCapacityService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<BookingRepository>();
builder.Services.AddGrpcClient<TicketCapacity.TicketCapacityClient>(options =>
{
    options.Address = new Uri(builder.Configuration["TicketCapacityService:Url"]!);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();