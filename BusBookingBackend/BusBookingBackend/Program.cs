using BusBookingBackend.Data;
using BusBookingBackend.Services;
using Microsoft.EntityFrameworkCore;
using BusBookingBackend.Repository;
using Microsoft.AspNetCore.Identity;
using BusBookingBackend.Models;

var builder = WebApplication.CreateBuilder(args);


//Adding Controllers
builder.Services.AddControllers();
builder.Services.AddAuthorization();

//Adding Services
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<IBusService, BusService>();
builder.Services.AddScoped<IBookingService, BookingService>();

//Adding Repository
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<AdminRepository>();

//Hashing Password
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();


//Connecting ASP and Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("BusBookingConnection"),
        sql => sql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null)));


// Adding CORS
builder.Services.AddCors(o =>
{
    o.AddPolicy("Angular", p =>
    {
        p.WithOrigins("http://localhost:4200")
         .AllowAnyMethod()
         .AllowAnyHeader()
         .AllowCredentials();
    });
});
  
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
