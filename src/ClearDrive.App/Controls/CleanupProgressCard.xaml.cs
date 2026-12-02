using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Controls;

public sealed partial class CleanupProgressCard : UserControl
{
    public static readonly DependencyProperty CurrentFileLineProperty =
        DependencyProperty.Register(nameof(CurrentFileLine), typeof(string), typeof(CleanupProgressCard), new PropertyMetadata("Revalidating files..."));

    public static readonly DependencyProperty ProgressPercentageProperty =
        DependencyProperty.Register(nameof(ProgressPercentage), typeof(double), typeof(CleanupProgressCard), new PropertyMetadata(0d));

    public static readonly DependencyProperty ProcessedSummaryTextProperty =
        DependencyProperty.Register(nameof(ProcessedSummaryText), typeof(string), typeof(CleanupProgressCard), new PropertyMetadata("0 / 0"));

    public static readonly DependencyProperty DeletedCountTextProperty =
        DependencyProperty.Register(nameof(DeletedCountText), typeof(string), typeof(CleanupProgressCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty PendingCountTextProperty =
        DependencyProperty.Register(nameof(PendingCountText), typeof(string), typeof(CleanupProgressCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty SkippedCountTextProperty =
        DependencyProperty.Register(nameof(SkippedCountText), typeof(string), typeof(CleanupProgressCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty FailedCountTextProperty =
        DependencyProperty.Register(nameof(FailedCountText), typeof(string), typeof(CleanupProgressCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty LogicalDeletedBytesTextProperty =
        DependencyProperty.Register(nameof(LogicalDeletedBytesText), typeof(string), typeof(CleanupProgressCard), new PropertyMetadata("0 B"));

    public static readonly DependencyProperty CancelCommandProperty =
        DependencyProperty.Register(nameof(CancelCommand), typeof(ICommand), typeof(CleanupProgressCard), new PropertyMetadata(null));

    public CleanupProgressCard()
    {
        InitializeComponent();
    }

    public string CurrentFileLine
    {
        get => (string)GetValue(CurrentFileLineProperty);
        set => SetValue(CurrentFileLineProperty, value);
    }

    public double ProgressPercentage
    {
        get => (double)GetValue(ProgressPercentageProperty);
        set => SetValue(ProgressPercentageProperty, value);
    }

    public string ProcessedSummaryText
    {
        get => (string)GetValue(ProcessedSummaryTextProperty);
        set => SetValue(ProcessedSummaryTextProperty, value);
    }

    public string DeletedCountText
    {
        get => (string)GetValue(DeletedCountTextProperty);
        set => SetValue(DeletedCountTextProperty, value);
    }

    public string PendingCountText
    {
        get => (string)GetValue(PendingCountTextProperty);
        set => SetValue(PendingCountTextProperty, value);
    }

    public string SkippedCountText
    {
        get => (string)GetValue(SkippedCountTextProperty);
        set => SetValue(SkippedCountTextProperty, value);
    }

    public string FailedCountText
    {
        get => (string)GetValue(FailedCountTextProperty);
        set => SetValue(FailedCountTextProperty, value);
    }

    public string LogicalDeletedBytesText
    {
        get => (string)GetValue(LogicalDeletedBytesTextProperty);
        set => SetValue(LogicalDeletedBytesTextProperty, value);
    }

    public ICommand? CancelCommand
    {
        get => (ICommand?)GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }
}
