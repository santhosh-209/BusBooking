using BusBookingBackend.Data;
using BusBookingBackend.Services;
using Microsoft.EntityFrameworkCore;
using BusBookingBackend.Repository;
using Microsoft.AspNetCore.Identity;
using BusBookingBackend.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);


//Adding Controllers
builder.Services.AddControllers();

//Adding Authentication (reads and checks the login token)
var jwt = builder.Configuration.GetSection("Jwt");
var jwtKey = jwt["Key"] ?? throw new InvalidOperationException("Jwt:Key is missing in configuration.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true
        };

        // The token is stored in the "accessToken" cookie, not in an Authorization header
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                context.Token = context.Request.Cookies["accessToken"];
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

//Adding Email (settings come from appsettings.json; the Password comes from user-secrets)
builder.Services.AddOptions<EmailSettings>()
    .Bind(builder.Configuration.GetSection("EmailSettings"))
    .Validate(s => !string.IsNullOrWhiteSpace(s.Host)
        && s.Port > 0 && s.Port <= 65535
        && !string.IsNullOrWhiteSpace(s.SenderEmail)
        && !string.IsNullOrWhiteSpace(s.Password),
        "Email settings are missing or invalid.");
// No ValidateOnStart on purpose: a missing password must only stop the emails, never the whole app.
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<INotificationService, NotificationService>();

//Adding Services
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<IBusService, BusService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IProfileService, ProfileService>();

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
app.UseAuthentication();   // must come before UseAuthorization
app.UseAuthorization();
app.MapControllers();
await app.RunAsync();
