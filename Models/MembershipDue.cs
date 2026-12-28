namespace StudioManagement.Models;

// Üyenin belirli bir aya ait ödeme tutarını ve ödeme durumunu temsil eder.
// PaidOn paranın alındığı gündür; dönem (hangi ayın aidatı) ile aynı şey değildir.
public record MembershipDue(
    int MemberId,
    string Period,
    decimal Amount,
    bool IsPaid,
    DateOnly? PaidOn);
