using System.ComponentModel.DataAnnotations;

namespace LendingLibrary.Enums;

public enum Genre
{
    [Display(Name = "Μυθιστόρημα")] Novel,
    [Display(Name = "Επιστημονική φαντασία")] SciFi,
    [Display(Name = "Φαντασία")] Fantasy,
    [Display(Name = "Αστυνομικό")] Crime,
    [Display(Name = "Ιστορία")] History,
    [Display(Name = "Επιστήμη")] Science,
    [Display(Name = "Παιδικό")] Children,
    [Display(Name = "Ποίηση")] Poetry,
    [Display(Name = "Άλλο")] Other
}

public enum CopyStatus
{
    [Display(Name = "Διαθέσιμο")] Available,
    [Display(Name = "Δανεισμένο")] OnLoan,
    [Display(Name = "Χαμένο")] Lost
}

public enum LoanStatus
{
    [Display(Name = "Σε εκκρεμότητα")] Pending,
    [Display(Name = "Απορρίφθηκε")] Rejected,
    [Display(Name = "Ακυρώθηκε")] Cancelled,
    [Display(Name = "Σε δανεισμό")] Active,
    [Display(Name = "Επιστράφηκε")] Returned
}

public enum ApprovalStatus
{
    [Display(Name = "Σε αναμονή")] Pending,
    [Display(Name = "Εγκεκριμένος")] Approved,
    [Display(Name = "Απορρίφθηκε")] Rejected
}