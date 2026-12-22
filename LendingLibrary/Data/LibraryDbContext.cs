using LendingLibrary.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Data;

public class LibraryDbContext : IdentityDbContext<ApplicationUser>
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options) : base(options) { }

    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookTranslation> BookTranslations => Set<BookTranslation>();
    public DbSet<BookCopy> BookCopies => Set<BookCopy>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.ApprovalStatus).HasConversion<string>().HasMaxLength(20);

            e.HasOne(u => u.ReviewedBy)
             .WithMany()
             .HasForeignKey(u => u.ReviewedById)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Member>(e =>
        {
            e.HasOne(m => m.User)
             .WithOne(u => u.Member)
             .HasForeignKey<Member>(m => m.UserId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(m => m.UserId).IsUnique();
        });

        modelBuilder.Entity<Book>(e =>
        {
            e.Property(b => b.Genre).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(b => b.Isbn).IsUnique();
        });

        modelBuilder.Entity<BookTranslation>(e =>
        {
            // Μία μετάφραση ανά βιβλίο και γλώσσα
            e.HasIndex(t => new { t.BookId, t.Culture }).IsUnique();

            // Cascade: η μετάφραση ανήκει στο βιβλίο και δεν έχει νόημα χωρίς αυτό.
            // (Αυτό επιτρέπει και το book.Translations.Remove(...) να σβήνει τη γραμμή.)
            e.HasOne(t => t.Book)
             .WithMany(b => b.Translations)
             .HasForeignKey(t => t.BookId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookCopy>(e =>
        {
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
            e.HasIndex(c => c.InventoryCode).IsUnique();

            e.HasOne(c => c.Book)
             .WithMany(b => b.Copies)
             .HasForeignKey(c => c.BookId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Loan>(e =>
        {
            e.Property(l => l.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();

            e.HasIndex(l => new { l.MemberId, l.Status });
            e.HasIndex(l => new { l.Status, l.DueDate });

            e.HasOne(l => l.Member)
             .WithMany(m => m.Loans)
             .HasForeignKey(l => l.MemberId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(l => l.Book)
             .WithMany(b => b.Loans)
             .HasForeignKey(l => l.BookId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(l => l.BookCopy)
             .WithMany(c => c.Loans)
             .HasForeignKey(l => l.BookCopyId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}