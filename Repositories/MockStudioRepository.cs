using System.Globalization;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Repositories;

// Veritabanı olmadan çalışabilmek için örnek kayıtları uygulama belleğinde tutar.
public class MockStudioRepository : IStudioRepository
{
    private readonly object gate = new();
    private readonly List<Room> rooms = [new(1, "Salon 1"), new(2, "Salon 2"), new(3, "Salon 3")];
    private readonly List<Trainer> trainers = [new(1, "Ece", 600), new(2, "Deniz", 550), new(3, "Ada", 650), new(4, "Can", 500)];
    private readonly List<LessonType> lessonTypes = [new(1, "Reformer"), new(2, "Mat Pilates"), new(3, "Yoga")];
    private readonly List<Member> members = Enumerable.Range(1, 12)
        .Select(id => new Member(id, $"Örnek Üye {id:00}", 1800)).ToList();
    private readonly List<Enrollment> enrollments = Enumerable.Range(1, 12)
        .Select(id => new Enrollment(id, (id - 1) % 3 + 1)).ToList();
    private readonly List<Session> sessions;
    private readonly List<MembershipDue> dues;
    private readonly List<SessionRegistration> registrations = [];
    private int nextRegistrationId = 1;
    private int nextSessionId = 5;
    private int nextMemberId = 13;
    private int nextRoomId = 4;
    private int nextTrainerId = 5;
    private int nextLessonTypeId = 4;
    private readonly StudioClock clock;
    private readonly bool dailyDemoDates;
    private readonly DateOnly seedDate;

    public MockStudioRepository(StudioClock clock, bool dailyDemoDates = false)
    {
        this.clock = clock;
        this.dailyDemoDates = dailyDemoDates;
        var today = clock.Today;
        seedDate = today;
        sessions = [
            new(1, today, new TimeOnly(17, 0), 1, 1, 1, 10),
            new(2, today, new TimeOnly(18, 0), 2, 2, 2, 10),
            new(3, today.AddDays(1), new TimeOnly(10, 0), 3, 3, 3, 10),
            new(4, today.AddDays(-1), new TimeOnly(16, 0), 1, 1, 4, 10)
        ];
        var period = today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        dues = [new(1, period, 1800, true, today), new(2, period, 1800, false, null)];
    }

    // Kopya listeler ve değiştirilemez record'lar, verinin dışarıdan değiştirilmesini önler.

    // Salon, eğitmen ve ders türü
    public IReadOnlyList<Room> GetRooms() { lock (gate) return rooms.ToArray(); }
    public Room AddRoom(string name)
    {
        lock (gate)
        {
            var room = new Room(nextRoomId++, name);
            rooms.Add(room);
            return room;
        }
    }
    public void UpdateRoom(Room room) { lock (gate) rooms[rooms.FindIndex(x => x.Id == room.Id)] = room; }
    public void DeleteRoom(int id) { lock (gate) rooms.RemoveAll(x => x.Id == id); }
    public int CountSessionsByRoom(int roomId) { lock (gate) return sessions.Count(x => x.RoomId == roomId); }

    public IReadOnlyList<LessonType> GetLessonTypes() { lock (gate) return lessonTypes.ToArray(); }
    public LessonType AddLessonType(string name)
    {
        lock (gate)
        {
            var lessonType = new LessonType(nextLessonTypeId++, name);
            lessonTypes.Add(lessonType);
            return lessonType;
        }
    }
    public void UpdateLessonType(LessonType lessonType) { lock (gate) lessonTypes[lessonTypes.FindIndex(x => x.Id == lessonType.Id)] = lessonType; }
    public void DeleteLessonType(int id) { lock (gate) lessonTypes.RemoveAll(x => x.Id == id); }
    public int CountSessionsByLessonType(int lessonTypeId) { lock (gate) return sessions.Count(x => x.LessonTypeId == lessonTypeId); }
    public int CountEnrollmentsByLessonType(int lessonTypeId) { lock (gate) return enrollments.Count(x => x.LessonTypeId == lessonTypeId); }

    public IReadOnlyList<Trainer> GetTrainers() { lock (gate) return trainers.ToArray(); }
    public Trainer? GetTrainer(int id) { lock (gate) return trainers.Find(x => x.Id == id); }
    public Trainer AddTrainer(string name, decimal hourlyFee)
    {
        lock (gate)
        {
            var trainer = new Trainer(nextTrainerId++, name, hourlyFee);
            trainers.Add(trainer);
            return trainer;
        }
    }
    public void DeleteTrainer(int id) { lock (gate) trainers.RemoveAll(x => x.Id == id); }
    public int CountSessionsByTrainer(int trainerId) { lock (gate) return sessions.Count(x => x.TrainerId == trainerId); }
    public void UpdateTrainer(Trainer trainer)
    {
        lock (gate) trainers[trainers.FindIndex(x => x.Id == trainer.Id)] = trainer;
    }

    // Ders programı
    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null)
    {
        lock (gate) return sessions.Select(x => dailyDemoDates
            ? x with { Date = clock.Today.AddDays(x.Date.DayNumber - seedDate.DayNumber) } : x)
            .Where(x => (!date.HasValue || x.Date == date) &&
            (!roomId.HasValue || x.RoomId == roomId)).OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.Id).ToArray();
    }
    public IReadOnlyList<Session> GetSessionsBetween(DateOnly start, DateOnly end) =>
        GetSessions().Where(x => x.Date >= start && x.Date <= end).ToArray();
    public void DeleteSession(int id)
    {
        lock (gate)
        {
            registrations.RemoveAll(x => x.SessionId == id);
            sessions.RemoveAll(x => x.Id == id);
        }
    }
    public Session? GetSession(int id) { lock (gate) return sessions.Find(x => x.Id == id); }
    public Session AddSession(Session session)
    {
        lock (gate)
        {
            var saved = session with { Id = nextSessionId++ };
            sessions.Add(saved);
            return saved;
        }
    }
    public void UpdateSession(Session session)
    {
        lock (gate) sessions[sessions.FindIndex(x => x.Id == session.Id)] = session;
    }

    // Oturuma üye kaydı
    public IReadOnlyList<SessionRegistration> GetRegistrations(int sessionId)
    {
        lock (gate) return registrations.Where(x => x.SessionId == sessionId).OrderBy(x => x.Id).ToArray();
    }
    public IReadOnlyDictionary<int, int> GetRegistrationCounts(int[] sessionIds)
    {
        lock (gate) return registrations.Where(x => sessionIds.Contains(x.SessionId))
            .GroupBy(x => x.SessionId).ToDictionary(x => x.Key, x => x.Count());
    }
    public void AddRegistration(int sessionId, int memberId)
    {
        lock (gate) registrations.Add(new SessionRegistration(nextRegistrationId++, sessionId, memberId));
    }
    public void DeleteRegistration(int sessionId, int memberId)
    {
        lock (gate) registrations.RemoveAll(x => x.SessionId == sessionId && x.MemberId == memberId);
    }

    // Üye ve aylık aidat tutarı
    public IReadOnlyList<Member> GetMembers() { lock (gate) return members.ToArray(); }
    public Member? GetMember(int id) { lock (gate) return members.Find(x => x.Id == id); }
    public Member AddMember(string name)
    {
        lock (gate)
        {
            var member = new Member(nextMemberId++, name, 0);
            members.Add(member);
            return member;
        }
    }
    public void UpdateMemberName(int id, string name)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { Name = name };
        }
    }
    public void UpdateMonthlyFee(int id, decimal amount)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { MonthlyFee = amount };
        }
    }

    public bool HasPaidDue(int memberId) { lock (gate) return dues.Exists(x => x.MemberId == memberId && x.IsPaid); }
    public void DeleteMember(int id)
    {
        lock (gate)
        {
            enrollments.RemoveAll(x => x.MemberId == id);
            dues.RemoveAll(x => x.MemberId == id);
            registrations.RemoveAll(x => x.MemberId == id);
            if (members.RemoveAll(x => x.Id == id) == 0) throw new KeyNotFoundException("Kayıt bulunamadı.");
        }
    }

    // Üye ders kayıtları
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId)
    {
        lock (gate) return enrollments.Where(x => x.MemberId == memberId).ToArray();
    }
    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        lock (gate)
        {
            enrollments.RemoveAll(x => x.MemberId == memberId);
            enrollments.AddRange(lessonTypeIds.Select(id => new Enrollment(memberId, id)));
        }
    }

    // Aylık ödeme kayıtları
    public MembershipDue? GetDue(int memberId, string period)
    {
        lock (gate) return dues.Find(x => x.MemberId == memberId && x.Period == period);
    }
    public IReadOnlyList<MembershipDue> GetDues(string period)
    {
        lock (gate) return dues.Where(x => x.Period == period).OrderBy(x => x.MemberId).ToArray();
    }
    public void DeleteDue(int memberId, string period)
    {
        lock (gate) dues.RemoveAll(x => x.MemberId == memberId && x.Period == period);
    }
    public void SaveDue(MembershipDue due)
    {
        lock (gate)
        {
            dues.RemoveAll(x => x.MemberId == due.MemberId && x.Period == due.Period);
            dues.Add(due);
        }
    }

    // Rapor toplamları
    public IReadOnlyList<DailyCollection> GetDailyCollections(DateOnly start, DateOnly end)
    {
        lock (gate) return dues.Where(x => x.PaidOn >= start && x.PaidOn <= end)
            .GroupBy(x => x.PaidOn!.Value).OrderBy(x => x.Key)
            .Select(x => new DailyCollection(x.Key, x.Sum(due => due.Amount), x.Count())).ToArray();
    }
    public PendingTotal GetPendingTotal(string untilPeriod)
    {
        lock (gate)
        {
            var pending = dues.Where(x => !x.IsPaid && string.CompareOrdinal(x.Period, untilPeriod) <= 0).ToArray();
            return new PendingTotal(pending.Sum(x => x.Amount), pending.Length);
        }
    }
}
