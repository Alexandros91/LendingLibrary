using LendingLibrary.Enums;

namespace LendingLibrary.Helpers;

public static class CopyStatusExtensions
{
    public static string BadgeClass(this CopyStatus status) => status switch
    {
        CopyStatus.Available => "bg-success",
        CopyStatus.OnLoan => "bg-primary",
        _ => "bg-danger"   // Lost
    };
}