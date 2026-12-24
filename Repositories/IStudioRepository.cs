using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Veri okumak veya yazmak için hangi metotların kullanılacağını tanımlar.
// Servis aynı metotları çağırır; verinin bellekten mi veritabanından mı geldiğini bilmez.
public interface IStudioRepository
{
    // Salon, eğitmen ve ders türü
    IReadOnlyList<Room> GetRooms();
    Room AddRoom(string name);
    void UpdateRoom(Room room);
    void DeleteRoom(int id);
    int CountSessionsByRoom(int roomId);

    IReadOnlyList<Trainer> GetTrainers();
    Trainer? GetTrainer(int id);
    Trainer AddTrainer(string name, decimal hourlyFee);
    void UpdateTrainer(Trainer trainer);
    void DeleteTrainer(int id);
    int CountSessionsByTrainer(int trainerId);

    IReadOnlyList<LessonType> GetLessonTypes();
    LessonType AddLessonType(string name);
    void UpdateLessonType(LessonType lessonType);
    void DeleteLessonType(int id);
    int CountSessionsByLessonType(int lessonTypeId);
    int CountEnrollmentsByLessonType(int lessonTypeId);

    // Ders programı
    IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null);
    IReadOnlyList<Session> GetSessionsBetween(DateOnly start, DateOnly end);
    Session? GetSession(int id);
    Session AddSession(Session session);
    void UpdateSession(Session session);
    void DeleteSession(int id);

    // Oturuma üye kaydı (kayıt sırasına göre)
    IReadOnlyList<SessionRegistration> GetRegistrations(int sessionId);
    IReadOnlyDictionary<int, int> GetRegistrationCounts(int[] sessionIds);
    void AddRegistration(int sessionId, int memberId);
    void DeleteRegistration(int sessionId, int memberId);

    // Üye ve aylık aidat tutarı
    IReadOnlyList<Member> GetMembers();
    Member? GetMember(int id);
    Member AddMember(string name);
    void UpdateMemberName(int id, string name);
    void UpdateMonthlyFee(int id, decimal amount);
    bool HasPaidDue(int memberId);
    void DeleteMember(int id);

    // Üye ders kayıtları
    IReadOnlyList<Enrollment> GetEnrollments(int memberId);
    void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds);

    // Aylık ödeme kayıtları
    MembershipDue? GetDue(int memberId, string period);
    IReadOnlyList<MembershipDue> GetDues(string period);
    void SaveDue(MembershipDue due);
    void DeleteDue(int memberId, string period);

    // Rapor toplamları
    IReadOnlyList<DailyCollection> GetDailyCollections(DateOnly start, DateOnly end);
    PendingTotal GetPendingTotal(string untilPeriod);
}
