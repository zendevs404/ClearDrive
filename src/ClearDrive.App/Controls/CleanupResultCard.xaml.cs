using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Controls;

public sealed partial class CleanupResultCard : UserControl
{
    public static readonly DependencyProperty StatusLabelProperty =
        DependencyProperty.Register(nameof(StatusLabel), typeof(string), typeof(CleanupResultCard), new PropertyMetadata("Cleanup Completed"));

    public static readonly DependencyProperty StatusToneProperty =
        DependencyProperty.Register(nameof(StatusTone), typeof(StatusBadgeTone), typeof(CleanupResultCard), new PropertyMetadata(StatusBadgeTone.Success));

    public static readonly DependencyProperty CompletedTimestampTextProperty =
        DependencyProperty.Register(nameof(CompletedTimestampText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DurationTextProperty =
        DependencyProperty.Register(nameof(DurationText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty FilesProcessedTextProperty =
        DependencyProperty.Register(nameof(FilesProcessedText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty DeletedCountTextProperty =
        DependencyProperty.Register(nameof(DeletedCountText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty PendingRemovalCountTextProperty =
        DependencyProperty.Register(nameof(PendingRemovalCountText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty SkippedCountTextProperty =
        DependencyProperty.Register(nameof(SkippedCountText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty FailedCountTextProperty =
        DependencyProperty.Register(nameof(FailedCountText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty LogicalDeletedBytesTextProperty =
        DependencyProperty.Register(nameof(LogicalDeletedBytesText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata("0 B"));

    public static readonly DependencyProperty PendingRemovalBytesTextProperty =
        DependencyProperty.Register(nameof(PendingRemovalBytesText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata("0 B"));

    public static readonly DependencyProperty ObservedFreeSpaceChangeTextProperty =
        DependencyProperty.Register(nameof(ObservedFreeSpaceChangeText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata("Not measured"));

    public static readonly DependencyProperty WarningsTextProperty =
        DependencyProperty.Register(nameof(WarningsText), typeof(string), typeof(CleanupResultCard), new PropertyMetadata(string.Empty, OnWarningsChanged));

    public static readonly DependencyProperty FileResultsProperty =
        DependencyProperty.Register(nameof(FileResults), typeof(object), typeof(CleanupResultCard), new PropertyMetadata(null));

    public CleanupResultCard()
    {
        InitializeComponent();
    }

    public string StatusLabel { get => (string)GetValue(StatusLabelProperty); set => SetValue(StatusLabelProperty, value); }
    public StatusBadgeTone StatusTone { get => (StatusBadgeTone)GetValue(StatusToneProperty); set => SetValue(StatusToneProperty, value); }
    public string CompletedTimestampText { get => (string)GetValue(CompletedTimestampTextProperty); set => SetValue(CompletedTimestampTextProperty, value); }
    public string DurationText { get => (string)GetValue(DurationTextProperty); set => SetValue(DurationTextProperty, value); }
    public string FilesProcessedText { get => (string)GetValue(FilesProcessedTextProperty); set => SetValue(FilesProcessedTextProperty, value); }
    public string DeletedCountText { get => (string)GetValue(DeletedCountTextProperty); set => SetValue(DeletedCountTextProperty, value); }
    public string PendingRemovalCountText { get => (string)GetValue(PendingRemovalCountTextProperty); set => SetValue(PendingRemovalCountTextProperty, value); }
    public string SkippedCountText { get => (string)GetValue(SkippedCountTextProperty); set => SetValue(SkippedCountTextProperty, value); }
    public string FailedCountText { get => (string)GetValue(FailedCountTextProperty); set => SetValue(FailedCountTextProperty, value); }
    public string LogicalDeletedBytesText { get => (string)GetValue(LogicalDeletedBytesTextProperty); set => SetValue(LogicalDeletedBytesTextProperty, value); }
    public string PendingRemovalBytesText { get => (string)GetValue(PendingRemovalBytesTextProperty); set => SetValue(PendingRemovalBytesTextProperty, value); }
    public string ObservedFreeSpaceChangeText { get => (string)GetValue(ObservedFreeSpaceChangeTextProperty); set => SetValue(ObservedFreeSpaceChangeTextProperty, value); }
    public string WarningsText { get => (string)GetValue(WarningsTextProperty); set => SetValue(WarningsTextProperty, value); }
    public object? FileResults { get => GetValue(FileResultsProperty); set => SetValue(FileResultsProperty, value); }

    public Visibility WarningsVisibility =>
        string.IsNullOrWhiteSpace(WarningsText) ? Visibility.Collapsed : Visibility.Visible;

    private static void OnWarningsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CleanupResultCard card)
        {
            card.Bindings.Update();
        }
    }
}
