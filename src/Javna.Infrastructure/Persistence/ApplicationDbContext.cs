using Javna.Application.Abstractions;
using Javna.Application.Common;
using Javna.Domain.Common;
using Javna.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Javna.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IPublisher publisher)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<MessageRequest> MessageRequests => Set<MessageRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("javna");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditAndSoftDelete();

        var entities = ChangeTracker.Entries<BaseEntity>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count != 0)
            .ToList();
        var events = entities.SelectMany(e => e.DomainEvents).ToList();
        entities.ForEach(e => e.ClearDomainEvents());

        var result = await base.SaveChangesAsync(cancellationToken);

        foreach (var domainEvent in events)
            await publisher.Publish(new DomainEventNotification(domainEvent), cancellationToken);

        return result;
    }

    private void ApplyAuditAndSoftDelete()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries())
        {
            switch (entry)
            {
                case { State: EntityState.Added, Entity: IAuditableEntity added }:
                    if (added.CreatedAt == default) added.CreatedAt = now;
                    break;
                case { State: EntityState.Modified, Entity: IAuditableEntity modified }:
                    modified.ModifiedAt = now;
                    break;
                case { State: EntityState.Deleted, Entity: ISoftDelete deleted }:
                    entry.State = EntityState.Modified;
                    deleted.IsDeleted = true;
                    deleted.DeletedAt = now;
                    break;
            }
        }
    }
}
