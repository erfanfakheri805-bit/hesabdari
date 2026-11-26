using AccountingERP.Application.Abstractions;
using AccountingERP.Application.Accounts;
using AccountingERP.Application.FiscalYears;
using AccountingERP.Application.Journals;
using AccountingERP.Application.Reports;
using AccountingERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AccountingERP.Infrastructure;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the SQLite database and every application service. Services are scoped:
    /// create one scope per use case (one DbContext, one transaction).
    /// </summary>
    public static IServiceCollection AddAccountingPersistence(this IServiceCollection services, string databasePath)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        services.AddDbContext<AccountingDbContext>(options => AccountingDatabase.Configure(options, databasePath));
        services.AddSingleton<IClock, SystemClock>();

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IAccountRepository, EfAccountRepository>();
        services.AddScoped<IDetailAccountRepository, EfDetailAccountRepository>();
        services.AddScoped<IFiscalYearRepository, EfFiscalYearRepository>();
        services.AddScoped<IJournalRepository, EfJournalRepository>();
        services.AddScoped<INumberSequenceRepository, EfNumberSequenceRepository>();
        services.AddScoped<IAuditLog, EfAuditLog>();

        services.AddScoped<ChartOfAccountsService>();
        services.AddScoped<FiscalYearService>();
        services.AddScoped<JournalService>();
        services.AddScoped<TrialBalanceService>();
        return services;
    }
}
