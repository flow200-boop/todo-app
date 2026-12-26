using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;

namespace TodoApp
{
    public enum TaskFilter
    {
        All,
        Active,
        Done
    }

    public sealed class MainWindow : Window
    {
        private readonly TodoStore _store;
        private readonly List<TodoItem> _items;
        private TaskFilter _currentFilter = TaskFilter.All;
        private string _editingId = null;
        private bool _suppressBlurCommit = false;
        private TextBox _activeEditBox = null;

        private TextBlock _subtitleText;
        private TextBox _newTaskBox;
        private TextBlock _newTaskPlaceholder;
        private Button _addButton;
        private Button _filterAllBtn;
        private Button _filterActiveBtn;
        private Button _filterDoneBtn;
        private Button _clearDoneBtn;
        private StackPanel _taskListPanel;
        private Border _emptyStateCard;
        private TextBlock _emptyStateTitle;
        private TextBlock _emptyStateSubtitle;
        private Ellipse _statusDot;
        private TextBlock _statusText;
        private DispatcherTimer _statusResetTimer;

        private static readonly Brush AccentBrush = Freeze(new SolidColorBrush(Color.FromRgb(37, 99, 235)));
        private static readonly Brush SurfaceBrush = Freeze(new SolidColorBrush(Color.FromRgb(255, 255, 255)));
        private static readonly Brush BgBrush = Freeze(new SolidColorBrush(Color.FromRgb(244, 246, 250)));
        private static readonly Brush BorderSubtleBrush = Freeze(new SolidColorBrush(Color.FromRgb(226, 232, 240)));
        private static readonly Brush BorderHoverBrush = Freeze(new SolidColorBrush(Color.FromRgb(203, 213, 225)));
        private static readonly Brush TextPrimaryBrush = Freeze(new SolidColorBrush(Color.FromRgb(15, 23, 42)));
        private static readonly Brush TextSecondaryBrush = Freeze(new SolidColorBrush(Color.FromRgb(100, 116, 139)));
        private static readonly Brush TextCompletedBrush = Freeze(new SolidColorBrush(Color.FromRgb(148, 163, 184)));
        private static readonly Brush StatusOkBrush = Freeze(new SolidColorBrush(Color.FromRgb(16, 185, 129)));
        private static readonly Brush StatusWarnBrush = Freeze(new SolidColorBrush(Color.FromRgb(217, 119, 6)));
        private static readonly Brush StatusErrBrush = Freeze(new SolidColorBrush(Color.FromRgb(220, 38, 38)));
        private static readonly Brush SegmentBgBrush = Freeze(new SolidColorBrush(Color.FromRgb(233, 238, 245)));
        private static readonly Brush IconMutedBrush = Freeze(new SolidColorBrush(Color.FromRgb(100, 116, 139)));
        private static readonly Brush DangerBrush = Freeze(new SolidColorBrush(Color.FromRgb(220, 38, 38)));
        private static readonly Brush PillBgBrush = Freeze(new SolidColorBrush(Color.FromRgb(239, 246, 255)));
        private static readonly Brush PillBorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(219, 234, 254)));

        private static readonly DropShadowEffect CardShadow = FreezeEffect(new DropShadowEffect
        {
            Color = Color.FromRgb(15, 23, 42),
            BlurRadius = 12,
            ShadowDepth = 2,
            Direction = 270,
            Opacity = 0.045
        });

        private static readonly DropShadowEffect SoftTabShadow = FreezeEffect(new DropShadowEffect
        {
            Color = Color.FromRgb(15, 23, 42),
            BlurRadius = 6,
            ShadowDepth = 1,
            Direction = 270,
            Opacity = 0.08
        });

        public MainWindow(TodoStore store)
        {
            _store = store;
            LoadResult loadResult = _store.Load();
            _items = loadResult.Items ?? new List<TodoItem>();

            Title = "To-Do";
            Width = 540;
            Height = 680;
            MinWidth = 420;
            MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BgBrush;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            TryApplyWindowIcon();
            LoadStyles();
            BuildLayout();

            _statusResetTimer = new DispatcherTimer();
            _statusResetTimer.Interval = TimeSpan.FromSeconds(2.5);
            _statusResetTimer.Tick += delegate
            {
                _statusResetTimer.Stop();
                SetStatus(StatusOkBrush, _store.DisplayPath);
            };

            if (!string.IsNullOrEmpty(loadResult.Warning))
            {
                SetStatus(StatusWarnBrush, loadResult.Warning);
            }
            else
            {
                SetStatus(StatusOkBrush, _store.DisplayPath);
            }

            RefreshView();

            Loaded += delegate
            {
                if (_newTaskBox != null)
                {
                    _newTaskBox.Focus();
                }
            };

            PreviewKeyDown += OnWindowPreviewKeyDown;
        }

        private void TryApplyWindowIcon()
        {
            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    using (System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (ico != null)
                        {
                            BitmapSource src = Imaging.CreateBitmapSourceFromHIcon(
                                ico.Handle,
                                Int32Rect.Empty,
                                BitmapSizeOptions.FromEmptyOptions());
                            src.Freeze();
                            Icon = src;
                        }
                    }
                }
            }
            catch
            {
                // Ignore if icon cannot be extracted.
            }
        }

        private void LoadStyles()
        {
            const string xaml = @"
<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">

    <Style x:Key=""PrimaryButtonStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""#2563EB""/>
        <Setter Property=""Foreground"" Value=""#FFFFFF""/>
        <Setter Property=""FontSize"" Value=""13.5""/>
        <Setter Property=""FontWeight"" Value=""SemiBold""/>
        <Setter Property=""Padding"" Value=""18,0""/>
        <Setter Property=""Height"" Value=""36""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""8"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#1D4ED8""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#1E40AF""/>
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#CBD5E1""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""PillButtonStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""#EFF6FF""/>
        <Setter Property=""Foreground"" Value=""#1D4ED8""/>
        <Setter Property=""BorderBrush"" Value=""#DBEAFE""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""FontSize"" Value=""11.5""/>
        <Setter Property=""FontWeight"" Value=""Medium""/>
        <Setter Property=""Padding"" Value=""10,5""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""99"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#DBEAFE""/>
                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#BFDBFE""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#BFDBFE""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""GhostButtonStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""Foreground"" Value=""#64748B""/>
        <Setter Property=""FontSize"" Value=""12""/>
        <Setter Property=""FontWeight"" Value=""Medium""/>
        <Setter Property=""Padding"" Value=""8,4""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#FEE2E2""/>
                            <Setter Property=""Foreground"" Value=""#DC2626""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#FECACA""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""IconButtonStyle"" TargetType=""Button"">
        <Setter Property=""Width"" Value=""28""/>
        <Setter Property=""Height"" Value=""28""/>
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Focusable"" Value=""False""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" CornerRadius=""6"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#F1F5F9""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#E2E8F0""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""DangerIconButtonStyle"" TargetType=""Button"" BasedOn=""{StaticResource IconButtonStyle}"">
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" CornerRadius=""6"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#FEE2E2""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#FECACA""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""SaveIconButtonStyle"" TargetType=""Button"" BasedOn=""{StaticResource IconButtonStyle}"">
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""#EFF6FF"" CornerRadius=""6"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#DBEAFE""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#BFDBFE""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""RoundCheckBoxStyle"" TargetType=""CheckBox"">
        <Setter Property=""Width"" Value=""22""/>
        <Setter Property=""Height"" Value=""22""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""VerticalAlignment"" Value=""Center""/>
        <Setter Property=""Focusable"" Value=""False""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""CheckBox"">
                    <Grid Width=""22"" Height=""22"" Background=""Transparent"">
                        <Border x:Name=""circle"" Width=""20"" Height=""20"" CornerRadius=""10""
                                Background=""#FFFFFF"" BorderBrush=""#CBD5E1"" BorderThickness=""1.75""
                                HorizontalAlignment=""Center"" VerticalAlignment=""Center"">
                            <Path x:Name=""check""
                                  Data=""M 3.5,8.2 L 6.7,11.3 L 12.6,4.8""
                                  Stroke=""#FFFFFF"" StrokeThickness=""2""
                                  StrokeStartLineCap=""Round"" StrokeEndLineCap=""Round""
                                  StrokeLineJoin=""Round""
                                  Visibility=""Collapsed""
                                  HorizontalAlignment=""Center"" VerticalAlignment=""Center""
                                  Width=""16"" Height=""16"" Stretch=""None""/>
                        </Border>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""circle"" Property=""BorderBrush"" Value=""#2563EB""/>
                            <Setter TargetName=""circle"" Property=""Background"" Value=""#EFF6FF""/>
                        </Trigger>
                        <Trigger Property=""IsChecked"" Value=""True"">
                            <Setter TargetName=""circle"" Property=""Background"" Value=""#2563EB""/>
                            <Setter TargetName=""circle"" Property=""BorderBrush"" Value=""#2563EB""/>
                            <Setter TargetName=""check"" Property=""Visibility"" Value=""Visible""/>
                        </Trigger>
                        <MultiTrigger>
                            <MultiTrigger.Conditions>
                                <Condition Property=""IsChecked"" Value=""True""/>
                                <Condition Property=""IsMouseOver"" Value=""True""/>
                            </MultiTrigger.Conditions>
                            <Setter TargetName=""circle"" Property=""Background"" Value=""#1D4ED8""/>
                            <Setter TargetName=""circle"" Property=""BorderBrush"" Value=""#1D4ED8""/>
                        </MultiTrigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""FilterTabStyle"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""Foreground"" Value=""#64748B""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""FontWeight"" Value=""Medium""/>
        <Setter Property=""Padding"" Value=""12,6""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}""
                            CornerRadius=""7"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter Property=""Foreground"" Value=""#0F172A""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""ScrollBar"">
        <Setter Property=""Width"" Value=""8""/>
        <Setter Property=""MinWidth"" Value=""8""/>
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""ScrollBar"">
                    <Grid Background=""Transparent"" Margin=""2,0,0,0"">
                        <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
                            <Track.Thumb>
                                <Thumb>
                                    <Thumb.Template>
                                        <ControlTemplate TargetType=""Thumb"">
                                            <Border Background=""#CBD5E1"" CornerRadius=""4""/>
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

</ResourceDictionary>";

            ResourceDictionary dict = (ResourceDictionary)XamlReader.Parse(xaml);
            Resources.MergedDictionaries.Add(dict);
        }

        private void BuildLayout()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(24, 22, 24, 16);
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Header
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Add input
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: Filter bar
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 3: List
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 4: Footer

            // --- Header ---
            Grid header = new Grid();
            header.Margin = new Thickness(2, 0, 2, 16);
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel();
            TextBlock titleText = new TextBlock
            {
                Text = "To-Do",
                FontSize = 26,
                FontWeight = FontWeights.Bold,
                Foreground = TextPrimaryBrush
            };
            _subtitleText = new TextBlock
            {
                FontSize = 12.5,
                Foreground = TextSecondaryBrush,
                Margin = new Thickness(0, 2, 0, 0)
            };
            titleStack.Children.Add(titleText);
            titleStack.Children.Add(_subtitleText);
            Grid.SetColumn(titleStack, 0);
            header.Children.Add(titleStack);

            Button openFolderBtn = new Button
            {
                Style = (Style)FindResource("PillButtonStyle"),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Open folder containing " + _store.FilePath
            };
            StackPanel pillContent = new StackPanel { Orientation = Orientation.Horizontal };
            Path folderIcon = new Path
            {
                Data = Geometry.Parse("M 1,3.5 L 5.2,3.5 L 6.6,5 L 12.5,5 L 12.5,11.5 L 1,11.5 Z"),
                Stroke = AccentBrush,
                StrokeThickness = 1.3,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 14,
                Height = 13,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            pillContent.Children.Add(folderIcon);
            pillContent.Children.Add(new TextBlock
            {
                Text = "todos.json",
                VerticalAlignment = VerticalAlignment.Center
            });
            openFolderBtn.Content = pillContent;
            openFolderBtn.Click += delegate { OpenStorageFolder(); };
            Grid.SetColumn(openFolderBtn, 1);
            header.Children.Add(openFolderBtn);

            Grid.SetRow(header, 0);
            root.Children.Add(header);

            // --- Add Task Card ---
            Border addCard = new Border
            {
                Background = SurfaceBrush,
                BorderBrush = BorderSubtleBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 7, 7, 7),
                Margin = new Thickness(0, 0, 0, 14),
                Effect = CardShadow
            };

            Grid addGrid = new Grid();
            addGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid inputOverlay = new Grid();
            inputOverlay.VerticalAlignment = VerticalAlignment.Center;
            inputOverlay.Margin = new Thickness(0, 0, 8, 0);

            _newTaskPlaceholder = new TextBlock
            {
                Text = "What needs to be done?",
                FontSize = 14,
                Foreground = TextCompletedBrush,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 0, 0)
            };

            _newTaskBox = new TextBox
            {
                FontSize = 14,
                Foreground = TextPrimaryBrush,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalContentAlignment = VerticalAlignment.Center,
                CaretBrush = AccentBrush,
                Padding = new Thickness(0, 6, 0, 6)
            };
            _newTaskBox.TextChanged += delegate
            {
                _newTaskPlaceholder.Visibility = string.IsNullOrEmpty(_newTaskBox.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                _addButton.IsEnabled = !string.IsNullOrWhiteSpace(_newTaskBox.Text);
            };
            _newTaskBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    AddTaskFromInput();
                }
            };
            _newTaskBox.GotFocus += delegate
            {
                addCard.BorderBrush = AccentBrush;
            };
            _newTaskBox.LostFocus += delegate
            {
                addCard.BorderBrush = BorderSubtleBrush;
            };

            inputOverlay.Children.Add(_newTaskPlaceholder);
            inputOverlay.Children.Add(_newTaskBox);
            Grid.SetColumn(inputOverlay, 0);
            addGrid.Children.Add(inputOverlay);

            _addButton = new Button
            {
                Content = "Add",
                Style = (Style)FindResource("PrimaryButtonStyle"),
                IsEnabled = false
            };
            _addButton.Click += delegate { AddTaskFromInput(); };
            Grid.SetColumn(_addButton, 1);
            addGrid.Children.Add(_addButton);

            addCard.Child = addGrid;
            Grid.SetRow(addCard, 1);
            root.Children.Add(addCard);

            // --- Filter Bar ---
            Grid filterRow = new Grid();
            filterRow.Margin = new Thickness(0, 0, 0, 12);
            filterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            filterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            filterRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border segmentTrack = new Border
            {
                Background = SegmentBgBrush,
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(3)
            };
            StackPanel segmentStack = new StackPanel { Orientation = Orientation.Horizontal };

            _filterAllBtn = CreateFilterButton("All", TaskFilter.All);
            _filterActiveBtn = CreateFilterButton("Active", TaskFilter.Active);
            _filterDoneBtn = CreateFilterButton("Done", TaskFilter.Done);

            segmentStack.Children.Add(_filterAllBtn);
            segmentStack.Children.Add(_filterActiveBtn);
            segmentStack.Children.Add(_filterDoneBtn);
            segmentTrack.Child = segmentStack;

            Grid.SetColumn(segmentTrack, 0);
            filterRow.Children.Add(segmentTrack);

            _clearDoneBtn = new Button
            {
                Content = "Clear done",
                Style = (Style)FindResource("GhostButtonStyle"),
                VerticalAlignment = VerticalAlignment.Center
            };
            _clearDoneBtn.Click += delegate { ClearCompletedTasks(); };
            Grid.SetColumn(_clearDoneBtn, 2);
            filterRow.Children.Add(_clearDoneBtn);

            Grid.SetRow(filterRow, 2);
            root.Children.Add(filterRow);

            // --- Scrollable Task List ---
            ScrollViewer scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 2, 0)
            };

            Grid listContainer = new Grid();
            _taskListPanel = new StackPanel();
            listContainer.Children.Add(_taskListPanel);

            _emptyStateCard = new Border
            {
                Background = SurfaceBrush,
                BorderBrush = BorderSubtleBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(24, 40, 24, 40),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 4, 0, 0)
            };
            StackPanel emptyStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

            Border emptyBadge = new Border
            {
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(22),
                Background = PillBgBrush,
                BorderBrush = PillBorderBrush,
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };
            emptyBadge.Child = new Path
            {
                Data = Geometry.Parse("M 4,10 L 8,14 L 16,5"),
                Stroke = AccentBrush,
                StrokeThickness = 2.2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 20,
                Height = 20,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _emptyStateTitle = new TextBlock
            {
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimaryBrush,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _emptyStateSubtitle = new TextBlock
            {
                FontSize = 12.5,
                Foreground = TextSecondaryBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 360
            };
            emptyStack.Children.Add(emptyBadge);
            emptyStack.Children.Add(_emptyStateTitle);
            emptyStack.Children.Add(_emptyStateSubtitle);
            _emptyStateCard.Child = emptyStack;
            listContainer.Children.Add(_emptyStateCard);

            scroller.Content = listContainer;
            Grid.SetRow(scroller, 3);
            root.Children.Add(scroller);

            // --- Footer Status Bar ---
            Border footerBorder = new Border
            {
                BorderBrush = BorderSubtleBrush,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 12, 0, 0),
                Padding = new Thickness(2, 10, 2, 0)
            };

            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid statusPanel = new Grid
            {
                VerticalAlignment = VerticalAlignment.Center
            };
            statusPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            statusPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _statusDot = new Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = StatusOkBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1, 7, 0)
            };
            _statusText = new TextBlock
            {
                FontSize = 11.5,
                Foreground = TextSecondaryBrush,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                ToolTip = _store.FilePath
            };
            Grid.SetColumn(_statusDot, 0);
            Grid.SetColumn(_statusText, 1);
            statusPanel.Children.Add(_statusDot);
            statusPanel.Children.Add(_statusText);
            Grid.SetColumn(statusPanel, 0);
            footerGrid.Children.Add(statusPanel);

            TextBlock hintText = new TextBlock
            {
                Text = "Double-click to edit",
                FontSize = 11,
                Foreground = TextCompletedBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            Grid.SetColumn(hintText, 1);
            footerGrid.Children.Add(hintText);

            footerBorder.Child = footerGrid;
            Grid.SetRow(footerBorder, 4);
            root.Children.Add(footerBorder);

            Content = root;
        }

        private Button CreateFilterButton(string label, TaskFilter filter)
        {
            Button btn = new Button
            {
                Content = label,
                Style = (Style)FindResource("FilterTabStyle"),
                MinWidth = 68
            };
            btn.Click += delegate
            {
                if (_editingId != null)
                {
                    CommitCurrentEdit();
                }
                _currentFilter = filter;
                RefreshView();
            };
            return btn;
        }

        private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control &&
                (e.Key == Key.N || e.Key == Key.L))
            {
                e.Handled = true;
                _newTaskBox.Focus();
                _newTaskBox.SelectAll();
            }
        }

        private void AddTaskFromInput()
        {
            string title = (_newTaskBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                return;
            }

            if (_editingId != null)
            {
                CommitCurrentEdit();
            }

            TodoItem item = TodoItem.Create(title);
            _items.Insert(0, item);

            _newTaskBox.Clear();
            if (_currentFilter == TaskFilter.Done)
            {
                _currentFilter = TaskFilter.All;
            }

            PersistChanges("Saved task");
            RefreshView();
            _newTaskBox.Focus();
        }

        private void ToggleTask(TodoItem item, bool completed)
        {
            if (item.Completed == completed)
            {
                return;
            }
            item.SetCompleted(completed);
            PersistChanges(completed ? "Marked done" : "Marked active");
            RefreshView();
        }

        private void BeginEdit(TodoItem item)
        {
            if (_editingId == item.Id)
            {
                return;
            }
            if (_editingId != null)
            {
                CommitCurrentEdit();
            }
            _editingId = item.Id;
            _suppressBlurCommit = false;
            RefreshView();
        }

        private void CommitCurrentEdit()
        {
            if (_editingId == null)
            {
                return;
            }

            string id = _editingId;
            TextBox editBox = _activeEditBox;
            _editingId = null;
            _activeEditBox = null;
            _suppressBlurCommit = false;

            if (editBox != null)
            {
                TodoItem item = FindItemById(id);
                if (item != null)
                {
                    string updated = (editBox.Text ?? string.Empty).Trim();
                    if (!string.IsNullOrEmpty(updated) && !string.Equals(updated, item.Title, StringComparison.Ordinal))
                    {
                        item.Title = updated;
                        item.Touch();
                        PersistChanges("Saved edit");
                    }
                }
            }

            RefreshView();
        }

        private void CancelEdit()
        {
            _suppressBlurCommit = true;
            _editingId = null;
            _activeEditBox = null;
            RefreshView();
            _suppressBlurCommit = false;
        }

        private void DeleteTask(TodoItem item)
        {
            if (_editingId == item.Id)
            {
                _editingId = null;
                _activeEditBox = null;
            }
            _items.Remove(item);
            PersistChanges("Deleted task");
            RefreshView();
        }

        private void ClearCompletedTasks()
        {
            int removed = _items.RemoveAll(delegate(TodoItem t) { return t.Completed; });
            if (removed > 0)
            {
                PersistChanges(removed == 1 ? "Cleared 1 done task" : string.Format("Cleared {0} done tasks", removed));
                RefreshView();
            }
        }

        private TodoItem FindItemById(string id)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (string.Equals(_items[i].Id, id, StringComparison.Ordinal))
                {
                    return _items[i];
                }
            }
            return null;
        }

        private void PersistChanges(string actionLabel)
        {
            try
            {
                _store.Save(_items);
                string time = DateTime.Now.ToString("HH:mm:ss");
                SetStatus(StatusOkBrush, string.Format("{0} at {1} · todos.json", actionLabel, time));
                _statusResetTimer.Stop();
                _statusResetTimer.Start();
            }
            catch (Exception ex)
            {
                _statusResetTimer.Stop();
                SetStatus(StatusErrBrush, "Save failed: " + ex.Message);
            }
        }

        private void SetStatus(Brush dotBrush, string message)
        {
            _statusDot.Fill = dotBrush;
            _statusText.Text = message;
            _statusText.Foreground = dotBrush == StatusErrBrush
                ? StatusErrBrush
                : (dotBrush == StatusWarnBrush ? StatusWarnBrush : TextSecondaryBrush);
        }

        private void RefreshView()
        {
            int totalCount = _items.Count;
            int doneCount = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Completed)
                {
                    doneCount++;
                }
            }
            int activeCount = totalCount - doneCount;

            if (totalCount == 0)
            {
                _subtitleText.Text = "No tasks yet";
            }
            else if (activeCount == 0)
            {
                _subtitleText.Text = string.Format("All caught up · {0} done", doneCount);
            }
            else
            {
                _subtitleText.Text = string.Format("{0} active · {1} done", activeCount, doneCount);
            }

            UpdateFilterTab(_filterAllBtn, string.Format("All ({0})", totalCount), _currentFilter == TaskFilter.All);
            UpdateFilterTab(_filterActiveBtn, string.Format("Active ({0})", activeCount), _currentFilter == TaskFilter.Active);
            UpdateFilterTab(_filterDoneBtn, string.Format("Done ({0})", doneCount), _currentFilter == TaskFilter.Done);

            _clearDoneBtn.Visibility = doneCount > 0 ? Visibility.Visible : Visibility.Collapsed;

            List<TodoItem> visible = new List<TodoItem>();
            for (int i = 0; i < _items.Count; i++)
            {
                TodoItem item = _items[i];
                if (_currentFilter == TaskFilter.Active && item.Completed)
                {
                    continue;
                }
                if (_currentFilter == TaskFilter.Done && !item.Completed)
                {
                    continue;
                }
                visible.Add(item);
            }

            _taskListPanel.Children.Clear();
            _activeEditBox = null;

            if (visible.Count == 0)
            {
                _emptyStateCard.Visibility = Visibility.Visible;
                if (_currentFilter == TaskFilter.All)
                {
                    _emptyStateTitle.Text = "Your list is empty";
                    _emptyStateSubtitle.Text = "Add a task above. Everything saves straight to\n" + _store.DisplayPath;
                }
                else if (_currentFilter == TaskFilter.Active)
                {
                    _emptyStateTitle.Text = totalCount == 0 ? "No active tasks" : "All caught up!";
                    _emptyStateSubtitle.Text = totalCount == 0
                        ? "Add a task above to get started."
                        : "Every task is completed. Switch to Done to review them.";
                }
                else
                {
                    _emptyStateTitle.Text = "No completed tasks yet";
                    _emptyStateSubtitle.Text = "Check off a task and it will appear here.";
                }
                return;
            }

            _emptyStateCard.Visibility = Visibility.Collapsed;
            for (int i = 0; i < visible.Count; i++)
            {
                _taskListPanel.Children.Add(BuildTaskCard(visible[i]));
            }
        }

        private void UpdateFilterTab(Button btn, string label, bool selected)
        {
            btn.Content = label;
            if (selected)
            {
                btn.Background = SurfaceBrush;
                btn.Foreground = TextPrimaryBrush;
                btn.FontWeight = FontWeights.SemiBold;
                btn.Effect = SoftTabShadow;
            }
            else
            {
                btn.Background = Brushes.Transparent;
                btn.Foreground = TextSecondaryBrush;
                btn.FontWeight = FontWeights.Medium;
                btn.Effect = null;
            }
        }

        private UIElement BuildTaskCard(TodoItem item)
        {
            bool isEditing = string.Equals(_editingId, item.Id, StringComparison.Ordinal);

            Border card = new Border
            {
                Background = SurfaceBrush,
                BorderBrush = isEditing ? AccentBrush : BorderSubtleBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 10, 10),
                Margin = new Thickness(0, 0, 0, 8),
                Effect = CardShadow
            };

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            CheckBox cb = new CheckBox
            {
                Style = (Style)FindResource("RoundCheckBoxStyle"),
                IsChecked = item.Completed,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                ToolTip = item.Completed ? "Mark active" : "Mark done"
            };
            cb.Click += delegate
            {
                ToggleTask(item, cb.IsChecked == true);
            };
            Grid.SetColumn(cb, 0);
            row.Children.Add(cb);

            if (isEditing)
            {
                TextBox editBox = new TextBox
                {
                    Text = item.Title,
                    FontSize = 14,
                    Foreground = TextPrimaryBrush,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    CaretBrush = AccentBrush,
                    VerticalContentAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(0, 2, 0, 2),
                    Margin = new Thickness(0, 0, 8, 0),
                    TextWrapping = TextWrapping.Wrap,
                    AcceptsReturn = false
                };
                _activeEditBox = editBox;

                editBox.KeyDown += delegate(object sender, KeyEventArgs e)
                {
                    if (e.Key == Key.Enter)
                    {
                        e.Handled = true;
                        CommitCurrentEdit();
                    }
                    else if (e.Key == Key.Escape)
                    {
                        e.Handled = true;
                        CancelEdit();
                    }
                };
                editBox.LostFocus += delegate
                {
                    if (!_suppressBlurCommit && _editingId == item.Id)
                    {
                        CommitCurrentEdit();
                    }
                };
                editBox.Loaded += delegate
                {
                    editBox.Focus();
                    editBox.SelectionStart = editBox.Text.Length;
                };

                Grid.SetColumn(editBox, 1);
                row.Children.Add(editBox);

                StackPanel editActions = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };

                Button saveBtn = new Button
                {
                    Style = (Style)FindResource("SaveIconButtonStyle"),
                    ToolTip = "Save (Enter)",
                    Margin = new Thickness(0, 0, 4, 0)
                };
                saveBtn.Content = new Path
                {
                    Data = Geometry.Parse("M 2.5,7.2 L 5.8,10.5 L 11.5,3.8"),
                    Stroke = AccentBrush,
                    StrokeThickness = 1.9,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round,
                    Width = 14,
                    Height = 14,
                    Stretch = Stretch.Uniform
                };
                saveBtn.PreviewMouseLeftButtonDown += delegate
                {
                    _suppressBlurCommit = true;
                };
                saveBtn.Click += delegate
                {
                    CommitCurrentEdit();
                };

                Button cancelBtn = new Button
                {
                    Style = (Style)FindResource("IconButtonStyle"),
                    ToolTip = "Cancel (Esc)"
                };
                cancelBtn.Content = new Path
                {
                    Data = Geometry.Parse("M 3,3 L 11,11 M 11,3 L 3,11"),
                    Stroke = IconMutedBrush,
                    StrokeThickness = 1.8,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Width = 11,
                    Height = 11,
                    Stretch = Stretch.Uniform
                };
                cancelBtn.PreviewMouseLeftButtonDown += delegate
                {
                    _suppressBlurCommit = true;
                };
                cancelBtn.Click += delegate
                {
                    CancelEdit();
                };

                editActions.Children.Add(saveBtn);
                editActions.Children.Add(cancelBtn);
                Grid.SetColumn(editActions, 2);
                row.Children.Add(editActions);
            }
            else
            {
                TextBlock titleBlock = new TextBlock
                {
                    Text = item.Title,
                    FontSize = 14,
                    Foreground = item.Completed ? TextCompletedBrush : TextPrimaryBrush,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.IBeam,
                    ToolTip = FormatTimestampTooltip(item)
                };
                if (item.Completed)
                {
                    titleBlock.TextDecorations = TextDecorations.Strikethrough;
                }
                titleBlock.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
                {
                    if (e.ClickCount == 2)
                    {
                        e.Handled = true;
                        BeginEdit(item);
                    }
                };
                Grid.SetColumn(titleBlock, 1);
                row.Children.Add(titleBlock);

                StackPanel actions = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center,
                    Opacity = 0.65
                };

                Button editBtn = new Button
                {
                    Style = (Style)FindResource("IconButtonStyle"),
                    ToolTip = "Edit task",
                    Margin = new Thickness(0, 0, 2, 0)
                };
                editBtn.Content = new Path
                {
                    Data = Geometry.Parse("M 10.6,2.1 L 12.9,4.4 L 4.8,12.5 L 1.8,13.2 L 2.5,10.2 Z"),
                    Stroke = IconMutedBrush,
                    StrokeThickness = 1.4,
                    StrokeLineJoin = PenLineJoin.Round,
                    Width = 13,
                    Height = 13,
                    Stretch = Stretch.Uniform
                };
                editBtn.Click += delegate { BeginEdit(item); };

                Path deleteIcon = new Path
                {
                    Data = Geometry.Parse("M 2.5,4 L 12.5,4 M 5,4 L 5,2.5 L 10,2.5 L 10,4 M 3.8,4 L 4.4,13 L 10.6,13 L 11.2,4"),
                    Stroke = IconMutedBrush,
                    StrokeThickness = 1.4,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round,
                    Width = 13,
                    Height = 13,
                    Stretch = Stretch.Uniform
                };

                Button deleteBtn = new Button
                {
                    Style = (Style)FindResource("DangerIconButtonStyle"),
                    ToolTip = "Delete task",
                    Content = deleteIcon
                };
                deleteBtn.MouseEnter += delegate { deleteIcon.Stroke = DangerBrush; };
                deleteBtn.MouseLeave += delegate { deleteIcon.Stroke = IconMutedBrush; };
                deleteBtn.Click += delegate { DeleteTask(item); };

                actions.Children.Add(editBtn);
                actions.Children.Add(deleteBtn);
                Grid.SetColumn(actions, 2);
                row.Children.Add(actions);

                card.MouseEnter += delegate
                {
                    card.BorderBrush = BorderHoverBrush;
                    actions.Opacity = 1.0;
                };
                card.MouseLeave += delegate
                {
                    card.BorderBrush = BorderSubtleBrush;
                    actions.Opacity = 0.65;
                };
            }

            card.Child = row;
            return card;
        }

        private void OpenStorageFolder()
        {
            try
            {
                if (!Directory.Exists(_store.DirectoryPath))
                {
                    Directory.CreateDirectory(_store.DirectoryPath);
                }
                if (File.Exists(_store.FilePath))
                {
                    Process.Start("explorer.exe", "/select,\"" + _store.FilePath + "\"");
                }
                else
                {
                    Process.Start("explorer.exe", "\"" + _store.DirectoryPath + "\"");
                }
            }
            catch (Exception ex)
            {
                SetStatus(StatusErrBrush, "Could not open folder: " + ex.Message);
            }
        }

        private static string FormatTimestampTooltip(TodoItem item)
        {
            string created = FormatFriendlyTimestamp(item.CreatedAt);
            string tip = "Created: " + created;
            if (item.Completed && !string.IsNullOrEmpty(item.CompletedAt))
            {
                tip += "\nCompleted: " + FormatFriendlyTimestamp(item.CompletedAt);
            }
            tip += "\nDouble-click to edit";
            return tip;
        }

        private static string FormatFriendlyTimestamp(string iso)
        {
            if (string.IsNullOrEmpty(iso))
            {
                return "Unknown";
            }
            DateTimeOffset dto;
            if (DateTimeOffset.TryParse(iso, out dto))
            {
                return dto.ToLocalTime().ToString("MMM d, yyyy · HH:mm");
            }
            return iso;
        }

        private static Brush Freeze(SolidColorBrush brush)
        {
            brush.Freeze();
            return brush;
        }

        private static DropShadowEffect FreezeEffect(DropShadowEffect effect)
        {
            effect.Freeze();
            return effect;
        }
    }
}
