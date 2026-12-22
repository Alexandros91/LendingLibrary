using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Data;

public static class DbSeeder
{
    // Κάθε βιβλίο έχει προεπιλεγμένο κείμενο στα αγγλικά (πίνακας Books) και ελληνική μετάφραση (πίνακας BookTranslations).
    // Τα 12 αγγλικά έχουν ΠΡΑΓΜΑΤΙΚΑ ISBN, οπότε δουλεύει η «Fill in from ISBN» του Open Library και φαίνονται εξώφυλλα.
    // Τα 8 με ελληνικό ISBN είναι ΨΕΥΤΙΚΑ (έγκυρο ψηφίο ελέγχου, στο ελληνικό εύρος 978-960).
    private record SeedBook(
        string Title, string Author, string Isbn, int? Year, Genre Genre, int Copies, string Description,
        string TitleEl, string AuthorEl, string DescriptionEl, bool CoverFromOpenLibrary = false);

    // Η σειρά μετράει: τα τελευταία έχουν το μεγαλύτερο Id, άρα εμφανίζονται στις «New arrivals» της αρχικής.
    private static readonly SeedBook[] SeedBooks =
    {
        new("The Little Prince", "Antoine de Saint-Exupéry", "9789600010077", 1943, Genre.Children, 3,
            "A pilot stranded in the desert meets a boy from a tiny planet.",
            "Ο Μικρός Πρίγκιπας", "Αντουάν ντε Σεντ-Εξιπερί", "Ένας πιλότος χαμένος στην έρημο γνωρίζει ένα αγόρι από έναν μικρό πλανήτη."),
        new("1984", "George Orwell", "9780141036144", 1949, Genre.SciFi, 3,
            "A totalitarian state watches everything and rewrites history. Winston Smith dares to think for himself.",
            "1984", "Τζορτζ Όργουελ", "Ένα ολοκληρωτικό κράτος που παρακολουθεί τα πάντα και ξαναγράφει την ιστορία. Ο Γουίνστον Σμιθ τολμά να σκεφτεί μόνος του.", true),
        new("Zorba the Greek", "Nikos Kazantzakis", "9789600010145", 1946, Genre.Novel, 2,
            "An intellectual and a man who lives life to the full, together in Crete.",
            "Βίος και Πολιτεία του Αλέξη Ζορμπά", "Νίκος Καζαντζάκης", "Ένας διανοούμενος και ένας ορμητικός άνθρωπος της ζωής στην Κρήτη."),
        new("Animal Farm", "George Orwell", "9780141036137", 1945, Genre.Novel, 2,
            "The animals of Manor Farm overthrow their owner, and the revolution slowly goes wrong.",
            "Η Φάρμα των Ζώων", "Τζορτζ Όργουελ", "Τα ζώα της φάρμας ανατρέπουν τον ιδιοκτήτη τους και η επανάσταση σιγά σιγά εκτρέπεται.", true),
        new("Crime and Punishment", "Fyodor Dostoevsky", "9789600010213", 1866, Genre.Novel, 1,
            "A student in St Petersburg and the consequences of a terrible act.",
            "Έγκλημα και Τιμωρία", "Φιόντορ Ντοστογιέφσκι", "Ένας φοιτητής στην Αγία Πετρούπολη και οι συνέπειες μιας τρομερής πράξης."),
        new("The Hobbit", "J. R. R. Tolkien", "9780547928227", 1937, Genre.Fantasy, 2,
            "Bilbo Baggins leaves home, reluctantly, on an adventure with thirteen dwarves and a dragon.",
            "Το Χόμπιτ", "Τζ. Ρ. Ρ. Τόλκιν", "Ο Μπίλμπο Μπάγκινς φεύγει απρόθυμα για μια περιπέτεια με δεκατρείς νάνους και έναν δράκο.", true),
        new("The Murderess", "Alexandros Papadiamantis", "9789600010282", 1903, Genre.Novel, 1,
            "The story of Frangogiannou on an island at the start of the 20th century.",
            "Η Φόνισσα", "Αλέξανδρος Παπαδιαμάντης", "Η ιστορία της Φραγκογιαννούς σε ένα νησί των αρχών του 20ού αιώνα."),
        new("Pride and Prejudice", "Jane Austen", "9780141439518", 1813, Genre.Novel, 2,
            "Elizabeth Bennet and Mr Darcy, and what happens when pride meets first impressions.",
            "Περηφάνια και Προκατάληψη", "Τζέιν Όστεν", "Η Ελίζαμπεθ Μπένετ και ο κύριος Ντάρσι, και τι συμβαίνει όταν η περηφάνια συναντά τις πρώτες εντυπώσεις.", true),
        new("Poems", "C. P. Cavafy", "9789600010350", 1935, Genre.Poetry, 1,
            "A collection of poems by the poet of Alexandria.",
            "Ποιήματα", "Κ. Π. Καβάφης", "Συλλογή των ποιημάτων του Αλεξανδρινού ποιητή."),
        new("Murder on the Orient Express", "Agatha Christie", "9780062693662", 1934, Genre.Crime, 2,
            "Hercule Poirot investigates a murder on a train stranded in the snow.",
            "Φόνος στο Οριάν Εξπρές", "Αγκάθα Κρίστι", "Ο Ηρακλής Πουαρό ερευνά έναν φόνο σε ένα τρένο εγκλωβισμένο στο χιόνι.", true),
        new("Sophie's World", "Jostein Gaarder", "9789600010428", 1991, Genre.Other, 1,
            "The history of philosophy told through a novel.",
            "Ο Κόσμος της Σοφίας", "Γιοστέιν Γκάαρντερ", "Η ιστορία της φιλοσοφίας μέσα από ένα μυθιστόρημα."),
        new("Sapiens: A Brief History of Humankind", "Yuval Noah Harari", "9780099590088", 2011, Genre.History, 2,
            "From hunter-gatherers to the modern age: how Homo sapiens came to dominate the planet.",
            "Sapiens: Μια Σύντομη Ιστορία του Ανθρώπου", "Γιουβάλ Νώε Χαράρι", "Από τους κυνηγούς-τροφοσυλλέκτες μέχρι τη σύγχρονη εποχή: πώς ο Homo sapiens κυριάρχησε στον πλανήτη.", true),
        new("The Histories", "Herodotus", "9789600010497", null, Genre.History, 1,
            "The work regarded as the beginning of historical writing, centred on the Persian Wars.",
            "Ιστορίαι", "Ηρόδοτος", "Το έργο που θεωρείται η αρχή της ιστοριογραφίας, με κέντρο τους Περσικούς πολέμους."),
        new("A Brief History of Time", "Stephen Hawking", "9780553380163", 1988, Genre.Science, 2,
            "Black holes, the Big Bang and the nature of time, explained for non-specialists.",
            "Σύντομη Ιστορία του Χρόνου", "Στίβεν Χόκινγκ", "Μαύρες τρύπες, Big Bang και η φύση του χρόνου, για μη ειδικούς.", true),
        new("Dune", "Frank Herbert", "9780441013593", 1965, Genre.SciFi, 2,
            "Politics, religion and ecology on a desert planet, and the boy who will change it.",
            "Ντιουν", "Φρανκ Χέρμπερτ", "Πολιτική, θρησκεία και οικολογία σε έναν πλανήτη-έρημο, και το αγόρι που θα τον αλλάξει.", true),
        new("Brave New World", "Aldous Huxley", "9780099518471", 1932, Genre.SciFi, 2,
            "A comfortable, engineered future where everyone is happy, and nobody is free.",
            "Ο Θαυμαστός Καινούργιος Κόσμος", "Άλντους Χάξλεϊ", "Ένα άνετο, προγραμματισμένο μέλλον όπου όλοι είναι ευτυχισμένοι και κανείς δεν είναι ελεύθερος.", true),
        new("The Old Man and the Sea", "Ernest Hemingway", "9789600010565", 1952, Genre.Novel, 2,
            "An elderly fisherman and his struggle with an enormous fish.",
            "Ο Γέρος και η Θάλασσα", "Έρνεστ Χέμινγουεϊ", "Ένας ηλικιωμένος ψαράς και η μάχη του με ένα τεράστιο ψάρι."),
        new("Frankenstein", "Mary Shelley", "9780141439471", 1818, Genre.SciFi, 1,
            "A young scientist creates life, then runs from what he has made.",
            "Φρανκενστάιν", "Μέρι Σέλεϊ", "Ένας νεαρός επιστήμονας δημιουργεί ζωή και μετά το βάζει στα πόδια από ό,τι έφτιαξε.", true),
        new("The Catcher in the Rye", "J. D. Salinger", "9780316769488", 1951, Genre.Novel, 2,
            "Holden Caulfield wanders New York for a few days after being expelled from school.",
            "Ο Φύλακας στη Σίκαλη", "Τζ. Ντ. Σάλιντζερ", "Ο Χόλντεν Κόλφιλντ περιπλανιέται στη Νέα Υόρκη για λίγες μέρες αφού διώχνεται από το σχολείο.", true),
        new("Harry Potter and the Philosopher's Stone", "J. K. Rowling", "9781408855652", 1997, Genre.Fantasy, 3,
            "A boy learns on his eleventh birthday that he is a wizard.",
            "Ο Χάρι Πότερ και η Φιλοσοφική Λίθος", "Τζ. Κ. Ρόουλινγκ", "Ένα αγόρι μαθαίνει στα έντεκά του ότι είναι μάγος.", true),
    };

    public static async Task SeedAsync(LibraryDbContext db)
    {
        await SeedBooksAsync(db);
        await SeedLoansAsync(db);
    }

    // ---------- ΒΙΒΛΙΑ + ΜΕΤΑΦΡΑΣΕΙΣ + ΑΝΤΙΤΥΠΑ ----------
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

            book.Translations.Add(new BookTranslation
            {
                Culture = AppCultures.GreekLanguage,
                Title = s.TitleEl,
                Author = s.AuthorEl,
                Description = s.DescriptionEl
            });

            for (int c = 0; c < s.Copies; c++)
                book.Copies.Add(new BookCopy { InventoryCode = $"LIB-{copyNumber++:D5}" });

            db.Books.Add(book);
        }

        await db.SaveChangesAsync();
        Console.WriteLine($"[Seeder] Added {SeedBooks.Length} books (with Greek translations) and {copyNumber - 1} copies.");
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
        db.Loans.Add(CreateActiveLoan(maria, FindBook("The Little Prince"), loanedAt: now.AddDays(-5), dueDate: now.AddDays(9)));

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
