using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartPocket.Domain.RecurringTransactions;

namespace SmartPocket.Persistence.EntityConfigurations.RecurringTransactions
{
    internal class RecurringTransactionOccurrence_EntityConfig : IEntityTypeConfiguration<RecurringTransactionOccurrence>
    {
        public void Configure(EntityTypeBuilder<RecurringTransactionOccurrence> builder)
        {
            builder.ToTable("RecurringTransactionOccurrences");

            // No tiene soft delete propio: se oculta con su regla eliminada, y conserva su
            // TransactionId como registro de dónde vino el pago (H27).
            builder.HasQueryFilter(x => !x.RecurringTransaction.IsDeleted);

            // Una ocurrencia por regla y día: hace idempotente el procesamiento de vencimientos.
            builder.HasIndex(x => new { x.RecurringTransactionId, x.DueDate })
                .IsUnique();

            builder.Property(x => x.DueDate)
                .IsRequired();

            builder.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(x => x.Description)
                .HasMaxLength(300)
                .IsRequired();

            builder.Property(x => x.PlannedAmount)
                .IsNumeric()
                .IsRequired();

            builder.Property(x => x.ConfirmedBy)
                .HasConversion<string>()
                .HasMaxLength(20);

            // Una transacción pertenece a una sola ocurrencia.
            builder
                .HasOne(x => x.Transaction)
                .WithOne()
                .HasForeignKey<RecurringTransactionOccurrence>(x => x.TransactionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            builder
                .HasOne(x => x.RecurringTransaction)
                .WithMany()
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            builder
                .HasOne(x => x.Account)
                .WithMany()
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            builder
                .HasOne(x => x.Category)
                .WithMany()
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
