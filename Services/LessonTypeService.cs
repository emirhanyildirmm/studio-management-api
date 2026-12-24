using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Ders türlerini yönetir; programda veya üye kaydında kullanılan türün silinmesini engeller.
public class LessonTypeService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetLessonTypes()
    {
        return repository.GetLessonTypes()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public LookupDto GetById(int id)
    {
        var item = repository.GetLessonTypes().FirstOrDefault(x => x.Id == id)
            ?? throw new KeyNotFoundException("Ders türü bulunamadı.");
        return new LookupDto(item.Id, item.Name);
    }

    public LookupDto Create(NameRequest request)
    {
        var saved = repository.AddLessonType(ValidateName(request.Name));
        return new LookupDto(saved.Id, saved.Name);
    }

    public LookupDto Update(int id, NameRequest request)
    {
        GetById(id);
        repository.UpdateLessonType(new LessonType(id, ValidateName(request.Name, id)));
        return GetById(id);
    }

    public void Delete(int id)
    {
        var item = GetById(id);
        // Bağlı oturum varken silmeye izin verilmez; programdaki derslerin bilgisi kaybolmaz.
        var sessions = repository.CountSessionsByLessonType(id);
        if (sessions > 0)
            throw new ConflictException($"{item.Name} silinemez: bu ders türüne bağlı {sessions} oturum var. Önce bu oturumları Ders Programı ekranından başka bir ders türüne taşıyın veya silin.");
        var members = repository.CountEnrollmentsByLessonType(id);
        if (members > 0)
            throw new ConflictException($"{item.Name} silinemez: {members} üyenin ders kaydında kullanılıyor. Önce üyelerin ders seçimini değiştirin.");
        repository.DeleteLessonType(id);
    }

    private string ValidateName(string? value, int ownId = 0)
    {
        var name = InputRules.Name(value, "Ders türü adı");
        if (repository.GetLessonTypes().Any(x => x.Id != ownId && InputRules.SameName(x.Name, name)))
            throw new ConflictException($"{name} adında bir ders türü zaten var.");
        return name;
    }
}
