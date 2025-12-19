using Microsoft.EntityFrameworkCore;
using QuotesReadService.Models;

namespace QuotesReadService.Data;

public class QuotesReadDbContext : DbContext
{
    public QuotesReadDbContext(DbContextOptions<QuotesReadDbContext> options)
        : base(options)
    {
    }

    public DbSet<ReadQuote> Quotes => Set<ReadQuote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ReadQuote>()
            .HasKey(q => q.QuoteId);

        modelBuilder.Entity<ReadQuote>()
            .HasIndex(q => q.ClientId);
    }
}
