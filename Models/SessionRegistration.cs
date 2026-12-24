namespace StudioManagement.Models;

// Bir üyenin belirli bir oturuma kaydıdır. Enrollment ders türünü, bu kayıt ise tek bir oturumu gösterir.
// Kayıt numarası (Id) sırayı belirler: küçük numara önce kaydolmuştur.
public record SessionRegistration(
    int Id,
    int SessionId,
    int MemberId);
