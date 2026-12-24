using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Programı filtreler, yeni oturumun tarihini ve ilişkili kayıtlarını doğrular.
public class SessionService(IStudioRepository repository, StudioClock clock)
{
    // Oturum süresi veritabanında tutulmaz; stüdyodaki her ders 60 dakikadır.
    private const int SessionMinutes = 60;

    public IReadOnlyList<TodaySessionDto> GetToday()
    {
        return ToDtos(repository.GetSessions(clock.Today))
            .Select(x => new TodaySessionDto(x.Id, x.Time, x.Lesson, x.Room, x.Trainer))
            .ToArray();
    }

    public IReadOnlyList<SessionDto> GetSessions(DateOnly? date, int? roomId)
    {
        if (roomId.HasValue && roomId <= 0)
            throw new ValidationException("Salon kimliği pozitif olmalıdır.");
        if (roomId.HasValue && !repository.GetRooms().Any(x => x.Id == roomId))
            throw new KeyNotFoundException("Salon bulunamadı.");
        return ToDtos(repository.GetSessions(date, roomId));
    }

    public IReadOnlyList<SessionDto> GetWeek(DateOnly? date)
    {
        var (start, end) = StudioClock.WeekOf(InputRules.ReportDate(date, clock.Today));
        return ToDtos(repository.GetSessionsBetween(start, end));
    }

    public SessionDto GetById(int id) => ToDto(repository.GetSession(id)
        ?? throw new KeyNotFoundException("Oturum bulunamadı."));

    public SessionDto Create(SessionRequest request)
    {
        var session = ValidateAndMap(0, request);
        return ToDto(repository.AddSession(session));
    }

    public SessionDto Update(int id, SessionRequest request)
    {
        if (repository.GetSession(id) is null) throw new KeyNotFoundException("Oturum bulunamadı.");
        var session = ValidateAndMap(id, request);
        repository.UpdateSession(session);
        return ToDto(session);
    }

    public void Delete(int id)
    {
        if (repository.GetSession(id) is null) throw new KeyNotFoundException("Oturum bulunamadı.");
        repository.DeleteSession(id);
    }

    // Aynı salonda veya aynı eğitmende saatleri üst üste binen iki oturum planlanamaz.
    private void EnsureNoConflict(Session session)
    {
        var overlapping = repository.GetSessions(session.Date)
            .Where(x => x.Id != session.Id && Math.Abs((x.Time.ToTimeSpan() - session.Time.ToTimeSpan()).TotalMinutes) < SessionMinutes)
            .ToArray();
        var sameRoom = overlapping.FirstOrDefault(x => x.RoomId == session.RoomId);
        if (sameRoom is not null)
            throw new ConflictException($"Seçilen salonda saat {FormatTime(sameRoom.Time)} için başka bir oturum var. Her oturum {SessionMinutes} dakika sayılır; saati veya salonu değiştirin.");
        var sameTrainer = overlapping.FirstOrDefault(x => x.TrainerId == session.TrainerId);
        if (sameTrainer is not null)
            throw new ConflictException($"Seçilen eğitmenin saat {FormatTime(sameTrainer.Time)} için başka bir oturumu var. Her oturum {SessionMinutes} dakika sayılır; saati veya eğitmeni değiştirin.");
    }

    private static string FormatTime(TimeOnly time) => time.ToString("HH.mm", CultureInfo.InvariantCulture);

    private Session ValidateAndMap(int id, SessionRequest request)
    {
        if (request.Date is null || request.Date == DateOnly.MinValue)
            throw new ValidationException("Geçerli bir tarih girin (yyyy-MM-dd).");
        if (!TimeOnly.TryParseExact(request.Time, "HH.mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new ValidationException("Saat HH.mm biçiminde olmalıdır; örnek: 17.00.");
        if (!repository.GetLessonTypes().Any(x => x.Id == request.LessonTypeId))
            throw new ValidationException("Seçilen ders türü mevcut değil.");
        if (!repository.GetRooms().Any(x => x.Id == request.RoomId))
            throw new ValidationException("Seçilen salon mevcut değil.");
        if (repository.GetTrainer(request.TrainerId) is null)
            throw new ValidationException("Seçilen eğitmen mevcut değil.");
        var session = new Session(id, request.Date.Value, time, request.LessonTypeId, request.RoomId, request.TrainerId, request.Capacity);
        EnsureNoConflict(session);
        return session;
    }

    private SessionDto ToDto(Session session) => ToDtos([session])[0];

    // Oturum kimliklerle saklanır; ekranda ders, salon ve eğitmen adları da gerekir.
    // Ad listeleri her oturum için değil, tüm liste için bir kez okunur: 50 oturumda 150 yerine 4 sorgu.
    private SessionDto[] ToDtos(IReadOnlyList<Session> sessions)
    {
        if (sessions.Count == 0) return [];
        var lessons = repository.GetLessonTypes().ToDictionary(x => x.Id, x => x.Name);
        var rooms = repository.GetRooms().ToDictionary(x => x.Id, x => x.Name);
        var trainers = repository.GetTrainers().ToDictionary(x => x.Id, x => x.Name);
        var counts = repository.GetRegistrationCounts(sessions.Select(x => x.Id).ToArray());
        return sessions.Select(x => new SessionDto(x.Id, x.Date, FormatTime(x.Time),
            x.LessonTypeId, lessons[x.LessonTypeId], x.RoomId, rooms[x.RoomId], x.TrainerId, trainers[x.TrainerId],
            x.Capacity, counts.GetValueOrDefault(x.Id))).ToArray();
    }
}
