using ScreenChecker.DebugTools;
using MvvmHelpers;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using ScreenChecker.Commands;
using ScreenChecker.Interfaces;
using ScreenChecker.Models;
using static ScreenChecker.Resources.Resources;

namespace ScreenChecker.ViewModels.SettingsPage
    {
    // ViewModel для страницы настроек приложения
    public class SettingsViewModel : BaseViewModel, IDisposable
        {
        private readonly ISettingsService _settingsService;
        private readonly ILocalizationService _localizationService;
        private readonly IColorMeasurementService _colorMeasurementService;
        private readonly IDialogService _dialogService;
        private readonly IThemeService? _themeService;
        private readonly IAnalyzerRegistryService? _analyzerRegistry;
        private string _colorAnalyzerChannel;

        public string ColorAnalyzerChannel
            {
            get => _colorAnalyzerChannel;
            set
                {
                if (value.Length<3)
                    {
                    SetProperty(ref _colorAnalyzerChannel, value);
                    }
                }
            }

        /// <summary>
        /// Gets whether the channel can be changed: it is a property of the probe, so it is edited only while the analyzer is connected
        /// (the registry of the analyzers is the only place that stores it).
        /// </summary>
        public bool IsChannelEditable => _colorMeasurementService.IsDeviceConnected;

        private MeasurementSpeed _measurementSpeed;
        public MeasurementSpeed MeasurementSpeed
            {
            get => _measurementSpeed;
            set => SetProperty(ref _measurementSpeed, value);
            }
        public IReadOnlyList<MeasurementSpeed> AvailableMeasurementSpeeds { get; } = Enum.GetValues<MeasurementSpeed>();

        public class SyncModeOption
            {
            public SyncMode Mode { get; set; }
            public string Name { get; set; }
            }
        private IReadOnlyList<SyncModeOption> _availableSyncModes = [];
        public IReadOnlyList<SyncModeOption> AvailableSyncModes
            {
            get => _availableSyncModes;
            private set => SetProperty(ref _availableSyncModes, value);
            }
        private SyncMode _syncMode;
        public SyncMode SyncMode
            {
            get => _syncMode;
            set
                {
                if (SetProperty(ref _syncMode, value))
                    {
                    OnPropertyChanged(nameof(SelectedSyncMode));
                    OnPropertyChanged(nameof(IsSyncFrequencyVisible));
                    OnPropertyChanged(nameof(IsIntegrationTimeVisible));
                    }
                }
            }

        /// <summary>
        /// Selection binding for the sync mode list; the null the list pushes while its items are replaced is ignored.
        /// </summary>
        public SyncMode? SelectedSyncMode
            {
            get => SyncMode;
            set
                {
                if (value.HasValue) SyncMode = value.Value;
                }
            }
        public bool IsSyncFrequencyVisible => SyncMode == SyncMode.Internal;
        public bool IsIntegrationTimeVisible => SyncMode == SyncMode.Manual;
        private string _syncFrequency = FormatValue(AnalyzerCapabilities.DefaultFrequency);
        public string SyncFrequency
            {
            get => _syncFrequency;
            set
                {
                if (value.Length < 8)
                    {
                    SetProperty(ref _syncFrequency, value);
                    }
                }
            }
        private string _integrationTime = FormatValue(AnalyzerCapabilities.DefaultIntegrationTime);
        public string IntegrationTime
            {
            get => _integrationTime;
            set
                {
                if (value.Length < 8)
                    {
                    SetProperty(ref _integrationTime, value);
                    }
                }
            }
        public string SyncFrequencyHint => FormatRange(AnalyzerCapabilities.GetFrequencyRange(_colorMeasurementService.Model), UnitHz);
        public string IntegrationTimeHint => FormatRange(AnalyzerCapabilities.GetIntegrationTimeRange(), UnitMs);
        private string _languageCultureCode;
        public string LanguageCultureCode
            {
            get => _languageCultureCode;
            set => SetProperty(ref _languageCultureCode, value);
            }
        /// <summary>
        /// A theme mode offered in the Settings list.
        /// </summary>
        public class ThemeOption : BaseViewModel
            {
            private readonly string _resourceKey;

            public ThemeOption(ThemeMode mode, string resourceKey)
                {
                Mode = mode;
                _resourceKey = resourceKey;
                }

            public ThemeMode Mode { get; }

            /// <summary>
            /// Gets the name in the language of the interface.
            /// </summary>
            public string DisplayName => Resources.Resources.ResourceManager.GetString(_resourceKey) ?? _resourceKey;

            /// <summary>
            /// Raises the change of the name after the language of the interface changed.
            /// </summary>
            public void Refresh() => OnPropertyChanged(nameof(DisplayName));
            }

        /// <summary>
        /// Gets the theme modes the operator can choose from; the names follow the language of the interface.
        /// </summary>
        public IReadOnlyList<ThemeOption> AvailableThemes { get; } =
            [
            new ThemeOption(ThemeMode.Dark, "ThemeDark"),
            new ThemeOption(ThemeMode.Light, "ThemeLight"),
            new ThemeOption(ThemeMode.System, "ThemeSystem")
            ];

        private ThemeOption _selectedTheme;

        /// <summary>
        /// Gets or sets the chosen theme mode. A choice is applied and stored at once, like the language; Save and Reset do not touch it.
        /// </summary>
        public ThemeOption SelectedTheme
            {
            get => _selectedTheme;
            set
                {
                if (value != null && SetProperty(ref _selectedTheme, value))
                    _themeService?.SetMode(value.Mode);
                }
            }

        /// <summary>
        /// An interface size offered in the Settings list.
        /// </summary>
        public class InterfaceScaleOption : BaseViewModel
            {
            /// <summary>
            /// Initializes the option.
            /// </summary>
            /// <param name="scale">How much larger than the system makes it the interface is drawn; null follows the system.</param>
            public InterfaceScaleOption(double? scale) => Scale = scale;

            /// <summary>Gets the scale (1.25 is 125%); null follows the system.</summary>
            public double? Scale { get; }

            /// <summary>Gets the scale the layout is drawn with: 1 for the option that follows the system.</summary>
            public double Factor => Scale ?? 1;

            /// <summary>
            /// Gets the name in the language of the interface.
            /// </summary>
            public string DisplayName => Scale is double scale
                ? string.Format(CultureInfo.CurrentCulture, "{0:P0}", scale)
                : Resources.Resources.ResourceManager.GetString("InterfaceSizeSystem") ?? "As in system";

            /// <summary>
            /// Raises the change of the name after the language of the interface changed.
            /// </summary>
            public void Refresh() => OnPropertyChanged(nameof(DisplayName));
            }

        /// <summary>
        /// Gets the interface sizes the operator can choose from: the one that follows the system first, then the larger ones.
        /// </summary>
        public static IReadOnlyList<InterfaceScaleOption> AvailableInterfaceScales { get; } =
            [
            new InterfaceScaleOption(null),
            new InterfaceScaleOption(1.25),
            new InterfaceScaleOption(1.5),
            new InterfaceScaleOption(1.75),
            new InterfaceScaleOption(2.0)
            ];

        private InterfaceScaleOption _selectedInterfaceScale = AvailableInterfaceScales[0];

        /// <summary>
        /// Gets or sets the chosen interface size. A choice is applied and stored at once, like the language and the theme; Save and
        /// Reset do not touch it.
        /// </summary>
        public InterfaceScaleOption SelectedInterfaceScale
            {
            get => _selectedInterfaceScale;
            set
                {
                if (value != null && SetProperty(ref _selectedInterfaceScale, value))
                    {
                    UiMetrics.UiScale = value.Factor;
                    _settingsService.UpdateInterfaceScale(value.Scale);
                    }
                }
            }

        /// <summary>
        /// Gets whether the screen is too small for the chosen interface size, so the interface is shrunk to fit instead of growing.
        /// </summary>
        public bool IsInterfaceSizeLimited => UiMetrics.IsScaleLimited;

        private void UiMetrics_ScaleLimitChanged() => OnPropertyChanged(nameof(IsInterfaceSizeLimited));

        public class LanguageOption
            {
            public string DisplayName { get; set; }
            public string CultureCode { get; set; }
            }
        public ObservableCollection<LanguageOption> AvailableLanguages { get; } = [];
        private LanguageOption _selectedLanguage;
        public LanguageOption SelectedLanguage
            {
            get => _selectedLanguage;
            set
                {
                if (SetProperty(ref _selectedLanguage, value))
                    {
                    if (_selectedLanguage != null)
                        {
                        LanguageCultureCode = _selectedLanguage.CultureCode;
                        try
                            {
                            _localizationService.SetLanguage(LanguageCultureCode);
                            }
                        catch (Exception ex)
                            {
                            DebugTrace.Write("error", $"SettingsViewModel Ошибка при смене языка: {ex.Message}");
                            }
                        finally
                            {
                            SaveLanguageToSettings();
                            }
                        }
                    else
                        {
                        LanguageCultureCode = "";
                        }
                    }
                }
            }
        /// <summary>
        /// Gets the signal the Save button breathes on (green: saved, red: a value was rejected or saving failed).
        /// </summary>
        public ActionFeedbackSignal SaveFeedback { get; } = new();

        /// <summary>
        /// Gets the signal the Reset to default button breathes on.
        /// </summary>
        public ActionFeedbackSignal ResetFeedback { get; } = new();

        private bool _validationFailed;

        public ICommand SaveSettingsCommand { get; }
        public ICommand ResetToDefaultCommand { get; }

        // Конструктор: инициализация сервисов, команд, языков и загрузка настроек
        public SettingsViewModel(ISettingsService settingsService, IDialogService dialogService, IColorMeasurementService colorMeasurementService, ILocalizationService localizationService, IThemeService? themeService = null, IAnalyzerRegistryService? analyzerRegistry = null) : base()
            {
            _analyzerRegistry = analyzerRegistry;
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _colorMeasurementService = colorMeasurementService ?? throw new ArgumentNullException(nameof(colorMeasurementService));
            _localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _themeService = themeService;
            PopulateAvailableLanguages();
            SaveSettingsCommand = new RelayCommand(ExecuteSaveSettings, CanExecuteSaveSettings);
            ResetToDefaultCommand = new RelayCommand(ExecuteResetToDefault);
            LoadSettings();
            _localizationService.LanguageChanged += LocalizationService_LanguageChanged;
            UiMetrics.ScaleLimitChanged += UiMetrics_ScaleLimitChanged;
            _colorMeasurementService.CurrentChannelChanged += ColorMeasurementService_CurrentChannelChanged;
            _colorMeasurementService.ConnectionStatusChanged += ColorMeasurementService_ConnectionStatusChanged;
            }

        // Заполняет коллекцию доступных языков
        private void PopulateAvailableLanguages()
            {
            AvailableLanguages.Add(new() { DisplayName = English, CultureCode = "" });
            AvailableLanguages.Add(new() { DisplayName = Chinese, CultureCode = "zh-Hans" });
            AvailableLanguages.Add(new() { DisplayName = Russian, CultureCode = "ru" });
            }

        // Обновляет отображаемые названия языков при смене языка
        private void LocalizationService_LanguageChanged(object sender, EventArgs e)
            {
            DebugTrace.Write("app", "SettingsViewModel: Получено событие LanguageChanged.");
            foreach (var option in AvailableThemes) option.Refresh();
            foreach (var option in AvailableInterfaceScales) option.Refresh();
            OnPropertyChanged(nameof(SyncFrequencyHint));
            OnPropertyChanged(nameof(IntegrationTimeHint));
            }

        private void ColorMeasurementService_CurrentChannelChanged(object sender, int e)
            {
            ColorAnalyzerChannel = _colorMeasurementService.CurrentChannel.ToString();
            }

        private void ColorMeasurementService_ConnectionStatusChanged(object sender, bool e)
            {
            OnPropertyChanged(nameof(IsChannelEditable));
            RefreshSyncOptions();
            }

        // Ограничивает список режимов синхронизации возможностями подключённого прибора
        private void RefreshSyncOptions()
            {
            var modes = AnalyzerCapabilities.GetSyncModes(_colorMeasurementService.Model);
            if (!AvailableSyncModes.Select(option => option.Mode).SequenceEqual(modes))
                {
                AvailableSyncModes = modes.Select(mode => new SyncModeOption { Mode = mode, Name = mode.ToDisplayName() }).ToList();
                }
            if (modes.All(mode => mode != SyncMode))
                {
                SyncMode = SyncMode.Universal;
                }
            OnPropertyChanged(nameof(SelectedSyncMode));
            OnPropertyChanged(nameof(SyncFrequencyHint));
            OnPropertyChanged(nameof(IntegrationTimeHint));
            }

        // Загружает настройки в ViewModel
        private void LoadSettings()
            {
            try
                {
                AppSettings currentSettings = _settingsService.LoadSettings();
                _languageCultureCode = currentSettings.LanguageCultureCode;
                _selectedTheme = AvailableThemes.First(option => option.Mode == currentSettings.Theme);
                OnPropertyChanged(nameof(SelectedTheme));
                _selectedInterfaceScale = AvailableInterfaceScales.FirstOrDefault(option => option.Factor == currentSettings.EffectiveInterfaceScale) ?? AvailableInterfaceScales[0];
                OnPropertyChanged(nameof(SelectedInterfaceScale));
                SelectedLanguage = AvailableLanguages.FirstOrDefault(lang => lang.CultureCode == _languageCultureCode);
                if (SelectedLanguage == null)
                    {
                    SelectedLanguage = AvailableLanguages.FirstOrDefault(lang => lang.CultureCode == "");
                    if (SelectedLanguage == null && AvailableLanguages.Any())
                        {
                        SelectedLanguage = AvailableLanguages.First();
                        }
                    }
                ColorAnalyzerChannel = _colorMeasurementService.CurrentChannel.ToString();
                MeasurementSpeed = currentSettings.MeasurementSpeed;
                SyncMode = currentSettings.SyncMode;
                SyncFrequency = FormatValue(currentSettings.SyncFrequency ?? AnalyzerCapabilities.DefaultFrequency);
                IntegrationTime = FormatValue(currentSettings.IntegrationTime ?? AnalyzerCapabilities.DefaultIntegrationTime);
                RefreshSyncOptions();
                }
            catch (Exception ex)
                {
                DebugTrace.Write("error", $"SettingsViewModel Ошибка: Не удалось загрузить настройки. Ошибка: {ex.Message}");
                }
            }

        // Сохраняет настройки
        private bool SaveSettings(AppSettings settingsToSave)
            {
            try
                {
                _settingsService.SaveSettings(settingsToSave);
                return true;
                }
            catch (Exception ex)
                {
                DebugTrace.Write("error", $"SettingsViewModel Ошибка: Не удалось сохранить настройки. Ошибка: {ex.Message}");
                return false;
                }
            }

        // Выполняет сохранение текущих настроек
        private void ExecuteSaveSettings(object parameter)
            {
            _validationFailed = false;

            if (IsChannelEditable) ExecuteChangeChannel(ColorAnalyzerChannel);

            var saved = _settingsService.LoadSettings();
            AppSettings settingsToSave = new()
                {
                LanguageCultureCode = LanguageCultureCode,
                Theme = saved.Theme,
                InterfaceScale = saved.InterfaceScale,
                MeasurementSpeed = MeasurementSpeed,
                SyncMode = SyncMode,
                SyncFrequency = IsSyncFrequencyVisible
                    ? GetRangedValue(SyncFrequency, AnalyzerCapabilities.GetFrequencyRange(_colorMeasurementService.Model), saved.SyncFrequency, AnalyzerCapabilities.DefaultFrequency, UnitHz, value => SyncFrequency = value)
                    : saved.SyncFrequency,
                IntegrationTime = IsIntegrationTimeVisible
                    ? GetRangedValue(IntegrationTime, AnalyzerCapabilities.GetIntegrationTimeRange(), saved.IntegrationTime, AnalyzerCapabilities.DefaultIntegrationTime, UnitMs, value => IntegrationTime = value)
                    : saved.IntegrationTime
                };
            bool written = SaveSettings(settingsToSave);
            if (written && !_validationFailed) SaveFeedback.Succeed();
            else SaveFeedback.Fail();
            }

        // Сохраняет только язык
        private void SaveLanguageToSettings()
            {
            try
                {
                _settingsService.UpdateLanguage(LanguageCultureCode);
                }
            catch (Exception ex)
                {
                DebugTrace.Write("error", $"SettingsViewModel Ошибка: Не удалось сохранить язык. Ошибка: {ex.Message}");
                }
            }

        // Проверяет значение параметра синхронизации; при ошибке возвращает сохранённое (или значение по умолчанию)
        private double GetRangedValue(string text, (double Min, double Max) range, double? saved, double defaultValue, string unit, Action<string> setText)
            {
            if (double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double result)
                && result >= range.Min && result <= range.Max)
                {
                return result;
                }

            _validationFailed = true;
            _dialogService.ShowError(string.Format(AllowedRange, FormatRange(range, unit)), Err);
            result = saved is double previous && previous >= range.Min && previous <= range.Max ? previous : defaultValue;
            setText(FormatValue(result));
            return result;
            }

        private static string FormatValue(double value) => value.ToString(CultureInfo.InvariantCulture);

        private static string FormatRange((double Min, double Max) range, string unit) =>
            $"{FormatValue(range.Min)}-{FormatValue(range.Max)} {unit}";

        private int GetChannel(string channel)
            {
            if (!int.TryParse(channel, out int result) || result < AppConstants.ColorAnalyzer.MinChannel || result > AppConstants.ColorAnalyzer.MaxChannel)
                {
                _validationFailed = true;
                _dialogService.ShowError(
                    !int.TryParse(channel, out _)
                        ? InvalidChannelFormat
                        : string.Format(AvailableChannels, AppConstants.ColorAnalyzer.MinChannel, AppConstants.ColorAnalyzer.MaxChannel),
                    Err);

                return _colorMeasurementService.CurrentChannel;
                }

            return result;
            }

        private void ExecuteChangeChannel(string channel)
            {

            int channelInt = GetChannel(channel);

            ColorAnalyzerChannel = channelInt.ToString();

            _colorMeasurementService.CurrentChannel = channelInt;
            _analyzerRegistry?.UpdateLastUsed(channelInt);
            }

        private bool CanExecuteSaveSettings(object parameter) => true;

        // Возвращает режимы измерения к значениям по умолчанию (канал и язык не меняются); сохраняется по Save
        private void ExecuteResetToDefault(object parameter)
            {
            var defaults = new AppSettings();
            MeasurementSpeed = defaults.MeasurementSpeed;
            SyncMode = defaults.SyncMode;
            SyncFrequency = FormatValue(AnalyzerCapabilities.DefaultFrequency);
            IntegrationTime = FormatValue(AnalyzerCapabilities.DefaultIntegrationTime);
            ResetFeedback.Succeed();
            }

        // Освобождает ресурсы и отписывается от событий
        public void Dispose()
            {
            _localizationService.LanguageChanged -= LocalizationService_LanguageChanged;
            UiMetrics.ScaleLimitChanged -= UiMetrics_ScaleLimitChanged;
            _colorMeasurementService.CurrentChannelChanged -= ColorMeasurementService_CurrentChannelChanged;
            _colorMeasurementService.ConnectionStatusChanged -= ColorMeasurementService_ConnectionStatusChanged;
            GC.SuppressFinalize(this);
            DebugTrace.Write("app", "SettingsViewModel Dispose Called.");
            }
        }
    }