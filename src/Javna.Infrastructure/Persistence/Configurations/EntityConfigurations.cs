using Javna.Domain.Entities;
using Javna.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Javna.Infrastructure.Persistence.Configurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> b)
    {
        b.ToTable("Clients");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.ApiKey).HasMaxLength(128).IsRequired();
        b.Property(x => x.Balance).HasPrecision(18, 4).IsConcurrencyToken();
        b.HasIndex(x => x.ApiKey).IsUnique().HasFilter("[IsDeleted] = 0");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Ignore(x => x.DomainEvents);
    }
}

public sealed class MessageRequestConfiguration : IEntityTypeConfiguration<MessageRequest>
{
    public void Configure(EntityTypeBuilder<MessageRequest> b)
    {
        b.ToTable("MessageRequests");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();

        b.Property(x => x.RecipientNumber)
            .HasConversion(v => v.Value, v => PhoneNumber.Create(v))
            .HasMaxLength(16)
            .IsRequired();

        b.Property(x => x.Body).HasMaxLength(1600).IsRequired();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.AttachmentUrl).HasMaxLength(2048);
        b.Property(x => x.CorrelationId).HasMaxLength(128).IsRequired();
        b.Property(x => x.FailureReason).HasMaxLength(500);

        b.HasOne(x => x.Client)
            .WithMany()
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.ClientId, x.CreatedAt });
        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.CorrelationId);
        b.HasIndex(x => x.RecipientNumber);

        b.HasQueryFilter(x => !x.IsDeleted);
        b.Ignore(x => x.DomainEvents);
    }
}
