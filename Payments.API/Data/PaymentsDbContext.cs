using Microsoft.EntityFrameworkCore;
using Payments.API.Models;

namespace Payments.API.Data
{
    public class PaymentsDbContext : DbContext
    {
        public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options)
        : base(options)
        {
        }

        public DbSet<Payment> Payments { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Payment>(entity =>
            {
                entity.ToTable("Payments");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.ExternalOperationId)
                    .IsRequired();

                entity.HasIndex(e => e.ExternalOperationId)
                    .IsUnique();

                entity.Property(e => e.CustomerId)
                    .IsRequired();

                entity.Property(e => e.ServiceProviderId)
                    .IsRequired();

                entity.Property(e => e.PaymentMethodId)
                    .IsRequired();

                entity.Property(e => e.Amount)
                    .HasColumnType("decimal(18,2)")
                    .IsRequired();

                entity.Property(e => e.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.Property(e => e.UpdatedAt)
                    .IsRequired(false);
            });
        }

    }
}
