namespace AccountingERP.Presentation.Wpf;

/// <summary>What the status window shows. Everything here is read-only.</summary>
public sealed record MainViewModel(
    string WindowTitle,
    string VersionText,
    string DataFolder,
    string DatabaseFile,
    string DatabaseStatus,
    string LogFolder,
    string StatusText);
