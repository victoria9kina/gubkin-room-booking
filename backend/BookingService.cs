using Microsoft.EntityFrameworkCore;

namespace BookingApi;

public class BookingRules(TimeProvider clock)
{
    public DateTime Now => CampusTime.Local(clock.GetUtcNow());

    public void ValidateSlot(DateOnly date, TimeOnly start, TimeOnly end)
    {
        if (end <= start)
            throw new ApiError(400, "Время окончания должно быть позже начала.");
        var duration = end - start;
        if (duration.TotalMinutes < 30 || duration.TotalHours > 4)
            throw new ApiError(400, "Бронь должна длиться от 30 минут до 4 часов.");
        if (start.Ticks % TimeSpan.FromMinutes(15).Ticks != 0 ||
            end.Ticks % TimeSpan.FromMinutes(15).Ticks != 0)
            throw new ApiError(400, "Укажите время с шагом 15 минут.");
        if (start < new TimeOnly(8, 0) || end > new TimeOnly(21, 0) || date.DayOfWeek == DayOfWeek.Sunday)
            throw new ApiError(400, "Аудитории доступны с 08:00 до 21:00, кроме воскресенья.");
        var now = Now;
        if (date.ToDateTime(start) < now || date > DateOnly.FromDateTime(now).AddDays(14))
            throw new ApiError(400, "Выберите будущее время не позднее чем через 14 календарных дней.");
    }

    public static bool IsActive(Booking booking) =>
        booking.Status is BookingStatus.Pending or BookingStatus.Approved;

    public static bool Overlaps(Booking booking, TimeOnly start, TimeOnly end) =>
        IsActive(booking) && booking.Start < end && start < booking.End;

    public BookingStatus ValidateCreation(BookingRequest request, Room room, Role role,
        IEnumerable<Booking> roomBookings, IEnumerable<Booking> userBookings)
    {
        ValidateSlot(request.Date, request.Start, request.End);
        if (role is not (Role.Student or Role.Teacher))
            throw new ApiError(403, "Создавать брони могут студенты и преподаватели.");
        if (string.IsNullOrWhiteSpace(request.Purpose) || request.Attendees < 1 || request.Attendees > room.Capacity)
            throw new ApiError(400, "Укажите цель и количество участников в пределах вместимости аудитории.");
        if (roomBookings.Any(booking => Overlaps(booking, request.Start, request.End)))
            throw new ApiError(409, "Аудитория уже занята в это время.");
        var now = Now;
        if (role == Role.Student && userBookings.Count(booking =>
            IsActive(booking) && booking.Date.ToDateTime(booking.Start) >= now) >= 3)
            throw new ApiError(400, "У студента может быть не больше трёх предстоящих активных броней.");
        return role == Role.Student ? BookingStatus.Pending : BookingStatus.Approved;
    }

    public static void ChangeStatus(Booking booking, BookingStatus target, int userId, Role role)
    {
        if (target == BookingStatus.Cancelled)
        {
            if (role != Role.Admin && userId != booking.UserId)
                throw new ApiError(403, "Отменить бронь может её владелец или администратор.");
        }
        else if (role != Role.Admin)
        {
            throw new ApiError(403, "Подтвердить или отклонить бронь может только администратор.");
        }

        if (!IsActive(booking))
            throw new ApiError(400, "Отменённую или отклонённую бронь изменить нельзя.");
        if (target != BookingStatus.Cancelled && booking.Status != BookingStatus.Pending)
            throw new ApiError(400, "Подтвердить или отклонить можно только заявку на рассмотрении.");
        booking.Status = target;
    }
}

public class BookingService(BookingDb db, BookingRules rules, TimeProvider clock)
{
    public async Task<Booking> CreateAsync(BookingRequest request, int userId, Role role)
    {
        // SQLite reserves the write lock before the conflict and limit checks.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var room = await db.Rooms.FindAsync(request.RoomId)
            ?? throw new ApiError(404, "Аудитория не найдена.");
        var roomBookings = await db.Bookings
            .Where(b => b.RoomId == room.Id && b.Date == request.Date).ToListAsync();
        var today = DateOnly.FromDateTime(rules.Now);
        var userBookings = await db.Bookings.Where(b => b.UserId == userId && b.Date >= today).ToListAsync();
        var status = rules.ValidateCreation(request, room, role, roomBookings, userBookings);
        var booking = new Booking
        {
            RoomId = room.Id, UserId = userId, Date = request.Date, Start = request.Start, End = request.End,
            Purpose = request.Purpose.Trim(), Attendees = request.Attendees, Status = status,
            CreatedAt = clock.GetUtcNow()
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return booking;
    }

    public async Task<Booking> ChangeStatusAsync(int id, BookingStatus status, int userId, Role role)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var booking = await db.Bookings.FindAsync(id) ?? throw new ApiError(404, "Бронь не найдена.");
        BookingRules.ChangeStatus(booking, status, userId, role);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return booking;
    }

    public async Task<Room[]> AvailableAsync(DateOnly date, TimeOnly start, TimeOnly end)
    {
        rules.ValidateSlot(date, start, end);
        var bookings = await db.Bookings.Where(b => b.Date == date).ToListAsync();
        var busy = bookings.Where(b => BookingRules.Overlaps(b, start, end)).Select(b => b.RoomId).ToHashSet();
        return await db.Rooms.Where(room => !busy.Contains(room.Id)).OrderBy(room => room.Number).ToArrayAsync();
    }

    public async Task<RoomUsage[]> UsageAsync(DateOnly from, DateOnly to)
    {
        if (from > to) throw new ApiError(400, "Дата окончания отчёта должна быть не раньше даты начала.");
        var bookings = await db.Bookings.Where(b => b.Status == BookingStatus.Approved &&
            b.Date >= from && b.Date <= to).ToListAsync();
        var hours = bookings.GroupBy(b => b.RoomId)
            .ToDictionary(group => group.Key, group => group.Sum(b => (b.End - b.Start).TotalHours));
        var rooms = await db.Rooms.OrderBy(room => room.Number).ToListAsync();
        return rooms.Select(room => new RoomUsage(room.Id, room.Number, room.Building,
            hours.GetValueOrDefault(room.Id))).ToArray();
    }
}
