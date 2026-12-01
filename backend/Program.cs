using System.Text;
using System.Text.Json.Serialization;
using BookingApi;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!));
builder.Services.AddSingleton(new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<BookingDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Booking")));
builder.Services.AddScoped<BookingRules>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<RoomService>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)))
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = _ =>
        new BadRequestObjectResult(new ProblemDetails { Status = 400,
            Title = "Неверные данные", Detail = "Проверьте обязательные поля и формат значений." })
        { ContentTypes = { "application/problem+json" } });

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = "booking-api", ValidAudience = "booking-client", IssuerSigningKey = key,
        ValidateIssuerSigningKey = true
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<BookingDb>()
        .SeedAsync(scope.ServiceProvider.GetRequiredService<TimeProvider>());
}
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (ApiError error)
    {
        await Results.Problem(statusCode: error.Status, title: error.Message).ExecuteAsync(context);
    }
});
app.UseStatusCodePages(async status =>
{
    var response = status.HttpContext.Response;
    var title = response.StatusCode switch
    {
        401 => "Войдите в систему.",
        403 => "У вашей роли нет доступа к этому действию.",
        404 => "Запрошенный ресурс не найден.",
        _ => "Запрос не выполнен."
    };
    await Results.Problem(statusCode: response.StatusCode, title: title).ExecuteAsync(status.HttpContext);
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapBookingSwagger();
app.Run();

public partial class Program;
