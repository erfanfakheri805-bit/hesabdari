using System.Globalization;
using System.Text.RegularExpressions;
using AccountingERP.Domain.Accounts;
using AccountingERP.Domain.Common;
using AccountingERP.Domain.FiscalYears;
using AccountingERP.Domain.Journals;
using AccountingERP.Shared.Calendar;
using AccountingERP.Shared.Finance;
using AccountingERP.Shared.Persian;

namespace AccountingERP.Application.Localization;

/// <summary>
/// Persian user messages for every <see cref="ErrorCodes"/> value. Templates use {name} placeholders that are
/// filled from <see cref="DomainException.Args"/> according to the runtime type of each value:
/// amounts use the display unit, dates become Jalali, enums use their Persian labels, numbers use Persian digits.
/// "\u200C" is the zero-width non-joiner (نیم‌فاصله).
/// </summary>
public static class FaMessages
{
    private static readonly Regex Placeholder = new(@"\{[A-Za-z]+\}", RegexOptions.CultureInvariant);

    private static readonly IReadOnlyDictionary<string, string> Templates = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // Journal entries
        [ErrorCodes.JournalDescriptionRequired] = "شرح سند الزامی است.",
        [ErrorCodes.JournalMinLines] = "سند حسابداری باید دست\u200Cکم دو ردیف داشته باشد.",
        [ErrorCodes.JournalUnbalanced] = "سند تراز نیست؛ جمع بدهکار ({debit}) با جمع بستانکار ({credit}) برابر نیست.",
        [ErrorCodes.JournalLineAccountRequired] = "برای ردیف {line} حساب انتخاب نشده است.",
        [ErrorCodes.JournalLineNegative] = "مبلغ ردیف {line} نمی\u200Cتواند منفی باشد.",
        [ErrorCodes.JournalLineBothSides] = "ردیف {line} هم بدهکار و هم بستانکار دارد؛ هر ردیف فقط یک طرف می\u200Cتواند مبلغ داشته باشد.",
        [ErrorCodes.JournalLineZero] = "مبلغ بدهکار یا بستانکار ردیف {line} باید بزرگ\u200Cتر از صفر باشد.",
        [ErrorCodes.JournalLinePrecision] = "مبلغ ردیف {line} بیش از {decimals} رقم اعشار دارد که برای ارز پایه مجاز نیست.",
        [ErrorCodes.JournalLineForeignInvalid] = "اطلاعات ارزی ردیف {line} (کد ارز، مبلغ ارزی یا نرخ تبدیل) معتبر نیست یا با مبلغ ریالی هم\u200Cخوانی ندارد.",
        [ErrorCodes.JournalNotEditable] = "سند در وضعیت «{state}» قابل ویرایش نیست. برای اصلاح سند ثبت\u200Cشده از سند معکوس استفاده کنید.",
        [ErrorCodes.JournalInvalidTransition] = "تغییر وضعیت سند از «{from}» به «{to}» مجاز نیست.",
        [ErrorCodes.JournalNotFound] = "سند حسابداری پیدا نشد.",
        [ErrorCodes.JournalOnlyPostedReversible] = "فقط سند ثبت\u200Cشده را می\u200Cتوان معکوس کرد (وضعیت فعلی: «{state}»).",
        [ErrorCodes.JournalLocked] = "سند قفل شده است و قابل تغییر نیست.",
        [ErrorCodes.JournalCancelReasonRequired] = "برای ابطال سند باید دلیل ابطال را وارد کنید.",
        [ErrorCodes.JournalAmountTooLarge] = "مبلغ سند از حد مجاز سامانه بیشتر است.",

        // Fiscal years
        [ErrorCodes.FiscalNotFound] = "سال مالی پیدا نشد.",
        [ErrorCodes.FiscalNoYearForDate] = "برای تاریخ {date} سال مالی تعریف نشده است.",
        [ErrorCodes.FiscalNotOpen] = "سال مالی در وضعیت «{status}» است؛ ثبت سند فقط در سال مالی باز ممکن است.",
        [ErrorCodes.FiscalDateOutOfRange] = "تاریخ {date} خارج از بازهٔ سال مالی است.",
        [ErrorCodes.FiscalPeriodLocked] = "دورهٔ مالی شمارهٔ {period} قفل شده است و ثبت سند در آن ممکن نیست.",
        [ErrorCodes.FiscalInvalidTransition] = "تغییر وضعیت سال مالی از «{from}» به «{to}» مجاز نیست.",
        [ErrorCodes.FiscalPeriodNotFound] = "دورهٔ مالی پیدا نشد.",
        [ErrorCodes.FiscalStartInvalid] = "سال مالی باید از روز اول یک ماه شمسی شروع شود.",
        [ErrorCodes.FiscalOverlap] = "بازهٔ این سال مالی با یک سال مالی دیگر هم\u200Cپوشانی دارد.",

        // Chart of accounts
        [ErrorCodes.AccountNotFound] = "حساب انتخاب\u200Cشده پیدا نشد.",
        [ErrorCodes.AccountInactive] = "حساب «{account}» غیرفعال است.",
        [ErrorCodes.AccountNotPostable] = "حساب «{account}» در سطح معین نیست؛ سند فقط روی حساب معین ثبت می\u200Cشود.",
        [ErrorCodes.AccountDetailRequired] = "برای حساب «{account}» انتخاب حساب تفصیلی الزامی است.",
        [ErrorCodes.AccountCodeInvalid] = "کد حساب باید فقط شامل رقم باشد و حداکثر ۲۰ رقم داشته باشد.",
        [ErrorCodes.AccountCodeDuplicate] = "کد «{code}» قبلاً برای حساب دیگری استفاده شده است.",
        [ErrorCodes.AccountParentInvalid] = "این حساب را نمی\u200Cتوان زیر حساب «{account}» ایجاد کرد؛ ساختار حساب\u200Cها به ترتیب گروه، کل و معین است.",
        [ErrorCodes.AccountTitleRequired] = "عنوان حساب الزامی است.",
        [ErrorCodes.AccountDetailFlagInvalid] = "فقط حساب معین می\u200Cتواند «نیازمند تفصیلی» باشد.",
        [ErrorCodes.DetailNotFound] = "حساب تفصیلی انتخاب\u200Cشده پیدا نشد.",
        [ErrorCodes.DetailInactive] = "حساب تفصیلی «{detail}» غیرفعال است.",
        [ErrorCodes.DetailCodeDuplicate] = "کد تفصیلی «{code}» تکراری است.",

        // Company and setup
        [ErrorCodes.CompanyNameInvalid] = "نام شرکت الزامی است و نباید بیش از ۲۰۰ نویسه باشد.",
        [ErrorCodes.CompanyAlreadyExists] = "در این پایگاه داده قبلاً یک شرکت ثبت شده است.",
        [ErrorCodes.SetupYearInvalid] = "سال مالی باید عددی بین {min} و {max} باشد.",

        // Data-entry forms, vouchers and reports
        [ErrorCodes.JournalFormDateInvalid] = "تاریخ سند معتبر نیست؛ آن را به شکل ۱۴۰۵/۰۹/۰۵ وارد کنید.",
        [ErrorCodes.JournalFormAmountInvalid] = "مبلغ ردیف {line} معتبر نیست؛ فقط عدد وارد کنید.",
        [ErrorCodes.JournalFormNoLines] = "هیچ ردیفی وارد نشده است؛ دست\u200Cکم دو ردیف لازم است.",
        [ErrorCodes.VoucherAmountInvalid] = "مبلغ باید عددی بزرگ\u200Cتر از صفر باشد.",
        [ErrorCodes.ReportAccountRequired] = "برای این گزارش باید یک حساب انتخاب کنید.",
        [ErrorCodes.ReportDateInvalid] = "تاریخ گزارش معتبر نیست؛ آن را به شکل ۱۴۰۵/۰۹/۰۵ وارد کنید.",

        // Backup and restore
        [ErrorCodes.BackupFailed] = "پشتیبان\u200Cگیری انجام نشد؛ فایل پشتیبان ساخته شده سالم نبود.",
        [ErrorCodes.BackupInvalid] = "فایل پشتیبان سالم نیست یا مربوط به این نرم\u200Cافزار نیست.",
        [ErrorCodes.RestoreFailed] = "بازیابی انجام نشد. اطلاعات فعلی دست\u200Cنخورده ماند.",

        // Common
        [ErrorCodes.ConcurrencyConflict] = "این اطلاعات هم\u200Cزمان توسط کاربر دیگری تغییر کرده است. لطفاً صفحه را بازخوانی کرده و دوباره تلاش کنید.",
        [ErrorCodes.OperationCancelled] = "عملیات لغو شد.",
        [ErrorCodes.Unexpected] = "عملیات انجام نشد. مشکل غیرمنتظره\u200Cای رخ داد؛ جزئیات فنی در گزارش خطا ثبت شده است."
    };

    public static IReadOnlyCollection<string> Codes => Templates.Keys.ToList();

    public static bool Has(string code) => Templates.ContainsKey(code);

    /// <summary>Builds the Persian message; unknown codes fall back to the generic message. Unfilled placeholders become "—".</summary>
    public static string Format(
        string code,
        IReadOnlyDictionary<string, object?>? args = null,
        CurrencyDisplayUnit? unit = null)
    {
        var displayUnit = unit ?? CurrencyDisplayUnit.Rial;
        var text = Templates.TryGetValue(code, out var template) ? template : Templates[ErrorCodes.Unexpected];
        if (args is not null)
        {
            foreach (var pair in args)
            {
                text = text.Replace("{" + pair.Key + "}", FormatArg(pair.Value, displayUnit), StringComparison.Ordinal);
            }
        }

        return Placeholder.Replace(text, "—");
    }

    private static string FormatArg(object? value, CurrencyDisplayUnit unit) => value switch
    {
        null => string.Empty,
        DocumentState state => FaLabels.Of(state),
        JournalEntryType type => FaLabels.Of(type),
        AccountLevel level => FaLabels.Of(level),
        FiscalYearStatus status => FaLabels.Of(status),
        FiscalPeriodStatus periodStatus => FaLabels.Of(periodStatus),
        decimal amount => AmountFormatter.Format(amount, unit),
        DateOnly date => FormatDate(date),
        int or long => PersianText.ToPersianDigits(Convert.ToString(value, CultureInfo.InvariantCulture)),
        _ => value.ToString() ?? string.Empty
    };

    private static string FormatDate(DateOnly date) =>
        JalaliDate.TryFromDateOnly(date, out var jalali)
            ? jalali.ToString(persianDigits: true)
            : date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
