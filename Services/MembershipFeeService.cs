using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Varsayılan aylık aidatı ve her aya ait gerçek ödeme kaydını ayrı yönetir.
public class MembershipFeeService(IStudioRepository repository, MemberService members, StudioClock clock)
{
    public MonthlyFeeDto GetMonthlyFee(int id) => new(id, members.GetRequiredMember(id).MonthlyFee, "TRY");

    // Aylık aidat tutarını değiştirir; örneğin Aralık ayına ait bir ödeme kaydı oluşturmaz.
    public MonthlyFeeDto UpdateMonthlyFee(int id, MonthlyFeeRequest request)
    {
        members.GetRequiredMember(id);
        repository.UpdateMonthlyFee(id, InputRules.Money(request.MonthlyFee, "Aylık aidat"));
        return GetMonthlyFee(id);
    }

    public IReadOnlyList<DueListItemDto> GetDues(string period)
    {
        ValidatePeriod(period);
        var names = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        return repository.GetDues(period)
            .Select(x => new DueListItemDto(x.MemberId, names[x.MemberId], x.Period, x.Amount, x.IsPaid, x.PaidOn, "TRY"))
            .ToArray();
    }

    public MembershipDueDto GetDue(int id, string period)
    {
        var member = members.GetRequiredMember(id);
        ValidatePeriod(period);
        var due = repository.GetDue(id, period);
        // Kayıt yoksa sadece önerilen tutar gösterilir; ödeme yapılmış sayılmaz.
        return new MembershipDueDto(id, period, due?.Amount ?? member.MonthlyFee,
            due?.IsPaid ?? false, due is not null, due?.PaidOn, "TRY");
    }

    public MembershipDueDto UpdateDue(int id, string period, MembershipDueRequest request)
    {
        members.GetRequiredMember(id);
        ValidatePeriod(period);
        var amount = InputRules.Money(request.Amount, "Dönem tutarı");
        if (request.IsPaid is null) throw new ValidationException("isPaid alanı zorunludur.");
        // Ödeme günü “ödendi” yapıldığında yazılır, “bekliyor”a dönünce silinir.
        // Zaten ödenmiş kaydın tutarı düzeltilirse ilk ödeme günü korunur.
        DateOnly? paidOn = request.IsPaid.Value ? repository.GetDue(id, period)?.PaidOn ?? clock.Today : null;
        repository.SaveDue(new MembershipDue(id, period, amount, request.IsPaid.Value, paidOn));
        return GetDue(id, period);
    }

    // Hatalı girilen dönem kaydını kaldırır; üye ve diğer dönemler etkilenmez.
    public void DeleteDue(int id, string period)
    {
        members.GetRequiredMember(id);
        ValidatePeriod(period);
        if (repository.GetDue(id, period) is null) throw new KeyNotFoundException("Bu döneme ait aidat kaydı bulunamadı.");
        repository.DeleteDue(id, period);
    }

    private static void ValidatePeriod(string period)
    {
        if (period.Length != 7 || !DateOnly.TryParseExact(period + "-01", "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new ValidationException("Dönem yyyy-MM biçiminde olmalıdır; örnek: 2026-12.");
    }
}
