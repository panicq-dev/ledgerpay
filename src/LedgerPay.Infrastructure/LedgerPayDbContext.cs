using LedgerPay.Domain;
using Microsoft.EntityFrameworkCore;

namespace LedgerPay.Infrastructure;

public class LedgerPayDbContext(DbContextOptions<LedgerPayDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(account =>
        {
            account.Property(a => a.HolderName).HasMaxLength(Account.HolderNameMaxLength);
            account.Property(a => a.Document).HasMaxLength(11).IsFixedLength();
            account.HasIndex(a => a.Document).IsUnique();
        });

        modelBuilder.Entity<LedgerEntry>(entry =>
        {
            entry.Property(e => e.Type).HasConversion<string>().HasMaxLength(6);
            entry.Property(e => e.Amount).HasPrecision(18, 2);
            entry.HasOne<Account>().WithMany().HasForeignKey(e => e.AccountId).OnDelete(DeleteBehavior.Restrict);
            entry.ToTable(table =>
            {
                table.HasCheckConstraint("CK_LedgerEntries_Amount_Positive", "\"Amount\" > 0");
                table.HasCheckConstraint("CK_LedgerEntries_Type", "\"Type\" IN ('Debit', 'Credit')");
            });
        });
    }
}
