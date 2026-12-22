using System.ComponentModel.DataAnnotations;

namespace LendingLibrary.Enums;

// Τα Display names είναι στα αγγλικά και είναι ταυτόχρονα τα κλειδιά για τη μετάφραση
// στο Resources/SharedResource.el.resx. Οι ΤΙΜΕΣ (Novel, OnLoan...) αποθηκεύονται στη βάση και δεν αλλάζουν.

public enum Genre
{
    [Display(Name = "Novel")] Novel,
    [Display(Name = "Science fiction")] SciFi,
    [Display(Name = "Fantasy")] Fantasy,
    [Display(Name = "Crime")] Crime,
    [Display(Name = "History")] History,
    [Display(Name = "Science")] Science,
    [Display(Name = "Children's")] Children,
    [Display(Name = "Poetry")] Poetry,
    [Display(Name = "Other")] Other
}

public enum CopyStatus
{
    [Display(Name = "Available")] Available,
    [Display(Name = "On loan")] OnLoan,
    [Display(Name = "Lost")] Lost
}

public enum LoanStatus
{
    [Display(Name = "Pending")] Pending,
    [Display(Name = "Rejected")] Rejected,
    [Display(Name = "Cancelled")] Cancelled,
    [Display(Name = "Active")] Active,
    [Display(Name = "Returned")] Returned
}

public enum ApprovalStatus
{
    [Display(Name = "Awaiting approval")] Pending,
    [Display(Name = "Approved")] Approved,
    [Display(Name = "Rejected")] Rejected
}
