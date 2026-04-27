using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Neo4j.Driver;
using RentaCar.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();


builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<VehicleService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<ReservationService>();

// Configure the IDriver interface
var driver = GraphDatabase.Driver("neo4j://localhost:7687", AuthTokens.Basic("neo4j", "12345678"));

// Register the IDriver instance for dependency injection
builder.Services.AddSingleton<IDriver>(driver);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();


app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors(options => options
    .WithOrigins(new[] { "neo4j://127.0.0.1:7687", "http://localhost:5290" })
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials());

app.UseEndpoints(endpoints =>
{
    _ = endpoints.MapControllers();
});


app.Run();