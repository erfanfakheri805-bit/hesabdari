namespace AccountingERP.Domain.Common;

/// <summary>
/// Stable machine-readable error codes. Every code must have a Persian message in
/// AccountingERP.Application.Localization.FaMessages (enforced by a unit test).
/// </summary>
public static class ErrorCodes
{
    // Journal entries
    public const string JournalDescriptionRequired = "journal.description_required";
    public const string JournalMinLines = "journal.min_lines";
    public const string JournalUnbalanced = "journal.unbalanced";
    public const string JournalLineAccountRequired = "journal.line.account_required";
    public const string JournalLineNegative = "journal.line.negative";
    public const string JournalLineBothSides = "journal.line.both_sides";
    public const string JournalLineZero = "journal.line.zero";
    public const string JournalLinePrecision = "journal.line.precision";
    public const string JournalLineForeignInvalid = "journal.line.foreign_invalid";
    public const string JournalNotEditable = "journal.not_editable";
    public const string JournalInvalidTransition = "journal.invalid_transition";
    public const string JournalNotFound = "journal.not_found";
    public const string JournalOnlyPostedReversible = "journal.only_posted_reversible";
    public const string JournalLocked = "journal.locked";
    public const string JournalCancelReasonRequired = "journal.cancel_reason_required";
    public const string JournalAmountTooLarge = "journal.amount_too_large";

    // Fiscal years
    public const string FiscalNotFound = "fiscal.not_found";
    public const string FiscalNoYearForDate = "fiscal.no_year_for_date";
    public const string FiscalNotOpen = "fiscal.not_open";
    public const string FiscalDateOutOfRange = "fiscal.date_out_of_range";
    public const string FiscalPeriodLocked = "fiscal.period_locked";
    public const string FiscalInvalidTransition = "fiscal.invalid_transition";
    public const string FiscalPeriodNotFound = "fiscal.period_not_found";
    public const string FiscalStartInvalid = "fiscal.start_invalid";
    public const string FiscalOverlap = "fiscal.overlap";

    // Chart of accounts
    public const string AccountNotFound = "account.not_found";
    public const string AccountInactive = "account.inactive";
    public const string AccountNotPostable = "account.not_postable";
    public const string AccountDetailRequired = "account.detail_required";
    public const string AccountCodeInvalid = "account.code_invalid";
    public const string AccountCodeDuplicate = "account.code_duplicate";
    public const string AccountParentInvalid = "account.parent_invalid";
    public const string AccountTitleRequired = "account.title_required";
    public const string AccountDetailFlagInvalid = "account.detail_flag_invalid";
    public const string DetailNotFound = "detail.not_found";
    public const string DetailInactive = "detail.inactive";
    public const string DetailCodeDuplicate = "detail.code_duplicate";

    // Company and setup
    public const string CompanyNameInvalid = "company.name_invalid";
    public const string CompanyAlreadyExists = "company.already_exists";
    public const string SetupYearInvalid = "setup.year_invalid";

    // Data-entry forms, vouchers and reports
    public const string JournalFormDateInvalid = "journal.form.date_invalid";
    public const string JournalFormAmountInvalid = "journal.form.amount_invalid";
    public const string JournalFormNoLines = "journal.form.no_lines";
    public const string VoucherAmountInvalid = "voucher.amount_invalid";
    public const string ReportAccountRequired = "report.account_required";
    public const string ReportDateInvalid = "report.date_invalid";

    // Backup and restore
    public const string BackupFailed = "backup.failed";
    public const string BackupInvalid = "backup.invalid";
    public const string RestoreFailed = "restore.failed";

    // Common
    public const string ConcurrencyConflict = "common.concurrency_conflict";
    public const string OperationCancelled = "common.cancelled";
    public const string Unexpected = "common.unexpected";
}
