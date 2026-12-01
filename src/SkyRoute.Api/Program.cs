using SkyRoute.Api.Bookings;
using SkyRoute.Api.Flights;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<IFlightProvider, GlobalAir>();
builder.Services.AddSingleton<IFlightProvider, BudgetWings>();
builder.Services.AddSingleton<FlightSearch>();

builder.Services.AddSingleton<BookingStore>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/api/airports", () => AirportCatalog.Airports);
app.MapGet("/api/flights", FlightEndpoints.Search)
    .Produces<IReadOnlyList<FlightOffer>>()
    .ProducesValidationProblem();

app.MapPost("/api/bookings", BookingEndpoints.Create)
    .Produces<BookingConfirmation>(StatusCodes.Status201Created)
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status404NotFound);

app.Run();
