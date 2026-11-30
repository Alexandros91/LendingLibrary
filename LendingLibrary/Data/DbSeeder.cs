using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Data;

public static class DbSeeder
{
    private static readonly (string Title, string Author, int? Year, Genre Genre, int Copies, string Description)[] SeedBooks =
    {
        ("Ο Μικρός Πρίγκιπας", "Αντουάν ντε Σεντ-Εξιπερί", 1943, Genre.Children, 3,
            "Ένας πιλότος χαμένος στην έρημο γνωρίζει ένα αγόρι από έναν μικρό πλανήτη."),
        ("Βίος και Πολιτεία του Αλέξη Ζορμπά", "Νίκος Καζαντζάκης", 1946, Genre.Novel, 2,
            "Ένας διανοούμενος και ένας ορμητικός άνθρωπος της ζωής στην Κρήτη."),
        ("1984", "Τζορτζ Όργουελ", 1949, Genre.SciFi, 3,
            "Ένα ολοκληρωτικό κράτος που παρακολουθεί τα πάντα και ξαναγράφει την ιστορία."),
        ("Το Χόμπιτ", "Τζ. Ρ. Ρ. Τόλκιν", 1937, Genre.Fantasy, 2,
            "Ο Μπίλμπο Μπάγκινς φεύγει απρόθυμα για μια περιπέτεια με νάνους και έναν δράκο."),
        ("Έγκλημα και Τιμωρία", "Φιόντορ Ντοστογιέφσκι", 1866, Genre.Novel, 1,
            "Ένας φοιτητής στην Αγία Πετρούπολη και οι συνέπειες μιας τρομερής πράξης."),
        ("Φόνος στο Οριάν Εξπρές", "Αγκάθα Κρίστι", 1934, Genre.Crime, 2,
            "Ο Ηρακλής Πουαρό ερευνά έναν φόνο σε ένα τρένο εγκλωβισμένο στο χιόνι."),
        ("Ιστορίαι", "Ηρόδοτος", null, Genre.History, 1,
            "Το έργο που θεωρείται η αρχή της ιστοριογραφίας, με κέντρο τους Περσικούς πολέμους."),
        ("Σύντομη Ιστορία του Χρόνου", "Στίβεν Χόκινγκ", 1988, Genre.Science, 2,
            "Μαύρες τρύπες, Big Bang και η φύση του χρόνου, για μη ειδικούς."),
        ("Η Συντροφιά του Δαχτυλιδιού", "Τζ. Ρ. Ρ. Τόλκιν", 1954, Genre.Fantasy, 2,
            "Το πρώτο μέρος του «Άρχοντα των Δαχτυλιδιών»."),
        ("Η Φόνισσα", "Αλέξανδρος Παπαδιαμάντης", 1903, Genre.Novel, 1,
            "Η ιστορία της Φραγκογιαννούς σε ένα νησί των αρχών του 20ού αιώνα."),
        ("Ποιήματα", "Κ. Π. Καβάφης", 1935, Genre.Poetry, 1,
            "Συλλογή των ποιημάτων του Αλεξανδρινού ποιητή."),
        ("Ντιουν", "Φρανκ Χέρμπερτ", 1965, Genre.SciFi, 2,
            "Πολιτική, θρησκεία και οικολογία σε έναν πλανήτη-έρημο."),
        ("Sapiens: Μια Σύντομη Ιστορία του Ανθρώπου", "Γιουβάλ Νώε Χαράρι", 2011, Genre.History, 2,
            "Από τους κυνηγούς-τροφοσυλλέκτες μέχρι τη σύγχρονη εποχή."),
        ("Ο Χάρι Πότερ και η Φιλοσοφική Λίθος", "Τζ. Κ. Ρόουλινγκ", 1997, Genre.Fantasy, 3,
            "Ένα αγόρι μαθαίνει στα έντεκά του ότι είναι μάγος."),
        ("Ο Κόσμος της Σοφίας", "Γιοστέιν Γκάαρντερ", 1991, Genre.Other, 1,
            "Η ιστορία της φιλοσοφίας μέσα από ένα μυθιστόρημα."),
        ("Ο Γέρος και η Θάλασσα", "Έρνεστ Χέμινγουεϊ", 1952, Genre.Novel, 2,
            "Ένας ηλικιωμένος ψαράς και η μάχη του με ένα τεράστιο ψάρι."),
        ("Η Καταγωγή των Ειδών", "Κάρολος Δαρβίνος", 1859, Genre.Science, 1,
            "Το βιβλίο που παρουσίασε τη θεωρία της φυσικής επιλογής."),
        ("Ο Σκύλος των Μπάσκερβιλ", "Άρθουρ Κόναν Ντόιλ", 1902, Genre.Crime, 1,
            "Ο Σέρλοκ Χολμς και ένας θρύλος για ένα δαιμονικό σκυλί στους βάλτους."),
    };

    public static async Task SeedAsync(LibraryDbContext db)
    {
        await SeedBooksAsync(db);
        await SeedLoansAsync(db);
    }

    // ---------- ΒΙΒΛΙΑ + ΑΝΤΙΤΥΠΑ ----------
    private static async Task SeedBooksAsync(LibraryDbContext db)
    {
        if (await db.Books.AnyAsync())
            return;

        var copyNumber = 1;

        for (int i = 0; i < SeedBooks.Length; i++)
        {
            var s = SeedBooks[i];

            var book = new Book
            {
                Title = s.Title,
                Author = s.Author,
                Isbn = $"978960{i + 1:D7}",     // ψεύτικο αλλά έγκυρο σε μορφή: 13 ψηφία
                PublishedYear = s.Year,
                Genre = s.Genre,
                Description = s.Description
            };

            for (int c = 0; c < s.Copies; c++)
                book.Copies.Add(new BookCopy { InventoryCode = $"LIB-{copyNumber++:D5}" });

            db.Books.Add(book);
        }

        await db.SaveChangesAsync();
        Console.WriteLine($"[Seeder] Προστέθηκαν {SeedBooks.Length} βιβλία και {copyNumber - 1} αντίτυπα.");
    }

    // ---------- ΔΑΝΕΙΣΜΟΙ ΓΙΑ ΔΟΚΙΜΕΣ ----------
    private static async Task SeedLoansAsync(LibraryDbContext db)
    {
        if (await db.Loans.AnyAsync())
            return;

        var maria = await db.Members.FirstOrDefaultAsync(m => m.User!.Email == "maria@library.local");
        var giorgos = await db.Members.FirstOrDefaultAsync(m => m.User!.Email == "giorgos@library.local");
        if (maria is null || giorgos is null)
            return;

        var books = await db.Books
            .Include(b => b.Copies)
            .OrderBy(b => b.Id)
            .Take(4)
            .ToListAsync();
        if (books.Count < 4)
            return;

        var now = DateTime.UtcNow;

        // 1. Μαρία: σε δανεισμό, εντός προθεσμίας
        db.Loans.Add(CreateActiveLoan(maria, books[0], loanedAt: now.AddDays(-3), dueDate: now.AddDays(11)));

        // 2. Μαρία: σε δανεισμό, ΣΕ ΚΑΘΥΣΤΕΡΗΣΗ
        db.Loans.Add(CreateActiveLoan(maria, books[1], loanedAt: now.AddDays(-20), dueDate: now.AddDays(-6)));

        // 3. Γιώργος: αίτημα σε εκκρεμότητα (χωρίς αντίτυπο ακόμα)
        db.Loans.Add(new Loan { Member = giorgos, Book = books[2], RequestedAt = now.AddDays(-1) });

        // 4. Γιώργος: παλιός δανεισμός που επιστράφηκε (το αντίτυπο μένει Available)
        db.Loans.Add(new Loan
        {
            Member = giorgos,
            Book = books[3],
            BookCopy = books[3].Copies.First(),
            Status = LoanStatus.Returned,
            RequestedAt = now.AddDays(-40),
            LoanedAt = now.AddDays(-39),
            DueDate = now.AddDays(-25),
            ReturnedAt = now.AddDays(-27)
        });

        await db.SaveChangesAsync();
        Console.WriteLine("[Seeder] Προστέθηκαν 4 δοκιμαστικοί δανεισμοί.");
    }

    private static Loan CreateActiveLoan(Member member, Book book, DateTime loanedAt, DateTime dueDate)
    {
        var copy = book.Copies.First(c => c.Status == CopyStatus.Available);
        copy.Status = CopyStatus.OnLoan;   // το αντίτυπο πρέπει να «συμφωνεί» με τον δανεισμό

        return new Loan
        {
            Member = member,
            Book = book,
            BookCopy = copy,
            Status = LoanStatus.Active,
            RequestedAt = loanedAt.AddDays(-1),
            LoanedAt = loanedAt,
            DueDate = dueDate
        };
    }
}