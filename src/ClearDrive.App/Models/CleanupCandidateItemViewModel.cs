using System.Globalization;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClearDrive.App.Models;

/// <summary>
/// Presentation wrapper around a Phase 3 <see cref="CleanupCandidate"/> holding transient UI
/// selection state independently from the immutable Core domain model.
/// </summary>
public sealed partial class CleanupCandidateItemViewModel : ObservableObject
{
    private readonly Action<string, bool>? _selectionChangedCallback;
    private bool _suppressCallback;

    public CleanupCandidateItemViewModel(
        CleanupCandidate candidate,
        string categoryDisplayName,
        bool isSelected,
        Action<string, bool>? selectionChangedCallback = null)
    {
        Candidate = candidate ?? throw new ArgumentNullException(nameof(candidate));
        CategoryDisplayName = string.IsNullOrWhiteSpace(categoryDisplayName)
            ? candidate.Category.ToString()
            : categoryDisplayName;
        _selectionChangedCallback = selectionChangedCallback;

        _suppressCallback = true;
        IsSelected = isSelected;
        _suppressCallback = false;
    }

    public CleanupCandidate Candidate { get; }

    public string CandidateId => Candidate.CandidateId;

    public string FileName => Candidate.FileName;

    public string FullPath => Candidate.FilePath;

    public string DirectoryPath => Candidate.DirectoryPath;

    public string ShortDirectoryPath => ShortenPath(Candidate.DirectoryPath, 54);

    public string FileExtensionLabel =>
        string.IsNullOrWhiteSpace(Candidate.FileExtension)
            ? "file"
            : Candidate.FileExtension.ToLowerInvariant();

    public string DriveId => Candidate.DriveId;

    public string DriveBadge =>
        Candidate.DriveId.Length >= 2 && Candidate.DriveId[1] == ':'
            ? Candidate.DriveId[..2]
            : Candidate.DriveId;

    public CleanupCategory Category => Candidate.Category;

    public string CategoryDisplayName { get; }

    public long SizeBytes => Candidate.SizeBytes;

    public string SizeText => ByteSizeFormatter.Format(Candidate.SizeBytes);

    public DateTimeOffset LastModifiedUtc => Candidate.LastModifiedUtc;

    public string LastModifiedText =>
        Candidate.LastModifiedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public double AgeDays => Candidate.AgeDays;

    public string AgeText
    {
        get
        {
            int wholeDays = (int)Math.Floor(Candidate.AgeDays);
            return wholeDays switch
            {
                0 => "< 1 day",
                1 => "1 day",
                _ => $"{wholeDays:N0} days"
            };
        }
    }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public void UpdateSelectionFromStore(bool isSelected)
    {
        if (IsSelected == isSelected)
        {
            return;
        }

        _suppressCallback = true;
        IsSelected = isSelected;
        _suppressCallback = false;
    }

    partial void OnIsSelectedChanged(bool value)
    {
        if (!_suppressCallback)
        {
            _selectionChangedCallback?.Invoke(CandidateId, value);
        }
    }

    public static string ShortenPath(string? path, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length <= maxLength)
        {
            return path ?? string.Empty;
        }

        int tailLength = Math.Max(16, maxLength - 18);
        return $"{path[..14]}…{path[^tailLength..]}";
    }
}
