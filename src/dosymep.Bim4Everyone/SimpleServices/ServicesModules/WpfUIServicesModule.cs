using System.Globalization;
using System.IO;
using System.Windows.Media.Imaging;

using dosymep.Bim4Everyone.SimpleServices.Configuration;
using dosymep.Bim4Everyone.SimpleServices.NullServices;
using dosymep.SimpleServices;
using dosymep.WpfCore.Ninject;
using dosymep.WpfCore.SimpleServices;
using dosymep.WpfUI.Core.Ninject;

using Ninject;
using Ninject.Modules;

namespace dosymep.Bim4Everyone.SimpleServices.ServicesModules;

internal class WpfUIServicesModule : NinjectModule {
    public override void Load() {
#if REVIT2024_OR_GREATER
        Bind<IUIThemeService>()
            .To<RevitThemeService>()
            .InSingletonScope();
#else
        Kernel?.UseWpfWindowsTheme();
#endif
        Kernel?.UseWpfUIMessageBox();
        Kernel?.UseWpfUIThemeUpdater();
        Kernel?.UseWpfUIProgressDialog();

        IPlatformSettingsService settingsService = Kernel?.Get<IPlatformSettingsService>();

        CorpSettings corpSettings = settingsService?.CorpSettings;
        NotificationSettings notificationSettings = settingsService?.NotificationSettings;

        if(notificationSettings?.IsActive == false) {
            Bind<INotificationService>().To<NullNotificationService>();
        } else {
            BitmapImage defaultImage = new(
                new Uri("/dosymep.Bim4Everyone;component/assets/Bim4Everyone.png", UriKind.Relative));

            if(!string.IsNullOrEmpty(corpSettings?.ImagePath)) {
                if(File.Exists(corpSettings.ImagePath)
                   || Uri.TryCreate(corpSettings.ImagePath, UriKind.Absolute, out Uri _)) {
                    defaultImage = new BitmapImage(new Uri(corpSettings.ImagePath, UriKind.RelativeOrAbsolute));
                }
            }

            Kernel?.UseWpfUINotifications(
                defaultImage: defaultImage,
                applicationId: "Revit " + ModuleEnvironment.RevitVersion,
                defaultAuthor: "dosymep",
                defaultFooter: "Revit " + ModuleEnvironment.RevitVersion,
                notificationScreen: notificationSettings?.NotificationScreen ?? NotificationScreen.Primary,
                notificationPosition: notificationSettings?.NotificationPosition ?? NotificationPosition.BottomRight,
                notificationVisibleMaxCount: notificationSettings?.NotificationVisibleMaxCount ?? 5);
        }

        Kernel?.UseWpfOpenFileDialog(
            initialDirectory: Environment.GetFolderPath(Environment.SpecialFolder.Desktop));

        Kernel?.UseWpfSaveFileDialog(
            initialDirectory: Environment.GetFolderPath(Environment.SpecialFolder.Desktop));

        Kernel?.UseWpfOpenFolderDialog(
            initialDirectory: Environment.GetFolderPath(Environment.SpecialFolder.Desktop));

        Kernel?.UseWpfLocalization(
            "/dosymep.Bim4Everyone;component/Localization/Language.xaml",
            CultureInfo.GetCultureInfo("ru-RU"));


        Kernel?.Bind<IHasTheme>().To<HasTheme>().InSingletonScope();
        Kernel?.Bind<IHasLocalization>().To<HasLocalization>().InSingletonScope();
    }
}

internal class HasTheme : IHasTheme, IDisposable {
    private readonly IUIThemeService _themeService;

    public HasTheme(IUIThemeService themeService, IUIThemeUpdaterService themeUpdaterService) {
        _themeService = themeService;
        ThemeUpdaterService = themeUpdaterService;
        _themeService.UIThemeChanged += OnThemeChanged;
    }

    public event Action<UIThemes> ThemeChanged = delegate { };

    public UIThemes HostTheme => _themeService.HostTheme;
    public IUIThemeUpdaterService ThemeUpdaterService { get; }

    private void OnThemeChanged(UIThemes theme) {
        ThemeChanged?.Invoke(theme);
    }

    public void Dispose() {
        _themeService.UIThemeChanged -= OnThemeChanged;
    }
}

internal class HasLocalization : IHasLocalization, IDisposable{
    private readonly ILanguageService _languageService;

    public HasLocalization(ILanguageService languageService, ILocalizationService localizationService) {
        _languageService = languageService;
        LocalizationService = localizationService;
        
        _languageService.LanguageChanged += OnLanguageChanged;
    }

    public event Action<CultureInfo> LanguageChanged = delegate { };
    public CultureInfo HostLanguage => _languageService.HostLanguage;
    public ILocalizationService LocalizationService { get; }
    
    private void OnLanguageChanged(CultureInfo lang) {
        LanguageChanged?.Invoke(lang);
    }

    public void Dispose() {
        _languageService.LanguageChanged -= OnLanguageChanged;
    }
}