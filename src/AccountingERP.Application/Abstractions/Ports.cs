using AccountingERP.Domain.Accounts;
using AccountingERP.Domain.FiscalYears;
using AccountingERP.Domain.Journals;

namespace AccountingERP.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

/// <summary>
/// Runs a use case atomically: everything the work changes is committed together,
/// or rolled back completely when it throws. Financial operations always go through this.
/// </summary>
public interface IUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken = default);

    /// <summary>Writes pending changes inside the current transaction without committing it.</summary>
    Task FlushAsync(CancellationToken cancellationToken = default);
}

public interface IAccountRepository
{
    Task<Account?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, Account>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Account>> ListAsync(Guid companyId, CancellationToken cancellationToken = default);

    Task AddAsync(Account account, CancellationToken cancellationToken = default);
}

public interface IDetailAccountRepository
{
    Task<IReadOnlyDictionary<Guid, DetailAccount>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    Task AddAsync(DetailAccount detail, CancellationToken cancellationToken = default);
}

public interface IFiscalYearRepository
{
    Task<FiscalYear?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<FiscalYear?> FindByDateAsync(Guid companyId, DateOnly date, CancellationToken cancellationToken = default);

    Task<bool> OverlapsAsync(Guid companyId, DateOnly start, DateOnly end, CancellationToken cancellationToken = default);

    Task AddAsync(FiscalYear fiscalYear, CancellationToken cancellationToken = default);
}

public interface IJournalRepository
{
    Task<JournalEntry?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(JournalEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Debit/credit sums per account and detail account over entries that count in the books
    /// (Posted, Reversed, Locked). All reports are built from this single source of truth.
    /// </summary>
    Task<IReadOnlyList<LedgerTotal>> GetLedgerTotalsAsync(
        Guid companyId,
        Guid fiscalYearId,
        DateOnly? from,
        DateOnly? to,
        Guid? accountId,
        CancellationToken cancellationToken = default);
}

public interface INumberSequenceRepository
{
    /// <summary>Returns the next number; the increment is saved by the surrounding unit of work.</summary>
    Task<long> NextAsync(Guid companyId, Guid fiscalYearId, string key, CancellationToken cancellationToken = default);
}

public interface IAuditLog
{
    Task AppendAsync(AuditRecord record, CancellationToken cancellationToken = default);
}

public sealed record AuditRecord(
    Guid Id,
    DateTimeOffset At,
    string User,
    string Action,
    string EntityType,
    string EntityId,
    string? OldValue,
    string? NewValue);

public sealed record LedgerTotal(Guid AccountId, Guid? DetailAccountId, long DebitMinor, long CreditMinor);
