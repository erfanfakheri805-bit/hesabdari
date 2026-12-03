using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using AccountingERP.Application.Companies;
using AccountingERP.Infrastructure.Persistence;
using AccountingERP.Presentation.Wpf.Mvvm;
using AccountingERP.Presentation.Wpf.Services;
using AccountingERP.Presentation.Wpf.ViewModels;
using AccountingERP.Shared.Finance;
using Microsoft.Extensions.DependencyInjection;

namespace AccountingERP.Presentation.Wpf;

public sealed record NavItem(string Title, Func<ViewModelBase> Create);

/// <summary>The main window: navigation between the screens of the company the user is working in.</summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly ServiceRunner _runner;
    private readonly IDialogService _dialogs;
    private readonly SettingsStore _settings;
    private PerformanceInfo _performance;
    private ViewModelBase? _currentView;
    private NavItem? _selectedNav;
    private IReadOnlyList<NavItem> _navItems = Array.Empty<NavItem>();
    private bool _isNavigationVisible;
    private string _companyName = string.Empty;
    private string _fiscalYearText = string.Empty;
    private string _statusText = "در حال آماده\u200Cسازی...";

    public MainViewModel(
        ServiceRunner runner,
        IDialogService dialogs,
        SettingsStore settings,
        PerformanceInfo performance,
        string versionText,
        string dataFolder)
    {
        _runner = runner;
        _dialogs = dialogs;
        _settings = settings;
        _performance = performance;
        VersionText = versionText;
        DataFolder = dataFolder;
        OpenSettingsCommand = new RelayCommand(OpenSettings);
    }

    public string VersionText { get; }

    public string DataFolder { get; }

    public ICommand OpenSettingsCommand { get; }

    public string WindowTitle => _companyName.Length == 0 ? "نرم\u200Cافزار حسابداری" : "نرم\u200Cافزار حسابداری — " + _companyName;

    public string CompanyName
    {
        get => _companyName;
        private set
        {
            if (SetProperty(ref _companyName, value))
            {
                OnPropertyChanged(nameof(WindowTitle));
            }
        }
    }

    public string FiscalYearText
    {
        get => _fiscalYearText;
        private set => SetProperty(ref _fiscalYearText, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string PerformanceText => _performance.Describe();

    public bool IsNavigationVisible
    {
        get => _isNavigationVisible;
        private set => SetProperty(ref _isNavigationVisible, value);
    }

    public bool IsLoading => _currentView is null;

    public ViewModelBase? CurrentView
    {
        get => _currentView;
        private set
        {
            if (SetProperty(ref _currentView, value))
            {
                OnPropertyChanged(nameof(IsLoading));
            }
        }
    }

    public IReadOnlyList<NavItem> NavItems
    {
        get => _navItems;
        private set => SetProperty(ref _navItems, value);
    }

    public NavItem? SelectedNav
    {
        get => _selectedNav;
        set
        {
            if (SetProperty(ref _selectedNav, value) && value is not null)
            {
                Navigate(value);
            }
        }
    }

    /// <summary>Decides between the first-run setup and the normal screens.</summary>
    public async Task StartAsync()
    {
        await ExecuteAsync(async () =>
        {
            var context = await _runner.RunAsync(provider => provider.GetRequiredService<CompanyService>().GetCurrentAsync());
            if (context is null)
            {
                ShowSetup();
            }
            else
            {
                EnterCompany(context);
            }
        });

        if (HasError)
        {
            StatusText = "خطا";
        }
    }

    private void ShowSetup()
    {
        IsNavigationVisible = false;
        StatusText = "راه\u200Cاندازی اولیه";
        CurrentView = new SetupViewModel(_runner, EnterCompany);
    }

    private void EnterCompany(CurrentContext context)
    {
        CompanyName = context.CompanyName;
        FiscalYearText = context.FiscalYearTitle + " — " + UiText.Date(context.FiscalYearStart) + " تا " + UiText.Date(context.FiscalYearEnd);
        NavItems = new[]
        {
            new NavItem("سند حسابداری", () => new JournalListViewModel(_runner, _dialogs, context, _performance.Profile)),
            new NavItem("سرفصل حساب\u200Cها", () => new AccountsViewModel(_runner, _dialogs, context)),
            new NavItem("حساب\u200Cهای تفصیلی", () => new DetailsViewModel(_runner, _dialogs, context)),
            new NavItem("گردش حساب", () => new LedgerViewModel(_runner, _dialogs, context, _performance.Profile)),
            new NavItem("تراز آزمایشی", () => new TrialBalanceViewModel(_runner, _dialogs, context)),
            new NavItem("صورت\u200Cهای مالی", () => new StatementsViewModel(_runner, context)),
            new NavItem("پشتیبان\u200Cگیری", () => new BackupViewModel(_runner, _dialogs))
        };
        IsNavigationVisible = true;
        StatusText = "آماده";
        SelectedNav = NavItems[0];
    }

    private void Navigate(NavItem item)
    {
        var view = item.Create();
        CurrentView = view;
        _ = view.LoadAsync();
    }

    private void OpenSettings()
    {
        var dialog = new SettingsViewModel(_settings.Current.DisplayInToman, _settings.Current.Performance);
        if (_dialogs.ShowDialog(dialog) != true)
        {
            return;
        }

        _settings.Current.DisplayInToman = dialog.DisplayInToman;
        _settings.Current.Performance = dialog.SelectedPerformance.Key;
        _settings.Save();
        ApplySettings();
        if (SelectedNav is not null)
        {
            Navigate(SelectedNav);
        }

        _dialogs.ShowMessage(
            "تنظیمات ذخیره شد. نمایش مبالغ و اندازهٔ صفحه\u200Cها همین حالا اعمال شد؛ تغییر حالت نمایش گرافیکی از اجرای بعدی برنامه اعمال می\u200Cشود.",
            "تنظیمات");
    }

    private void ApplySettings()
    {
        UiText.Unit = _settings.Current.DisplayInToman ? CurrencyDisplayUnit.Toman : CurrencyDisplayUnit.Rial;
        _performance = SystemProbe.Detect(_settings.Current.Performance);
        SqliteTuning.Configure(_performance.Profile);
        OnPropertyChanged(nameof(PerformanceText));
    }
}
