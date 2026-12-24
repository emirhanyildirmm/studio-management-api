using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Üyelerin tek bir oturuma kaydını ve kontenjan dolunca oluşan bekleme listesini yönetir.
public class SessionRegistrationService(IStudioRepository repository, MemberService members)
{
    public IReadOnlyList<SessionMemberDto> GetMembers(int sessionId)
    {
        var session = GetRequiredSession(sessionId);
        var names = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        // Bekleme durumu veritabanında saklanmaz, sıradan hesaplanır. Bu yüzden kesin kayıtlı biri
        // çıkarılınca bekleyen ilk üye ek bir işlem gerekmeden kesin kayda geçer.
        return repository.GetRegistrations(sessionId)
            .Select((x, index) => new SessionMemberDto(x.MemberId, names[x.MemberId], index + 1, index >= session.Capacity))
            .ToArray();
    }

    public IReadOnlyList<SessionMemberDto> Add(int sessionId, SessionMemberRequest request)
    {
        GetRequiredSession(sessionId);
        var member = members.GetRequiredMember(request.MemberId);
        if (repository.GetRegistrations(sessionId).Any(x => x.MemberId == member.Id))
            throw new ConflictException($"{member.Name} bu oturuma zaten kayıtlı.");
        repository.AddRegistration(sessionId, member.Id);
        return GetMembers(sessionId);
    }

    // Yalnızca üye ile oturum arasındaki bağ silinir; üye, oturum ve diğer kayıtlar yerinde kalır.
    public void Remove(int sessionId, int memberId)
    {
        GetRequiredSession(sessionId);
        if (!repository.GetRegistrations(sessionId).Any(x => x.MemberId == memberId))
            throw new KeyNotFoundException("Üyenin bu oturumda kaydı bulunamadı.");
        repository.DeleteRegistration(sessionId, memberId);
    }

    private Session GetRequiredSession(int id) => repository.GetSession(id) ?? throw new KeyNotFoundException("Oturum bulunamadı.");
}
