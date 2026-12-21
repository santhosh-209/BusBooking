using Microsoft.EntityFrameworkCore;
using BusBookingBackend.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("BusBookingConnection")));

builder.Services.AddCors(o =>
{
    o.AddPolicy("Angular", p =>
    {
        p.WithOrigins("http://localhost:4200")
         .AllowAnyMethod()
         .AllowAnyHeader();
    });
});
var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();
app.UseCors("Angular");
app.UseAuthorization();

app.MapControllers();

app.Run();
