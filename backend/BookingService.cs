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
        if (start < new TimeOnly(8, 30) || end > new TimeOnly(21, 0) || date.DayOfWeek == DayOfWeek.Sunday)
            throw new ApiError(400, "Аудитории доступны с 08:30 до 21:00, кроме воскресенья.");
        var now = Now;
        if (date.ToDateTime(start) < now || date > DateOnly.FromDateTime(now).AddDays(14))
            throw new ApiError(400, "Выберите будущее время не позднее чем через 14 календарных дней.");
    }

    public static bool IsActive(Booking booking) =>
        booking.Status is BookingStatus.Pending or BookingStatus.Approved;

    public static bool Overlaps(Booking booking, TimeOnly start, TimeOnly end) =>
        IsActive(booking) && booking.Start < end && start < booking.End;

    public BookingStatus ValidateCreation(BookingRequest request, Room room, Role role,
        IEnumerable<Booking> roomBookings)
    {
        ValidateSlot(request.Date, request.Start, request.End);
        if (role != Role.Teacher)
            throw new ApiError(403, "Бронировать аудитории могут только преподаватели.");
        if (string.IsNullOrWhiteSpace(request.Purpose) || request.Attendees < 1 || request.Attendees > room.Capacity)
            throw new ApiError(400, "Укажите цель и количество участников в пределах вместимости аудитории.");
        if (roomBookings.Any(booking => Overlaps(booking, request.Start, request.End)))
            throw new ApiError(409, "Аудитория уже занята в это время.");
        return BookingStatus.Approved;
    }

    public static void EnsureTeacherAvailable(IEnumerable<Booking> bookings, int userId,
        DateOnly date, TimeOnly start, TimeOnly end)
    {
        if (bookings.Any(booking => booking.UserId == userId && booking.Date == date &&
            Overlaps(booking, start, end)))
            throw new ApiError(409, "У вас уже есть бронь на это время.");
    }

    public static void ChangeStatus(Booking booking, BookingStatus target, int userId, Role role)
    {
        if (role != Role.Teacher || userId != booking.UserId)
            throw new ApiError(403, "Отменить бронь может только преподаватель, который её создал.");
        if (target != BookingStatus.Cancelled || !IsActive(booking))
            throw new ApiError(400, "Эту бронь изменить нельзя.");
        booking.Status = BookingStatus.Cancelled;
    }
}

public class BookingService(BookingDb db, BookingRules rules, TimeProvider clock)
{
    public async Task<Booking> SaveAsync(BookingRequest request, int userId, Role role, int? bookingId = null)
    {
        // Acquire the write lock before reading conflicts, including on edits.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var existing = bookingId is int id ? await GetEditableAsync(id, userId) : null;
        var room = await db.BookableRooms.SingleOrDefaultAsync(room => room.Id == request.RoomId)
            ?? throw new ApiError(404, "Аудитория не найдена.");
        var relevantBookings = await db.Bookings
            .Where(b => b.Id != bookingId && b.Date == request.Date && (b.RoomId == room.Id || b.UserId == userId))
            .ToListAsync();
        var status = rules.ValidateCreation(request, room, role, relevantBookings.Where(b => b.RoomId == room.Id));
        BookingRules.EnsureTeacherAvailable(relevantBookings, userId, request.Date, request.Start, request.End);
        var booking = existing ?? new Booking { UserId = userId, CreatedAt = clock.GetUtcNow(), Purpose = "" };
        booking.RoomId = room.Id;
        booking.Date = request.Date;
        booking.Start = request.Start;
        booking.End = request.End;
        booking.Purpose = request.Purpose.Trim();
        booking.Attendees = request.Attendees ?? existing?.Attendees ?? 1;
        booking.Status = status;
        if (existing is null) db.Bookings.Add(booking);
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

    public async Task<Room[]> AvailableAsync(DateOnly date, TimeOnly start, TimeOnly end, int userId, int? bookingId)
    {
        rules.ValidateSlot(date, start, end);
        if (bookingId is int id) await GetEditableAsync(id, userId);
        var bookings = await db.Bookings.Where(b => b.Date == date && b.Id != bookingId).ToListAsync();
        BookingRules.EnsureTeacherAvailable(bookings, userId, date, start, end);
        var busy = bookings.Where(b => BookingRules.Overlaps(b, start, end)).Select(b => b.RoomId).ToHashSet();
        return await db.BookableRooms.Where(room => !busy.Contains(room.Id)).OrderBy(room => room.Building).ThenBy(room => room.Number).ToArrayAsync();
    }

    private async Task<Booking> GetEditableAsync(int id, int userId)
    {
        var booking = await db.Bookings.FindAsync(id) ?? throw new ApiError(404, "Бронь не найдена.");
        if (booking.UserId != userId) throw new ApiError(403, "Это бронь другого преподавателя.");
        if (!BookingRules.IsActive(booking)) throw new ApiError(400, "Эту бронь изменить нельзя.");
        return booking;
    }
}
