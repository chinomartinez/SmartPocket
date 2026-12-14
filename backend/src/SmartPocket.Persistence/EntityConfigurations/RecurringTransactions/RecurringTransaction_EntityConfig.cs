using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartPocket.Domain.RecurringTransactions;
using SmartPocket.Persistence.EntityConfigurations;

namespace SmartPocket.Persistence.EntityConfigurations.RecurringTransactions
{
    internal class RecurringTransaction_EntityConfig : IEntityTypeConfiguration<RecurringTransaction>
    {
        public void Configure(EntityTypeBuilder<RecurringTransaction> builder)
        {
            builder.ToTable("RecurringTransactions");

            builder.Property(x => x.Description)
                .HasMaxLength(300)
                .IsRequired();

            builder.Property(x => x.PlannedAmount)
                .IsNumeric()
                .IsRequired();

            builder.Property(x => x.Frequency)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(x => x.Interval)
                .IsRequired();

            builder.PrimitiveCollection(x => x.DaysOfWeek)
                .IsRequired();

            builder.PrimitiveCollection(x => x.DaysOfMonth)
                .IsRequired();

            builder.Property(x => x.StartDate)
                .IsRequired();

            builder.Property(x => x.GeneratesFrom)
                .IsRequired();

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
