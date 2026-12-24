using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Salon kayıtlarını yönetir; oturumu olan salonun silinmesini engeller.
public class RoomService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetRooms()
    {
        return repository.GetRooms()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public LookupDto GetById(int id)
    {
        var item = repository.GetRooms().FirstOrDefault(x => x.Id == id)
            ?? throw new KeyNotFoundException("Salon bulunamadı.");
        return new LookupDto(item.Id, item.Name);
    }

    public LookupDto Create(NameRequest request)
    {
        var saved = repository.AddRoom(ValidateName(request.Name));
        return new LookupDto(saved.Id, saved.Name);
    }

    public LookupDto Update(int id, NameRequest request)
    {
        GetById(id);
        repository.UpdateRoom(new Room(id, ValidateName(request.Name, id)));
        return GetById(id);
    }

    public void Delete(int id)
    {
        var item = GetById(id);
        // Bağlı oturum varken silmeye izin verilmez; programdaki derslerin bilgisi kaybolmaz.
        var sessions = repository.CountSessionsByRoom(id);
        if (sessions > 0)
            throw new ConflictException($"{item.Name} silinemez: bu salona bağlı {sessions} oturum var. Önce bu oturumları Ders Programı ekranından başka bir salona taşıyın veya silin.");
        repository.DeleteRoom(id);
    }

    private string ValidateName(string? value, int ownId = 0)
    {
        var name = InputRules.Name(value, "Salon adı");
        if (repository.GetRooms().Any(x => x.Id != ownId && InputRules.SameName(x.Name, name)))
            throw new ConflictException($"{name} adında bir salon zaten var.");
        return name;
    }
}
