using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Data;

public static class DbSeeder
{
    // Έχουμε σκόπιμα ΜΙΚΤΟ κατάλογο: αγγλικά και ελληνικά βιβλία.
    //  - Τα αγγλικά έχουν ΠΡΑΓΜΑΤΙΚΑ ISBN, οπότε δουλεύει η «Fill in from ISBN» του Open Library
    //    και φαίνονται εξώφυλλα (CoverFromOpenLibrary = true).
    //  - Τα ελληνικά έχουν ISBN-13 με έγκυρο ψηφίο ελέγχου αλλά ΨΕΥΤΙΚΑ (ανήκουν στο ελληνικό εύρος 978-960).
    private record SeedBook(
        string Title, string Author, string Isbn, int? Year, Genre Genre, int Copies,
        string Description, bool CoverFromOpenLibrary = false);

    // Η σειρά μετράει: τα τελευταία έχουν το μεγαλύτερο Id, άρα εμφανίζονται στις «New arrivals» της αρχικής.
    private static readonly SeedBook[] SeedBooks =
    {
        new("Ο Μικρός Πρίγκιπας", "Αντουάν ντε Σεντ-Εξιπερί", "9789600010077", 1943, Genre.Children, 3,
            "Ένας πιλότος χαμένος στην έρημο γνωρίζει ένα αγόρι από έναν μικρό πλανήτη."),
        new("1984", "George Orwell", "9780141036144", 1949, Genre.SciFi, 3,
            "A totalitarian state watches everything and rewrites history. Winston Smith dares to think for himself.", true),
        new("Βίος και Πολιτεία του Αλέξη Ζορμπά", "Νίκος Καζαντζάκης", "9789600010145", 1946, Genre.Novel, 2,
            "Ένας διανοούμενος και ένας ορμητικός άνθρωπος της ζωής στην Κρήτη."),
        new("Animal Farm", "George Orwell", "9780141036137", 1945, Genre.Novel, 2,
            "The animals of Manor Farm overthrow their owner, and the revolution slowly goes wrong.", true),
        new("Έγκλημα και Τιμωρία", "Φιόντορ Ντοστογιέφσκι", "9789600010213", 1866, Genre.Novel, 1,
            "Ένας φοιτητής στην Αγία Πετρούπολη και οι συνέπειες μιας τρομερής πράξης."),
        new("The Hobbit", "J. R. R. Tolkien", "9780547928227", 1937, Genre.Fantasy, 2,
            "Bilbo Baggins leaves home, reluctantly, on an adventure with thirteen dwarves and a dragon.", true),
        new("Η Φόνισσα", "Αλέξανδρος Παπαδιαμάντης", "9789600010282", 1903, Genre.Novel, 1,
            "Η ιστορία της Φραγκογιαννούς σε ένα νησί των αρχών του 20ού αιώνα."),
        new("Pride and Prejudice", "Jane Austen", "9780141439518", 1813, Genre.Novel, 2,
            "Elizabeth Bennet and Mr Darcy, and what happens when pride meets first impressions.", true),
        new("Ποιήματα", "Κ. Π. Καβάφης", "9789600010350", 1935, Genre.Poetry, 1,
            "Συλλογή των ποιημάτων του Αλεξανδρινού ποιητή."),
        new("Murder on the Orient Express", "Agatha Christie", "9780062693662", 1934, Genre.Crime, 2,
            "Hercule Poirot investigates a murder on a train stranded in the snow.", true),
        new("Ο Κόσμος της Σοφίας", "Γιοστέιν Γκάαρντερ", "9789600010428", 1991, Genre.Other, 1,
            "Η ιστορία της φιλοσοφίας μέσα από ένα μυθιστόρημα."),
        new("Sapiens: A Brief History of Humankind", "Yuval Noah Harari", "9780099590088", 2011, Genre.History, 2,
            "From hunter-gatherers to the modern age: how Homo sapiens came to dominate the planet.", true),
        new("Ιστορίαι", "Ηρόδοτος", "9789600010497", null, Genre.History, 1,
            "Το έργο που θεωρείται η αρχή της ιστοριογραφίας, με κέντρο τους Περσικούς πολέμους."),
        new("A Brief History of Time", "Stephen Hawking", "9780553380163", 1988, Genre.Science, 2,
            "Black holes, the Big Bang and the nature of time, explained for non-specialists.", true),
        new("Dune", "Frank Herbert", "9780441013593", 1965, Genre.SciFi, 2,
            "Politics, religion and ecology on a desert planet, and the boy who will change it.", true),
        new("Brave New World", "Aldous Huxley", "9780099518471", 1932, Genre.SciFi, 2,
            "A comfortable, engineered future where everyone is happy, and nobody is free.", true),
        new("Ο Γέρος και η Θάλασσα", "Έρνεστ Χέμινγουεϊ", "9789600010565", 1952, Genre.Novel, 2,
            "Ένας ηλικιωμένος ψαράς και η μάχη του με ένα τεράστιο ψάρι."),
        new("Frankenstein", "Mary Shelley", "9780141439471", 1818, Genre.SciFi, 1,
            "A young scientist creates life, then runs from what he has made.", true),
        new("To Kill a Mockingbird", "Harper Lee", "9780061120084", 1960, Genre.Novel, 2,
            "Growing up in the American South, Scout Finch watches her father defend an innocent man.", true),
        new("Harry Potter and the Philosopher's Stone", "J. K. Rowling", "9781408855652", 1997, Genre.Fantasy, 3,
            "A boy learns on his eleventh birthday that he is a wizard.", true),
    };

    public static async Task SeedAsync(LibraryDbContext db)
    {
        await SeedBooksAsync(db);
        await SeedLoansAsync(db);
    }

    // ---------- ΒΙΒΛΙΑ + ΑΝΤΙΤΥΠΑ ----------
    private static async Task SeedBooksAsync(LibraryDbContext db)
    {
        // Idempotent: αν υπάρχουν ήδη βιβλία, δεν κάνουμε τίποτα
        if (await db.Books.AnyAsync())
            return;

        var copyNumber = 1;

        foreach (var s in SeedBooks)
        {
            var book = new Book
            {
                Title = s.Title,
                Author = s.Author,
                Isbn = s.Isbn,
                PublishedYear = s.Year,
                Genre = s.Genre,
                Description = s.Description,
                CoverUrl = s.CoverFromOpenLibrary
                    ? $"https://covers.openlibrary.org/b/isbn/{s.Isbn}-L.jpg"
                    : null
            };

            for (int c = 0; c < s.Copies; c++)
                book.Copies.Add(new BookCopy { InventoryCode = $"LIB-{copyNumber++:D5}" });

            db.Books.Add(book);
        }

        await db.SaveChangesAsync();
        Console.WriteLine($"[Seeder] Added {SeedBooks.Length} books and {copyNumber - 1} copies.");
    }

    // ---------- ΔΑΝΕΙΣΜΟΙ ΓΙΑ ΔΟΚΙΜΕΣ ----------
    private static async Task SeedLoansAsync(LibraryDbContext db)
    {
        if (await db.Loans.AnyAsync())
            return;

        var emily = await FindMemberAsync(db, "emily@library.local");
        var james = await FindMemberAsync(db, "james@library.local");
        var maria = await FindMemberAsync(db, "maria@library.local");
        if (emily is null || james is null || maria is null)
            return;

        var books = await db.Books.Include(b => b.Copies).ToListAsync();
        Book FindBook(string title) => books.First(b => b.Title == title);

        var now = DateTime.UtcNow;

        // 1. Emily: σε δανεισμό, εντός προθεσμίας
        db.Loans.Add(CreateActiveLoan(emily, FindBook("The Hobbit"), loanedAt: now.AddDays(-3), dueDate: now.AddDays(11)));

        // 2. Emily: σε δανεισμό, ΣΕ ΚΑΘΥΣΤΕΡΗΣΗ
        db.Loans.Add(CreateActiveLoan(emily, FindBook("Animal Farm"), loanedAt: now.AddDays(-20), dueDate: now.AddDays(-6)));

        // 3. Μαρία: σε δανεισμό, εντός προθεσμίας (ελληνικό βιβλίο)
        db.Loans.Add(CreateActiveLoan(maria, FindBook("Ο Μικρός Πρίγκιπας"), loanedAt: now.AddDays(-5), dueDate: now.AddDays(9)));

        // 4. James: αίτημα σε εκκρεμότητα (χωρίς αντίτυπο ακόμα)
        db.Loans.Add(new Loan { Member = james, Book = FindBook("Dune"), RequestedAt = now.AddDays(-1) });

        // 5. James: παλιός δανεισμός που επιστράφηκε (το αντίτυπο μένει Available)
        var returnedBook = FindBook("Pride and Prejudice");
        db.Loans.Add(new Loan
        {
            Member = james,
            Book = returnedBook,
            BookCopy = returnedBook.Copies.First(),
            Status = LoanStatus.Returned,
            RequestedAt = now.AddDays(-40),
            LoanedAt = now.AddDays(-39),
            DueDate = now.AddDays(-25),
            ReturnedAt = now.AddDays(-27)
        });

        await db.SaveChangesAsync();
        Console.WriteLine("[Seeder] Added 5 demo loans.");
    }

    private static Task<Member?> FindMemberAsync(LibraryDbContext db, string email) =>
        db.Members.FirstOrDefaultAsync(m => m.User!.Email == email);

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
