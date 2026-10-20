using Javna.Domain.Common;

namespace Javna.Domain.Entities;

public sealed class Client : BaseEntity
{
    private Client() { } // EF Core

    public Client(string name, string apiKey, decimal balance)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        ArgumentOutOfRangeException.ThrowIfNegative(balance);
        Name = name;
        ApiKey = apiKey;
        Balance = balance;
        CreatedAt = DateTime.UtcNow;
    }

    public string Name { get; private set; } = string.Empty;
    public string ApiKey { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }

    public bool CanAfford(decimal amount) => Balance >= amount;

    public void Debit(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        if (!CanAfford(amount))
            throw new InvalidOperationException("Insufficient balance.");
        Balance -= amount;
    }

    public void Credit(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        Balance += amount;
    }
}
