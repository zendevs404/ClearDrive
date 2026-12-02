using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Controls;

public sealed partial class CleanupCategoryCard : UserControl
{
    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(CleanupCategoryCard), new PropertyMetadata("\uE8B7"));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(CleanupCategoryCard), new PropertyMetadata(string.Empty, OnTitleChanged));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(CleanupCategoryCard), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SafetyGuidanceProperty =
        DependencyProperty.Register(nameof(SafetyGuidance), typeof(string), typeof(CleanupCategoryCard), new PropertyMetadata(string.Empty, OnDisplayPropertyChanged));

    public static readonly DependencyProperty EstimatedSizeTextProperty =
        DependencyProperty.Register(nameof(EstimatedSizeText), typeof(string), typeof(CleanupCategoryCard), new PropertyMetadata("Not scanned yet"));

    public static readonly DependencyProperty StatusTextProperty =
        DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(CleanupCategoryCard), new PropertyMetadata("Preview Only"));

    public static readonly DependencyProperty StatusToneProperty =
        DependencyProperty.Register(nameof(StatusTone), typeof(StatusBadgeTone), typeof(CleanupCategoryCard), new PropertyMetadata(StatusBadgeTone.Neutral));

    public static readonly DependencyProperty PhaseTagProperty =
        DependencyProperty.Register(nameof(PhaseTag), typeof(string), typeof(CleanupCategoryCard), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ShowSelectionProperty =
        DependencyProperty.Register(nameof(ShowSelection), typeof(bool), typeof(CleanupCategoryCard), new PropertyMetadata(false, OnDisplayPropertyChanged));

    public static readonly DependencyProperty ShowSafetyGuidanceProperty =
        DependencyProperty.Register(nameof(ShowSafetyGuidance), typeof(bool), typeof(CleanupCategoryCard), new PropertyMetadata(false, OnDisplayPropertyChanged));

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(CleanupCategoryCard), new PropertyMetadata(false));

    public CleanupCategoryCard()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateAccessibility();
    }

    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public string SafetyGuidance
    {
        get => (string)GetValue(SafetyGuidanceProperty);
        set => SetValue(SafetyGuidanceProperty, value);
    }

    public string EstimatedSizeText
    {
        get => (string)GetValue(EstimatedSizeTextProperty);
        set => SetValue(EstimatedSizeTextProperty, value);
    }

    public string StatusText
    {
        get => (string)GetValue(StatusTextProperty);
        set => SetValue(StatusTextProperty, value);
    }

    public StatusBadgeTone StatusTone
    {
        get => (StatusBadgeTone)GetValue(StatusToneProperty);
        set => SetValue(StatusToneProperty, value);
    }

    public string PhaseTag
    {
        get => (string)GetValue(PhaseTagProperty);
        set => SetValue(PhaseTagProperty, value);
    }

    public bool ShowSelection
    {
        get => (bool)GetValue(ShowSelectionProperty);
        set => SetValue(ShowSelectionProperty, value);
    }

    public bool ShowSafetyGuidance
    {
        get => (bool)GetValue(ShowSafetyGuidanceProperty);
        set => SetValue(ShowSafetyGuidanceProperty, value);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public Visibility SelectionVisibility => ShowSelection ? Visibility.Visible : Visibility.Collapsed;

    public Visibility SafetyGuidanceVisibility =>
        ShowSafetyGuidance && !string.IsNullOrWhiteSpace(SafetyGuidance)
            ? Visibility.Visible
            : Visibility.Collapsed;

    private static void OnDisplayPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CleanupCategoryCard card)
        {
            card.Bindings.Update();
        }
    }

    private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CleanupCategoryCard card)
        {
            card.UpdateAccessibility();
        }
    }

    private void UpdateAccessibility()
    {
        if (!string.IsNullOrWhiteSpace(Title))
        {
            AutomationProperties.SetName(SelectionCheckBox, $"Select {Title} category");
        }
    }
}
