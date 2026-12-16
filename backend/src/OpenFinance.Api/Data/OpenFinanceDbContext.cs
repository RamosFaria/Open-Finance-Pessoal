using Microsoft.EntityFrameworkCore;
using OpenFinance.Api.Data.Entities;

namespace OpenFinance.Api.Data;

public sealed class OpenFinanceDbContext(DbContextOptions<OpenFinanceDbContext> options) : DbContext(options)
{
    public DbSet<ItemEntity> Items => Set<ItemEntity>();
    public DbSet<AccountEntity> Accounts => Set<AccountEntity>();
    public DbSet<TransactionEntity> Transactions => Set<TransactionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ItemEntity>(entity =>
        {
            entity.ToTable("Items");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasMaxLength(128);
            entity.Property(x => x.ConnectorName).HasMaxLength(200);
            entity.Property(x => x.Status).HasMaxLength(64);
            entity.Property(x => x.ExecutionStatus).HasMaxLength(64);
            entity.Property(x => x.LastErrorCode).HasMaxLength(128);
        });

        modelBuilder.Entity<AccountEntity>(entity =>
        {
            entity.ToTable("Accounts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasMaxLength(128);
            entity.Property(x => x.ItemId).HasMaxLength(128);
            entity.Property(x => x.Type).HasMaxLength(32);
            entity.Property(x => x.Subtype).HasMaxLength(64);
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.MarketingName).HasMaxLength(200);
            entity.Property(x => x.MaskedNumber).HasMaxLength(32);
            entity.Property(x => x.CurrencyCode).HasMaxLength(8);

            entity.HasOne(x => x.Item)
                .WithMany(x => x.Accounts)
                .HasForeignKey(x => x.ItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TransactionEntity>(entity =>
        {
            entity.ToTable("Transactions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasMaxLength(128);
            entity.Property(x => x.AccountId).HasMaxLength(128);
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.CurrencyCode).HasMaxLength(8);
            entity.Property(x => x.Status).HasMaxLength(32);
            entity.Property(x => x.Type).HasMaxLength(32);
            entity.Property(x => x.Category).HasMaxLength(128);
            entity.Property(x => x.AppCategory).HasMaxLength(128);
            entity.Property(x => x.Kind).HasMaxLength(16);

            // Índice para listar extrato de uma conta ordenado por data.
            entity.HasIndex(x => new { x.AccountId, x.Date });

            // Índice para filtros de período (resumo mensal e lista de transações).
            entity.HasIndex(x => x.BookingDate);

            entity.HasOne(x => x.Account)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
