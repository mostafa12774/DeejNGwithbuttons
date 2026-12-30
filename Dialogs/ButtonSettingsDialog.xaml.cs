using DeejNG.Classes;
using DeejNG.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DeejNG.Dialogs
{
    /// <summary>
    /// Interaction logic for ButtonSettingsDialog.
    /// Allows configuration of physical button mappings.
    /// </summary>
    public partial class ButtonSettingsDialog : Window
    {
        #region Private Fields

        private AppSettings _settings;
        private ObservableCollection<ButtonMappingViewModel> _buttonMappings = new();
        private int _activeEditPageIndex = 0;

        #endregion

        #region Public Constructors

        /// <summary>
        /// Initializes the button settings dialog with current settings.
        /// </summary>
        public ButtonSettingsDialog(AppSettings settings)
        {
            InitializeComponent();

            _settings = settings ?? new AppSettings();

            // Load button configuration after window loads
            this.Loaded += ButtonSettingsDialog_Loaded;
        }

        private void ButtonSettingsDialog_Loaded(object sender, RoutedEventArgs e)
        {
            // Load button configuration after all controls are initialized
            LoadButtonConfiguration();
        }

        #endregion

        #region Private Methods

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try { DragMove(); } catch { }
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            SaveButtonConfiguration();
            DialogResult = true;
            Close();
        }

        #endregion

        #region Button Configuration

        /// <summary>
        /// Loads button configuration from settings and initializes UI.
        /// Buttons are now auto-detected (10000/10001 values), so we show all 8 slots for configuration.
        /// </summary>
        private void LoadButtonConfiguration()
        {
            try
            {
                // Always show 8 button slots (max supported)
                // Users can configure ahead of time; only buttons detected from hardware will activate
                LoadButtonMappingSlots();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] LoadButtonConfiguration: {ex.Message}");
            }
        }

        /// <summary>
        /// Loads 8 button mapping slots for configuration.
        /// Buttons are auto-detected from hardware (10000/10001 protocol).
        /// </summary>
        private void LoadButtonMappingSlots()
        {
            _buttonMappings.Clear();

            const int buttonCount = 4;
            const int pageCount = 2;

            for (int page = 0; page < pageCount; page++)
            {
                for (int buttonIndex = 0; buttonIndex < buttonCount; buttonIndex++)
                {
                    var existingMapping = _settings?.ButtonMappings?.FirstOrDefault(m => m.ButtonIndex == buttonIndex && m.PageIndex == page);

                    var viewModel = new ButtonMappingViewModel
                    {
                        ButtonIndex = buttonIndex,
                        PageIndex = page,
                        Action = existingMapping?.Action ?? ButtonAction.None,
                        TargetChannelIndex = existingMapping?.TargetChannelIndex ?? -1,
                        CustomParameter = existingMapping?.CustomParameter ?? string.Empty,
                        FriendlyName = existingMapping?.FriendlyName ?? string.Empty
                    };

                    if (existingMapping?.Action == ButtonAction.SendKey)
                    {
                        var parts = existingMapping.CustomParameter.Split(new[] { "||" }, StringSplitOptions.None);
                        viewModel.PressKey = parts.Length > 0 ? parts[0].Trim() : string.Empty;
                        viewModel.HoldKey = parts.Length > 1 ? parts[1].Trim() : string.Empty;
                    }

                    _buttonMappings.Add(viewModel);
                }
            }

            if (ButtonMappingsItemsControl != null)
            {
                ButtonMappingsItemsControl.ItemsSource = _buttonMappings;
            }

            RefreshButtonMappingsView();
        }

        private void RefreshButtonMappingsView()
        {
            if (ButtonMappingsItemsControl?.ItemsSource == null)
                return;

            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(ButtonMappingsItemsControl.ItemsSource);
            if (view != null)
            {
                view.Filter = item =>
                {
                    if (item is ButtonMappingViewModel vm)
                    {
                        return vm.PageIndex == _activeEditPageIndex;
                    }
                    return false;
                };
                view.Refresh();
            }
        }

        /// <summary>
        /// Handles button action selection changes to enable/disable channel selector.
        /// </summary>
        private void ButtonAction_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // The binding handles this automatically via NeedsTargetChannel property
        }

        private void PageSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PageSelectorComboBox?.SelectedIndex is int selectedIndex)
            {
                _activeEditPageIndex = selectedIndex;
                RefreshButtonMappingsView();
            }
        }

        /// <summary>
        /// Validates that only numbers can be entered in numeric text boxes.
        /// </summary>
        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }

        /// <summary>
        /// Saves button configuration to settings.
        /// Only saves button mappings that have actions assigned.
        /// Buttons are auto-detected from hardware (10000/10001 protocol).
        /// </summary>
        private void SaveButtonConfiguration()
        {
            _settings.ButtonMappings = new List<ButtonMapping>();

            foreach (var viewModel in _buttonMappings.Where(vm => vm.Action != ButtonAction.None))
            {
                string customParameter = viewModel.Action == ButtonAction.SendKey
                    ? BuildSendKeyParameter(viewModel.PressKey, viewModel.HoldKey)
                    : viewModel.CustomParameter;

                _settings.ButtonMappings.Add(new ButtonMapping
                {
                    ButtonIndex = viewModel.ButtonIndex,
                    PageIndex = viewModel.PageIndex,
                    Action = viewModel.Action,
                    TargetChannelIndex = viewModel.TargetChannelIndex,
                    CustomParameter = customParameter,
                    FriendlyName = string.IsNullOrWhiteSpace(viewModel.FriendlyName)
                        ? $"Button {viewModel.ButtonIndex + 1} Page {viewModel.PageIndex + 1}"
                        : viewModel.FriendlyName
                });
            }
        }

            private static string BuildSendKeyParameter(string pressKey, string holdKey)
            {
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(pressKey)) parts.Add(pressKey.Trim());
                if (!string.IsNullOrWhiteSpace(holdKey)) parts.Add(holdKey.Trim());
                return string.Join("||", parts);
            }

        #endregion

        #region Button Mapping View Model

        /// <summary>
        /// View model for button mapping UI.
        /// </summary>
        public class ButtonMappingViewModel : INotifyPropertyChanged
        {
            private int _buttonIndex;
            private int _pageIndex;
            private ButtonAction _action;
            private int _targetChannelIndex;
            private string _customParameter = string.Empty;
            private string _pressKey = string.Empty;
            private string _holdKey = string.Empty;

            public int ButtonIndex
            {
                get => _buttonIndex;
                set
                {
                    _buttonIndex = value;
                    OnPropertyChanged(nameof(ButtonIndex));
                    OnPropertyChanged(nameof(ButtonIndexDisplay));
                }
            }

            public string ButtonIndexDisplay => $"Button {ButtonIndex + 1}";

            public int PageIndex
            {
                get => _pageIndex;
                set
                {
                    _pageIndex = value;
                    OnPropertyChanged(nameof(PageIndex));
                    OnPropertyChanged(nameof(PageDisplay));
                }
            }

            public string PageDisplay => PageIndex == 1 ? "Page 2" : "Page 1";

            public ButtonAction Action
            {
                get => _action;
                set
                {
                    _action = value;
                    OnPropertyChanged(nameof(Action));
                    OnPropertyChanged(nameof(ActionIndex));
                    OnPropertyChanged(nameof(NeedsTargetChannel));
                    OnPropertyChanged(nameof(NeedsCustomParameter));
                    OnPropertyChanged(nameof(NeedsKeySelection));
                    OnPropertyChanged(nameof(NeedsTextParameter));
                    OnPropertyChanged(nameof(CustomParameterPlaceholder));
                }
            }

            public int ActionIndex
            {
                get => GetActionIndex(_action);
                set
                {
                    _action = GetActionFromIndex(value);
                    OnPropertyChanged(nameof(Action));
                    OnPropertyChanged(nameof(ActionIndex));
                    OnPropertyChanged(nameof(NeedsTargetChannel));
                    OnPropertyChanged(nameof(NeedsCustomParameter));
                    OnPropertyChanged(nameof(NeedsKeySelection));
                    OnPropertyChanged(nameof(NeedsTextParameter));
                    OnPropertyChanged(nameof(CustomParameterPlaceholder));
                }
            }

            private static int GetActionIndex(ButtonAction action) => action switch
            {
                ButtonAction.None => 0,
                ButtonAction.MediaPlayPause => 1,
                ButtonAction.MediaNext => 2,
                ButtonAction.MediaPrevious => 3,
                ButtonAction.MediaStop => 4,
                ButtonAction.MuteChannel => 5,
                ButtonAction.GlobalMute => 6,
                ButtonAction.LaunchApp => 7,
                ButtonAction.SendKey => 8,
                ButtonAction.RunCommand => 9,
                ButtonAction.TypeText => 10,
                _ => 0
            };

            private static ButtonAction GetActionFromIndex(int index) => index switch
            {
                0 => ButtonAction.None,
                1 => ButtonAction.MediaPlayPause,
                2 => ButtonAction.MediaNext,
                3 => ButtonAction.MediaPrevious,
                4 => ButtonAction.MediaStop,
                5 => ButtonAction.MuteChannel,
                6 => ButtonAction.GlobalMute,
                7 => ButtonAction.LaunchApp,
                8 => ButtonAction.SendKey,
                9 => ButtonAction.RunCommand,
                10 => ButtonAction.TypeText,
                _ => ButtonAction.None
            };

            public int TargetChannelIndex
            {
                get => _targetChannelIndex;
                set
                {
                    _targetChannelIndex = value;
                    OnPropertyChanged(nameof(TargetChannelIndex));
                    OnPropertyChanged(nameof(TargetChannelDisplay));
                }
            }

            public string TargetChannelDisplay
            {
                get => _targetChannelIndex >= 0 ? (_targetChannelIndex + 1).ToString() : "";
                set
                {
                    if (int.TryParse(value, out int channelNum) && channelNum > 0)
                    {
                        TargetChannelIndex = channelNum - 1;
                    }
                    else
                    {
                        TargetChannelIndex = -1;
                    }
                }
            }

            public string CustomParameter
            {
                get => _customParameter;
                set
                {
                    _customParameter = value ?? string.Empty;
                    OnPropertyChanged(nameof(CustomParameter));
                }
            }

            private string _friendlyName = string.Empty;
            public string FriendlyName
            {
                get => _friendlyName;
                set
                {
                    _friendlyName = value ?? string.Empty;
                    OnPropertyChanged(nameof(FriendlyName));
                }
            }

            public string PressKey
            {
                get => _pressKey;
                set
                {
                    _pressKey = value ?? string.Empty;
                    OnPropertyChanged(nameof(PressKey));
                    if (_action == ButtonAction.SendKey)
                    {
                        CustomParameter = BuildSendKeyParameter(_pressKey, _holdKey);
                    }
                }
            }

            public string HoldKey
            {
                get => _holdKey;
                set
                {
                    _holdKey = value ?? string.Empty;
                    OnPropertyChanged(nameof(HoldKey));
                    if (_action == ButtonAction.SendKey)
                    {
                        CustomParameter = BuildSendKeyParameter(_pressKey, _holdKey);
                    }
                }
            }

            public string CustomParameterPlaceholder => _action switch
            {
                ButtonAction.LaunchApp => "Path to .exe, .bat, or shortcut",
                ButtonAction.SendKey => "Choose a key to send",
                ButtonAction.RunCommand => "Press command || Hold command (e.g. notepad.exe || cmd /c start chrome.exe)",
                ButtonAction.TypeText => "Text to type (e.g. Hello world)",
                _ => "Optional parameter"
            };

            public bool NeedsTargetChannel => _action == ButtonAction.MuteChannel;

            public bool IsPageSwitcherButton => ButtonIndex == 4;

            public bool ShowForEditing => !IsPageSwitcherButton;

            public bool NeedsCustomParameter => _action == ButtonAction.LaunchApp || _action == ButtonAction.SendKey || _action == ButtonAction.RunCommand || _action == ButtonAction.TypeText;

            public bool NeedsKeySelection => _action == ButtonAction.SendKey;

            public bool NeedsTextParameter => _action == ButtonAction.LaunchApp || _action == ButtonAction.RunCommand || _action == ButtonAction.TypeText;

            public IReadOnlyList<string> AvailableKeyNames { get; } = new[]
            {
                "Enter", "Escape", "Tab", "Space", "Backspace",
                "Up", "Down", "Left", "Right",
                "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "F13", "F14", "F15", "F16", "F17", "F18", "F19", "F20", "F21", "F22", "F23", "F24",
                "LeftCtrl", "RightCtrl", "LeftAlt", "RightAlt", "LeftShift", "RightShift", "LWin", "RWin"
            };

            private static string BuildSendKeyParameter(string pressKey, string holdKey)
            {
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(pressKey)) parts.Add(pressKey.Trim());
                if (!string.IsNullOrWhiteSpace(holdKey)) parts.Add(holdKey.Trim());
                return string.Join("||", parts);
            }

            public event PropertyChangedEventHandler? PropertyChanged;

            protected void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        #endregion
    }
}
