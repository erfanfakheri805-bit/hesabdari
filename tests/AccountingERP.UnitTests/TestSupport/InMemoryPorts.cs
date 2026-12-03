using System.Runtime.CompilerServices;
using AccountingERP.Application.Abstractions;
using AccountingERP.Domain.Accounts;
using AccountingERP.Domain.Companies;
using AccountingERP.Domain.FiscalYears;
using AccountingERP.Domain.Journals;

namespace AccountingERP.UnitTests.TestSupport;

internal sealed class FakeClock : IClock
{
    public FakeClock(DateTimeOffset now) => UtcNow = now;

    public DateTimeOffset UtcNow { get; set; }
}

/// <summary>Runs the work directly. Real transactional rollback is covered by the SQLite integration tests.</summary>
internal sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken = default) =>
        work(cancellationToken);

    public Task FlushAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

internal sealed class InMemoryData
{
    public List<Company> Companies { get; } = new();

    public Dictionary<Guid, Account> Accounts { get; } = new();

    public Dictionary<Guid, DetailAccount> Details { get; } = new();

    public Dictionary<Guid, FiscalYear> FiscalYears { get; } = new();

    public Dictionary<Guid, JournalEntry> Journals { get; } = new();

    public Dictionary<string, long> Sequences { get; } = new();

    public List<AuditRecord> Audit { get; } = new();
}

internal sealed class InMemoryCompanyRepository : ICompanyRepository
{
    private readonly InMemoryData _data;

    public InMemoryCompanyRepository(InMemoryData data) => _data = data;

    public Task<Company?> GetFirstAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_data.Companies.OrderBy(company => company.CreatedAt).FirstOrDefault());

    public Task<bool> AnyAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_data.Companies.Count > 0);

    public Task AddAsync(Company company, CancellationToken cancellationToken = default)
    {
        _data.Companies.Add(company);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly InMemoryData _data;

    public InMemoryAccountRepository(InMemoryData data) => _data = data;

    public Task<Account?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<Account?>(_data.Accounts.TryGetValue(id, out var account) ? account : null);

    public Task<IReadOnlyDictionary<Guid, Account>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        IReadOnlyDictionary<Guid, Account> result = ids
            .Distinct()
            .Where(id => _data.Accounts.ContainsKey(id))
            .ToDictionary(id => id, id => _data.Accounts[id]);
        return Task.FromResult(result);
    }

    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        Task.FromResult(_data.Accounts.Values.Any(account => account.CompanyId == companyId && account.Code == code));

    public Task<IReadOnlyList<Account>> ListAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Account> list = _data.Accounts.Values
            .Where(account => account.CompanyId == companyId)
            .OrderBy(account => account.Code, StringComparer.Ordinal)
            .ToList();
        return Task.FromResult(list);
    }

    public Task AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        _data.Accounts[account.Id] = account;
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryDetailAccountRepository : IDetailAccountRepository
{
    private readonly InMemoryData _data;

    public InMemoryDetailAccountRepository(InMemoryData data) => _data = data;

    public Task<IReadOnlyDictionary<Guid, DetailAccount>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        IReadOnlyDictionary<Guid, DetailAccount> result = ids
            .Distinct()
            .Where(id => _data.Details.ContainsKey(id))
            .ToDictionary(id => id, id => _data.Details[id]);
        return Task.FromResult(result);
    }

    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        Task.FromResult(_data.Details.Values.Any(detail => detail.CompanyId == companyId && detail.Code == code));

    public Task<IReadOnlyList<DetailAccount>> ListAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<DetailAccount> list = _data.Details.Values
            .Where(detail => detail.CompanyId == companyId)
            .OrderBy(detail => detail.Code, StringComparer.Ordinal)
            .ToList();
        return Task.FromResult(list);
    }

    public Task AddAsync(DetailAccount detail, CancellationToken cancellationToken = default)
    {
        _data.Details[detail.Id] = detail;
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryFiscalYearRepository : IFiscalYearRepository
{
    private readonly InMemoryData _data;

    public InMemoryFiscalYearRepository(InMemoryData data) => _data = data;

    public Task<FiscalYear?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<FiscalYear?>(_data.FiscalYears.TryGetValue(id, out var year) ? year : null);

    public Task<FiscalYear?> FindByDateAsync(Guid companyId, DateOnly date, CancellationToken cancellationToken = default) =>
        Task.FromResult(_data.FiscalYears.Values.FirstOrDefault(year => year.CompanyId == companyId && year.Contains(date)));

    public Task<IReadOnlyList<FiscalYear>> ListByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<FiscalYear> list = _data.FiscalYears.Values
            .Where(year => year.CompanyId == companyId)
            .OrderBy(year => year.StartDate)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<bool> OverlapsAsync(Guid companyId, DateOnly start, DateOnly end, CancellationToken cancellationToken = default) =>
        Task.FromResult(_data.FiscalYears.Values.Any(
            year => year.CompanyId == companyId && year.StartDate <= end && year.EndDate >= start));

    public Task AddAsync(FiscalYear fiscalYear, CancellationToken cancellationToken = default)
    {
        _data.FiscalYears[fiscalYear.Id] = fiscalYear;
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryJournalRepository : IJournalRepository
{
    private readonly InMemoryData _data;

    public InMemoryJournalRepository(InMemoryData data) => _data = data;

    public Task<JournalEntry?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<JournalEntry?>(_data.Journals.TryGetValue(id, out var entry) ? entry : null);

    public Task AddAsync(JournalEntry entry, CancellationToken cancellationToken = default)
    {
        _data.Journals[entry.Id] = entry;
        return Task.CompletedTask;
    }

    public Task<JournalPage> ListSummariesAsync(
        Guid companyId,
        Guid fiscalYearId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var entries = _data.Journals.Values
            .Where(entry => entry.CompanyId == companyId && entry.FiscalYearId == fiscalYearId)
            .ToList();
        IReadOnlyList<JournalSummary> items = entries
            .OrderByDescending(entry => entry.Date)
            .ThenByDescending(entry => entry.CreatedAt)
            .Skip(skip)
            .Take(take)
            .Select(entry => new JournalSummary(
                entry.Id,
                entry.Number,
                entry.Date,
                entry.Type,
                entry.Description,
                entry.Reference,
                entry.State,
                entry.TotalDebitMinor,
                entry.TotalCreditMinor,
                entry.Lines.Count,
                entry.ReversalOfId,
                entry.ReversedById))
            .ToList();
        return Task.FromResult(new JournalPage(items, entries.Count));
    }

    public async IAsyncEnumerable<LedgerLine> StreamLedgerLines(
        Guid companyId,
        Guid fiscalYearId,
        Guid accountId,
        Guid? detailAccountId,
        DateOnly? to,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var rows = _data.Journals.Values
            .Where(entry => entry.CompanyId == companyId && entry.FiscalYearId == fiscalYearId && entry.State.AffectsBooks())
            .Where(entry => !to.HasValue || entry.Date <= to.Value)
            .SelectMany(entry => entry.Lines
                .Where(line => line.AccountId == accountId && (!detailAccountId.HasValue || line.DetailAccountId == detailAccountId))
                .Select(line => new LedgerLine(
                    entry.Id,
                    entry.Number,
                    entry.Date,
                    entry.Description,
                    line.LineNumber,
                    line.Description,
                    line.DetailAccountId,
                    line.DebitMinor,
                    line.CreditMinor)))
            .OrderBy(row => row.Date)
            .ThenBy(row => row.EntryNumber)
            .ThenBy(row => row.LineNumber)
            .ToList();

        foreach (var row in rows)
        {
            yield return row;
        }

        await Task.CompletedTask;
    }

    public Task<IReadOnlyList<LedgerTotal>> GetLedgerTotalsAsync(
        Guid companyId,
        Guid fiscalYearId,
        DateOnly? from,
        DateOnly? to,
        Guid? accountId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<LedgerTotal> totals = _data.Journals.Values
            .Where(entry => entry.CompanyId == companyId && entry.FiscalYearId == fiscalYearId && entry.State.AffectsBooks())
            .Where(entry => !from.HasValue || entry.Date >= from.Value)
            .Where(entry => !to.HasValue || entry.Date <= to.Value)
            .SelectMany(entry => entry.Lines)
            .Where(line => !accountId.HasValue || line.AccountId == accountId.Value)
            .GroupBy(line => new { line.AccountId, line.DetailAccountId })
            .Select(group => new LedgerTotal(
                group.Key.AccountId,
                group.Key.DetailAccountId,
                group.Sum(line => line.DebitMinor),
                group.Sum(line => line.CreditMinor)))
            .ToList();
        return Task.FromResult(totals);
    }
}

internal sealed class InMemoryNumberSequenceRepository : INumberSequenceRepository
{
    private readonly InMemoryData _data;

    public InMemoryNumberSequenceRepository(InMemoryData data) => _data = data;

    public Task<long> NextAsync(Guid companyId, Guid fiscalYearId, string key, CancellationToken cancellationToken = default)
    {
        var sequenceKey = companyId + "|" + fiscalYearId + "|" + key;
        _data.Sequences.TryGetValue(sequenceKey, out var last);
        _data.Sequences[sequenceKey] = last + 1;
        return Task.FromResult(last + 1);
    }
}

internal sealed class InMemoryAuditLog : IAuditLog
{
    private readonly InMemoryData _data;

    public InMemoryAuditLog(InMemoryData data) => _data = data;

    public Task AppendAsync(AuditRecord record, CancellationToken cancellationToken = default)
    {
        _data.Audit.Add(record);
        return Task.CompletedTask;
    }
}
