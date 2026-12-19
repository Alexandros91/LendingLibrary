using LendingLibrary.Enums;

namespace LendingLibrary.Helpers;

public static class ApprovalStatusExtensions
{
    public static string BadgeClass(this ApprovalStatus status) => status switch
    {
        ApprovalStatus.Approved => "bg-success",
        ApprovalStatus.Pending => "bg-warning text-dark",
        _ => "bg-danger"
    };
}