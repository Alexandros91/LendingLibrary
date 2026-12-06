using LendingLibrary.Enums;

namespace LendingLibrary.Helpers;

public static class LoanStatusExtensions
{
    public static string BadgeClass(this LoanStatus status) => status switch
    {
        LoanStatus.Pending => "bg-warning text-dark",
        LoanStatus.Active => "bg-primary",
        LoanStatus.Returned => "bg-success",
        LoanStatus.Rejected => "bg-danger",
        _ => "bg-secondary"   // Cancelled
    };
}