using LedgerPay.Domain;
using Microsoft.EntityFrameworkCore;

namespace LedgerPay.Infrastructure;

public class LedgerPayDbContext(DbContextOptions<LedgerPayDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<Transfer> Transfers => Set<Transfer>();
    public DbSet<Deposit> Deposits => Set<Deposit>();
    public DbSet <OutboxMessages> OutboxMessages => Set<OutboxMessages>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(account =>
        {
            account.Property(a => a.HolderName).HasMaxLength(Account.HolderNameMaxLength);
            account.Property(a => a.Document).HasMaxLength(11).IsFixedLength();
            account.HasIndex(a => a.Document).IsUnique();
        });

        modelBuilder.Entity<Transfer>(transfer =>
        {
            transfer.Property(t => t.IdempotencyKey).HasMaxLength(100);
            transfer.HasIndex(t => t.IdempotencyKey).IsUnique();
            transfer.Property(t => t.Amount).HasPrecision(18, 2);
            transfer.HasOne<Account>().WithMany().HasForeignKey(t => t.FromAccountId).OnDelete(DeleteBehavior.Restrict);
            transfer.HasOne<Account>().WithMany().HasForeignKey(t => t.ToAccountId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Deposit>(deposit =>
        {
            deposit.Property(d => d.IdempotencyKey).HasMaxLength(100);
            deposit.HasIndex(d => d.IdempotencyKey).IsUnique();
            deposit.Property(d => d.Amount).HasPrecision(18, 2);
            deposit.Property(d => d.BalanceAfter).HasPrecision(18, 2);
            deposit.HasOne<Account>().WithMany().HasForeignKey(d => d.AccountId).OnDelete(DeleteBehavior.Restrict);
            deposit.HasOne<LedgerEntry>().WithOne().HasForeignKey<Deposit>(d => d.LedgerEntryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LedgerEntry>(entry =>
        {
            entry.Property(e => e.Type).HasConversion<string>().HasMaxLength(6);
            entry.Property(e => e.Amount).HasPrecision(18, 2);
            entry.HasOne<Account>().WithMany().HasForeignKey(e => e.AccountId).OnDelete(DeleteBehavior.Restrict);
            entry.HasOne<Transfer>().WithMany().HasForeignKey(e => e.TransferId).OnDelete(DeleteBehavior.Restrict);
            entry.ToTable(table =>
            {
                table.HasCheckConstraint("CK_LedgerEntries_Amount_Positive", "\"Amount\" > 0");
                table.HasCheckConstraint("CK_LedgerEntries_Type", "\"Type\" IN ('Debit', 'Credit')");
            });
        });
        
        modelBuilder.Entity<OutboxMessages>(message =>
        {
            message.Property(m => m.Sequence).UseIdentityByDefaultColumn();
            message.Property(m => m.Payload).HasColumnType("jsonb");
            message.HasIndex(m => m.Sequence).HasFilter("\"ProcessedAt\" IS NULL");
        });
    }
}
