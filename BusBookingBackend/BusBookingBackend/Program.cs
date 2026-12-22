using BusBookingBackend.Data;
<<<<<<< Updated upstream
using BusBookingBackend.Services;
using Microsoft.EntityFrameworkCore;
=======
using BusBookingBackend.Repository;
using BusBookingBackend.Services;
using Microsoft.AspNetCore.Identity;
using BusBookingBackend.Models;
>>>>>>> Stashed changes

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddAuthorization();

builder.Services.AddDbContext<AppDbContext>(options =>
<<<<<<< Updated upstream
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("BusBookingConnection"),
        sql => sql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null)));
=======
    options.UseSqlServer(builder.Configuration.GetConnectionString("BusBookingConnection")));
builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<RegisterRepository>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
>>>>>>> Stashed changes

builder.Services.AddCors(o =>
{
    o.AddPolicy("Angular", p =>
    {
        p.WithOrigins("http://localhost:4200")
         .AllowAnyMethod()
         .AllowAnyHeader();
    });
});

builder.Services.AddScoped<IBusService, BusService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();
app.UseCors("Angular");
app.UseAuthorization();

app.MapControllers();

app.Run();
