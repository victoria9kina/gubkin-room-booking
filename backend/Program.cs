using BookingApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<BookingDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Booking")));
builder.Services.AddControllers();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<BookingDb>()
        .SeedAsync(scope.ServiceProvider.GetRequiredService<TimeProvider>());
}
app.MapControllers();
app.Run();

public partial class Program;
