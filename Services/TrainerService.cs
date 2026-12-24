using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Eğitmen kayıtlarını ve saatlik ücret bilgisini yönetir; oturumu olan eğitmenin silinmesini engeller.
public class TrainerService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetTrainers()
    {
        return repository.GetTrainers()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public LookupDto GetById(int id)
    {
        var trainer = GetRequiredTrainer(id);
        return new LookupDto(trainer.Id, trainer.Name);
    }

    // Salondan farklı olarak aynı adlı iki eğitmen olabilir; kayıtlar kimlikle ayrılır.
    public LookupDto Create(TrainerRequest request)
    {
        var saved = repository.AddTrainer(InputRules.Name(request.Name, "Eğitmen adı"),
            InputRules.Money(request.HourlyFee, "Saatlik ücret"));
        return new LookupDto(saved.Id, saved.Name);
    }

    public LookupDto Update(int id, NameRequest request)
    {
        var trainer = GetRequiredTrainer(id);
        repository.UpdateTrainer(trainer with { Name = InputRules.Name(request.Name, "Eğitmen adı") });
        return GetById(id);
    }

    public void Delete(int id)
    {
        var trainer = GetRequiredTrainer(id);
        var sessions = repository.CountSessionsByTrainer(id);
        if (sessions > 0)
            throw new ConflictException($"{trainer.Name} silinemez: bu eğitmene bağlı {sessions} oturum var. Önce bu oturumlara Ders Programı ekranından başka bir eğitmen atayın veya oturumları silin.");
        repository.DeleteTrainer(id);
    }

    private Trainer GetRequiredTrainer(int id) => repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");

    public TrainerFeeDto GetTrainerFee(int id)
    {
        var trainer = GetRequiredTrainer(id);
        return new TrainerFeeDto(trainer.Id, trainer.HourlyFee, "TRY");
    }

    public TrainerFeeDto UpdateTrainerFee(int id, TrainerFeeRequest request)
    {
        var trainer = GetRequiredTrainer(id);
        var amount = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        repository.UpdateTrainer(trainer with { HourlyFee = amount });
        return GetTrainerFee(id);
    }
}
