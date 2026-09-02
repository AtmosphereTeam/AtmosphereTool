using AtmosphereTool.Helpers;
using AtmosphereTool.SubPages;
using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AtmosphereTool.Uninstall
{
    // TODO: im not translating this
    public partial class Deameliorate
    {

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool TerminateProcess(IntPtr hProcess, uint uExitCode);

        private static string? _mountedPath;
        private static string? _winVer;
        private static string? _isoPath;
        private static readonly bool _win11 = Environment.OSVersion.Version.Build >= 22000;

        private readonly string UserSID = RegistryHelper.GetCurrentUserSid() ?? string.Empty;

        public async Task<bool> DeameliorateCore(SubPages.UninstallProgressPage progressPage, string? path = null)
        {
            if (path != null)
            {
                if (File.Exists(path))
                {
                    var startInfo = new ProcessStartInfo
                    {
                        CreateNoWindow = false,
                        UseShellExecute = false,
                        FileName = "PowerShell.exe",
                        WindowStyle = ProcessWindowStyle.Hidden,
                        Arguments = $"-NoP -C \"(Mount-DiskImage '{path}' -PassThru | Get-Volume).DriveLetter + ':\'\"",
                        RedirectStandardOutput = true
                    };

                    var proc = Process.Start(startInfo);
                    if (proc == null)
                    {
                        return false;
                    }
                    proc.WaitForExit();

                    _mountedPath = proc.StandardOutput.ReadLine();
                }
                else
                {
                    _mountedPath = path;
                }
            }
            else
            {
                LogHelper.LogInfo("Checking Iso");
                progressPage.AddStatus("Checking Iso");
                var swi = new SelectWindowsImage();
                (_mountedPath, _isoPath, _winVer, _, _) = await swi.GetMediaPath();
                if (_mountedPath == null)
                {
                    return false;
                }
            }

            await UninstallStart(progressPage);
            // TODO: Did UninstallStart Finish Or Fail?
            return true;
        }

        private async Task UninstallStart(UninstallProgressPage progressPage)
        {
            progressPage.AddStatus("Beginning Uninstallation. This might take a while.");
            var options = RegistryHelper.Read("HKLM", "SOFTWARE\\AME\\Playbooks\\Applied\\{8bbb362c-858b-41d9-a9ea-83a4b9669c43}", "SelectedOptions") as string[] ?? Array.Empty<string>();
            if (options == null) { return; }
            progressPage.AddStatus("Reverting Registry Edits...");
            ReverseRegEdits();
            
        }

        private void ReverseRegEdits()
        {
            foreach (var keyPath in new[]
            {
                    @"HKCU\Software\Microsoft\Windows\CurrentVersion\Policies",
                    @"HKCU\Software\Policies",
                    @"HKLM\Software\Microsoft\Windows\CurrentVersion\Policies",
                    @"HKLM\Software\Policies",
                    @"HKLM\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Policies",
                    @"HKLM\Software\AME\Playbooks\Applied\{9010E718-4B54-443F-8354-D893CD50FDDE}",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\WMI\AutoLogger\SQMLogger,Start,1",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\EnhancedStorageDevices",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\OneDrive,DisableFileSyncNGSC",
                    @"HKLM\SOFTWARE\Microsoft\PolicyManager\default\WiFi\AllowWiFiHotSpotReporting,value,1",
                    @"HKLM\SOFTWARE\Microsoft\PolicyManager\default\WiFi\AllowAutoConnectToWiFiSenseHotspots,value,1",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Attachments,SaveZoneInformation",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer,SmartScreenEnabled",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Device Metadata",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer,SettingsPageVisibility",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{088e3905-0323-4b02-9826-5d99428e115f}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{1CF1260C-4DD0-4ebb-811F-33C572699FDE}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{24ad3ad4-a569-4530-98e1-ab02f9417aa8}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{374DE290-123F-4565-9164-39C4925E467B}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{3ADD1653-EB32-4cb0-BBD7-DFA0ABB5ACCA}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{3dfdf296-dbec-4fb4-81d1-6a3438bcf4de}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{A0953C92-50DC-43bf-BE83-3742FED03C9C}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{A8CDFF1C-4878-43be-B5FD-F8091C1C60D0}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{d3162b92-9365-467a-956b-92703aca08af}",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{f86fa3ab-70d2-4fc7-9c99-fcbf05467f3a}",
                    @"HKLM\SOFTWARE\Microsoft\Speech_OneCore\Preferences",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\OOBE,DisableVoice",
                    @"HKCR\CABFolder\CLSID",
                    @"HKCR\SystemFileAssociations\.cab\CLSID",
                    @"HKCR\CompressedFolder\CLSID",
                    @"HKCR\SystemFileAssociations\.zip\CLSID",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\ImmersiveShell,UseActionCenterExperience",
                    @"HKLM\SOFTWARE\Classes\SystemFileAssociations\.bmp\Shell\3D Edit",
                    @"HKLM\SOFTWARE\Classes\SystemFileAssociations\.jpeg\Shell\3D Edit",
                    @"HKLM\SOFTWARE\Classes\SystemFileAssociations\.jpe\Shell\3D Edit",
                    @"HKLM\SOFTWARE\Classes\SystemFileAssociations\.jpg\Shell\3D Edit",
                    @"HKLM\SOFTWARE\Classes\SystemFileAssociations\.jpg\Shell\3D Edit",
                    @"HKLM\SOFTWARE\Classes\SystemFileAssociations\.png\Shell\3D Edit",
                    @"HKLM\SOFTWARE\Classes\SystemFileAssociations\.gif\Shell\3D Edit",
                    @"HKLM\SOFTWARE\Classes\SystemFileAssociations\.tif\Shell\3D Edit",
                    @"HKLM\SOFTWARE\Classes\SystemFileAssociations\.tiff\Shell\3D Edit",
                    @"HKLM\System\CurrentControlSet\Services\nvlddmkm",
                    @"HKLM\System\CurrentControlSet\Services\nvlddmkm\Global",
                    @"HKLM\System\CurrentControlSet\Services\nvlddmkm\Global\NVTweak",
                    @"HKLM\System\CurrentControlSet\Services\nvlddmkm\Global\NVTweak,DisableStoreNvCplNotifications",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\OOBE,DisablePrivacyExperience",
                    @"HKCR\certificate_wab_auto_file",
                    @"HKCR\wab_auto_file",
                    @"HKCR\contact_wab_auto_file",
                    @"HKCR\group_wab_auto_file",
                    @"HKCR\vcard_wab_auto_file",
                    @"HKCR\WAB.AssocProtocol.LDAP",
                    @"HKCR\TIFImage.Document",
                    @"HKCR\PhotoViewer.FileAssoc.Tiff",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers,DisableAutoplay",
                    @"HKU\S-1-5-18\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,SearchboxTaskbarMode",
                    @"HKU\S-1-5-18\SOFTWARE\Policies\Microsoft\Windows\Explorer,DisableNotificationCenter",
                    @"HKU\S-1-5-18\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,ShowCortanaButton",
                    @"HKU\S-1-5-18\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,ShowTaskViewButton",
                    @"HKCU\SOFTWARE\Adobe\Acrobat Reader\DC\JSPrefs",
                    @"HKCU\SOFTWARE\Adobe\Acrobat Reader\DC\Originals",
                    @"HKCU\SOFTWARE\Adobe\Acrobat Reader\DC\Privileged",
                    @"HKCU\SOFTWARE\Adobe\Acrobat Reader\DC\TrustManager",
                    @"HKCU\SOFTWARE\Adobe\Acrobat Reader\XI\JSPrefs",
                    @"HKCU\SOFTWARE\Adobe\Acrobat Reader\XI\Originals",
                    @"HKCU\SOFTWARE\Adobe\Acrobat Reader\XI\Privileged",
                    @"HKCU\SOFTWARE\Adobe\Acrobat Reader\XI\TrustManager",
                    @"HKCU\SOFTWARE\Microsoft\Office\12.0\Excel\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\12.0\PowerPoint\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\12.0\Word\Options\vpref",
                    @"HKCU\SOFTWARE\Microsoft\Office\12.0\Word\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\14.0\Excel\Options",
                    @"HKCU\SOFTWARE\Microsoft\Office\14.0\Excel\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\14.0\PowerPoint\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\14.0\Word\Options",
                    @"HKCU\SOFTWARE\Microsoft\Office\14.0\Word\Options\WordMail",
                    @"HKCU\SOFTWARE\Microsoft\Office\14.0\Word\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\15.0\Excel\Options",
                    @"HKCU\SOFTWARE\Microsoft\Office\15.0\Excel\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\15.0\PowerPoint\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\15.0\Word\Options",
                    @"HKCU\SOFTWARE\Microsoft\Office\15.0\Word\Options\WordMail",
                    @"HKCU\SOFTWARE\Microsoft\Office\15.0\Word\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\16.0\Excel\Options",
                    @"HKCU\SOFTWARE\Microsoft\Office\16.0\Excel\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\16.0\PowerPoint\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\16.0\Word\Options",
                    @"HKCU\SOFTWARE\Microsoft\Office\16.0\Word\Options\WordMail",
                    @"HKCU\SOFTWARE\Microsoft\Office\16.0\Word\Security",
                    @"HKCU\SOFTWARE\Microsoft\Office\Common\Security",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\AppHost,ContentEvaluation,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,SearchboxTaskbarMode,0",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,BingSearchEnabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,CortanaConsent,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,CortanaInAmbientMode,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,HistoryViewEnabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,HasAboveLockTips,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,AllowSearchToUseLocation,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SearchSettings,SafeSearchMode,1",
                    @"HKCU\SOFTWARE\Policies\Microsoft\Windows\Explorer,DisableSearchBoxSuggestions,0",
                    @"HKCU\SOFTWARE\Microsoft\InputPersonalization,RestrictImplicitTextCollection,0",
                    @"HKCU\SOFTWARE\Microsoft\InputPersonalization,RestrictImplicitInkCollection,0",
                    @"HKCU\SOFTWARE\Microsoft\InputPersonalization\TrainedDataStore,AcceptedPrivacyPolicy,1",
                    @"HKCU\SOFTWARE\Microsoft\InputPersonalization\TrainedDataStore,HarvestContacts,1",
                    @"HKCU\SOFTWARE\Microsoft\Personalization\Settings,AcceptedPrivacyPolicy,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,ShowCortanaButton,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,ShowTaskViewButton,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer,EnableAutoTray,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer,HideSCAMeetNow,0",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance,Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.BackupReminder,Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,ContentDeliveryAllowed,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-310093Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-338393Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-353694Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-353696Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Start,ShowFrequentList,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Start,ShowRecentList,1",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Device Metadata,PreventDeviceMetadataFromNetwork",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,RotatingLockScreenOverlayEnabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-338387Enabled,1",
                    @"HKCU\SOFTWARE\Policies\Microsoft\Windows\CloudContent,DisableSpotlightCollectionOnDesktop,0",
                    @"HKCU\SOFTWARE\Policies\Microsoft\Windows\CloudContent,DisableWindowsSpotlightFeatures,0",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,ContentDeliveryAllowed",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,FeatureManagementEnabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContentEnabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,RemediationRequired",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,OemPreInstalledAppsEnabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,PreInstalledAppsEnabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,PreInstalledAppsEverEnabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SilentInstalledAppsEnabled",
                    @"HKCU\Software\Microsoft\Windows\CurrentVersion\SystemSettings\AccountNotifications,EnableAccountNotifications",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-310093Enabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-338393Enabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-353694Enabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-353696Enabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SystemPaneSuggestionsEnabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-338387Enabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,RotatingLockScreenOverlayEnabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-338388Enabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SubscribedContent-338389Enabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager,SoftLandingEnabled",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy,01",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy,1024",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy,2048",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy,04",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy,32",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy,02",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy,128",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy,08",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy,256",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Family options,UILockdown",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Device performance and health,UILockdown",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Account protection,UILockdown",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce,RunScript",
                    @"HKLM\SOFTWARE\Atmosphere",
                    @"HKLM\SOFTWARE\Microsoft\PolicyManager\default\Connectivity\DisableCrossDeviceResume,value,0",
                    @"HKLM\SOFTWARE\Microsoft\PolicyManager\default\Connectivity\DisableCrossDeviceResume,policytype,4",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\OEMInformation,Manufacturer",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\System,EnableCdp",
                    @"HKCU\Software\Microsoft\Windows\CurrentVersion\CrossDeviceResume\Configuration,IsResumeAllowed",
                    @"HKLM\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters,DisableBandwidthThrottling",
                    @"HKLM\SYSTEM\CurrentControlSet\Services\LanManServer\Parameters,RestrictNullSessAccess",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\Lsa,RestrictAnonymous",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows NT\DNSClient,EnableMulticast",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management,DisablePagingExecutive",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management,DisablePageCombining",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl,Win32PrioritySeparation,2",
                    @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance,MaintenanceDisabled",
                    @"HKLM\SOFTWARE\Microsoft\Windows\ScheduledDiagnostics,EnabledExecution",
                    @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile,SystemResponsiveness,20",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications,GlobalUserDisabled,0",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,BackgroundAppGlobalToggle,1",
                    @"HKLM\SOFTWARE\Microsoft\FTH,Enabled,1",
                    @"HKLM\Software\Microsoft\Windows Search\Gather\Windows\SystemIndex,RespectPowerModes",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\AdvertisingInfo,Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,ShowSyncProviderNotifications,1",
                    @"HKCU\Software\NVIDIA Corporation\NVControlPanel2\Client,OptInOrOutPreference",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SettingSync\Groups\Personalization,Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SettingSync\Groups\BrowserSettings,Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SettingSync\Groups\Credentials,Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SettingSync\Groups\Accessibility,Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SettingSync\Groups\Windows,Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SettingSync,SyncPolicy",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\UserProfileEngagement,ScoobeSystemSettingEnabled",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\Messaging,AllowMessageSync",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows NT\CurrentVersion\Software Protection Platform,NoGenTicket,0",
                    @"HKLM\SOFTWARE\Policies\Microsoft\AppV\CEIP,CEIPEnable,1",
                    @"HKLM\SOFTWARE\Policies\Microsoft\SQMClient\Windows,CEIPEnable,1",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\Diagnostics\Performance,DisableDiagnosticTracing,0",
                    @"HKCU\SOFTWARE\Microsoft\InputPersonalization,RestrictImplicitInkCollection",
                    @"HKCU\SOFTWARE\Microsoft\InputPersonalization,RestrictImplicitTextCollection",
                    @"HKCU\SOFTWARE\Microsoft\InputPersonalization\TrainedDataStore,HarvestContacts",
                    @"HKCU\SOFTWARE\Microsoft\Personalization\Settings,AcceptedPrivacyPolicy,1",
                    @"HKCU\SOFTWARE\Microsoft\Input\Settings,InsightsEnabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Input\TIPC,Enabled,1",
                    @"HKLM\SOFTWARE\Microsoft\Input\TIPC,Enabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack,ShowedToastAtLevel",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection,AllowTelemetry,1",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection,MaxTelemetryAllowed",
                    @"HKLM\Software\Policies\Microsoft\Windows\DataCollection,AllowTelemetry,1",
                    @"HKLM\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Policies\DataCollection,AllowTelemetry,1",
                    @"HKLM\Software\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack\EventTranscriptKey,EnableEventTranscript,1",
                    @"HKLM\Software\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack\EventTranscriptKey,MiniTraceSlotEnabled,1",
                    @"HKLM\Software\Policies\Microsoft\Windows\DataCollection,AllowDeviceNameInTelemetry,1",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\WMI\Autologger\Diagtrack-Listener,Start,1",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\appDiagnostics,Value,Allow",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location,Value,Allow",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userAccountInformation,Value,Allow",
                    @"HKLM\SOFTWARE\Policies\Microsoft\WMDRM,DisableOnline",
                    @"HKCU\SOFTWARE\Microsoft\MediaPlayer\Preferences,UsageTracking,1",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\System,EnableActivityFeed,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,Start_TrackProgs,1",
                    @"HKLM\SOFTWARE\Policies\Microsoft\DeviceHealthAttestationService,EnableDeviceHealthAttestationService,1",
                    @"HKLM\SOFTWARE\Microsoft\PolicyManager\default\System\AllowExperimentation,Value,1",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\Personalization,NoLockScreenCamera",
                    @"HKCU\SOFTWARE\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy,HasAccepted",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\AppCompat,AITEnable,1",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\AppCompat,AllowTelemetry,1",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\AppCompat,DisableEngine,0",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\AppCompat,DisableInventory,0",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\AppCompat,DisablePCA,0",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\AppCompat,DisableUAR,0",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\WDI\{9c5a40da-b965-4fc3-8781-88dd50a6299d},ScenarioExecutionEnabled",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\OOBE,DisablePrivacyExperience",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\System,RSoPLogging,1",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Speech,AllowSpeechModelUpdate",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Privacy,TailoredExperiencesWithDiagnosticDataEnabled,1",
                    @"HKCU\SOFTWARE\Policies\Microsoft\Windows\CloudContent,DisableTailoredExperiencesWithDiagnosticData,0",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer,NoInstrumentation",
                    @"HKCU\Control Panel\International\User Profile,HttpAcceptLanguageOptOut",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System,NoConnectedUser",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\System,UploadUserActivities,1",
                    @"HKLM\SOFTWARE\Policies\Microsoft\Windows\System,PublishUserActivities,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SearchSettings,IsAADCloudSearchEnabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SearchSetting,IsDeviceSearchHistoryEnabled,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\SearchSettings,IsMSACloudSearchEnabled,1",
                    @"HKCU\SOFTWARE\Policies\Microsoft\Windows\Explorer,DisableSearchBoxSuggestions",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Search,SearchboxTaskbarModeCache",
                    @"HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer,NoTaskbarSettings",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes,ThemeChangesMousePointers",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes,ThemeChangesDesktopIcons",
                    @"HKCU\SOFTWARE\Microsoft\Ease of Access,selfscan",
                    @"HKCU\Control Panel\Accessibility\HighContrast,Flags",
                    @"HKCU\Control Panel\Accessibility\Keyboard Response,Flags",
                    @"HKCU\Control Panel\Accessibility\MouseKeys,Flags",
                    @"HKCU\Control Panel\Accessibility\StickyKeys,Flags",
                    @"HKCU\Control Panel\Accessibility\ToggleKeys,Flags",
                    @"HKCU\Software\Microsoft\Narrator\NoRoam,WinEnterLaunchEnabled",
                    @"HKCU\Control Panel\Accessibility\SlateLaunch,LaunchAT,1",
                    @"HKCU\Control Panel\Accessibility,Warning Sounds",
                    @"HKCU\Control Panel\Accessibility,Sound on Activation",
                    @"HKCU\Control Panel\Accessibility,WindowsEffect",
                    @"HKCR\regfile\Shell\RunAs",
                    @"HKCR\.bat\ShellNew",
                    @"HKCR\.ps1\ShellNew",
                    @"HKCR\Microsoft.PowerShellScript.1",
                    @"HKCR\.reg\ShellNew",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,AutoCheckSelect,1",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{31C0DD25-9439-4F12-BF41-7FF4EDA38722}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{31C0DD25-9439-4F12-BF41-7FF4EDA38722}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{a0c69a99-21c8-4671-8703-7934162fcf1d}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{a0c69a99-21c8-4671-8703-7934162fcf1d}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{7d83ee9b-2244-4e70-b1f5-5393042af1e4}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{7d83ee9b-2244-4e70-b1f5-5393042af1e4}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{0ddd015d-b06c-45d5-8c4c-f59713854639}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{0ddd015d-b06c-45d5-8c4c-f59713854639}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{35286a68-3c57-41a1-bbb1-0eae73d76c95}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{35286a68-3c57-41a1-bbb1-0eae73d76c95}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{f42ee2d3-909f-4907-8871-4c22fc0bf756}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{f42ee2d3-909f-4907-8871-4c22fc0bf756}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}\PropertyBag,ThisPCPolicy",
                    @"HKLM\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}\PropertyBag,ThisPCPolicy",
                    @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer,ShowCloudFilesInQuickAccess,1",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\FileSystem,LongPathsEnabled",
                    @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer,Max Cached Icons",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer,MultipleInvokePromptMinimum",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer,ShowFrequent,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer,ShowRecent,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,Start_TrackDocs,1",
                    @"HKCR\.pow",
                    @"HKCU\Control Panel\Desktop,MouseHoverTime,400",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,LaunchTo",
                    @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\NamingTemplates,ShortcutNameTemplate",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,Hidden,0",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,HideFileExt,1",
                    @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced,UseCompactMode,0",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\Lsa,RestrictAnonymousSAM",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\Remote Assistance,fAllowFullControl",
                    @"HKLM\SYSTEM\CurrentControlSet\Control\Remote Assistance,fAllowToGetHelp",
                })
            {
                var hive = RegistryHive.LocalMachine;
                var subPath = keyPath[(keyPath.IndexOf('\\') + 1)..];
                if (keyPath.StartsWith("HKU"))
                {
                    hive = RegistryHive.Users;
                }
                if (keyPath.StartsWith("HKCU"))
                {
                    HKCURegEdits(keyPath);
                    continue;
                }
                if (keyPath.StartsWith("HKCR"))
                {
                    hive = RegistryHive.ClassesRoot;
                }
                using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);

                // delete the whole tree
                if (!subPath.Contains(','))
                {
                    var subKey = baseKey.OpenSubKey(subPath, true);
                    if (subKey == null)
                    {
                        continue;
                    }
                    try
                    {
                        baseKey.DeleteSubKeyTree(subPath, false);
                    }
                    catch
                    {
                        // do nothing - some values might fail, but almost all are deleted
                    }
                    subKey.Close();
                    continue;
                }

                // delete or edit some values
                var subVariables = subPath.Split(',');
                if (subVariables.Length == 2)
                {
                    var subkey = baseKey.OpenSubKey(subVariables[0], true);
                    if (subkey == null)
                    {
                        continue;
                    }
                    try
                    {
                        subkey.DeleteValue(subVariables[1], false);
                    }
                    catch { }
                    subkey.Close();
                    continue;
                }

                var key = baseKey.OpenSubKey(subVariables[0], true);
                if (key == null)
                {
                    continue;
                }
                try
                {
                    if (int.TryParse(subVariables[2], out var result))
                    {
                        key.SetValue(subVariables[1], result, RegistryValueKind.DWord);
                    }
                    else
                    {
                        key.SetValue(subVariables[1], subVariables[2], RegistryValueKind.String);
                    }
                }
                catch { }
                key.Close();
            }
        }

        private static readonly Lazy<List<string>> _userSidsLazy = new(() =>
        {
            var result = new List<string>();
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Default);
            var userKeys = baseKey.GetSubKeyNames();

            foreach (var userKey in userKeys)
            {
                using var userSubKey = baseKey.OpenSubKey(userKey, writable: false);
                if (userSubKey == null) continue;

                if (userSubKey.GetSubKeyNames().Contains("Volatile Environment"))
                {
                    result.Add(userKey);
                }
            }
            return result;
        });

        public static IReadOnlyList<string> UserSids => _userSidsLazy.Value;

        private static void HKCURegEdits(string path)
        {
            var hive = RegistryHive.Users;
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);

            // get users
            // TODO: Imploment DefaultUser Registry Mirroring
            
            var subPath = path;

            // delete the whole tree
            if (!subPath.Contains(','))
            {
                foreach (var userSID in UserSids)
                {
                    subPath = path.Replace("HKCU", $"{userSID}\\");
                    try { baseKey.DeleteSubKeyTree(subPath, false); }
                    catch {
                        // do nothing - some values might fail, but almost all are deleted
                    }
                    continue;
                }
            }

            // delete or edit some values
            var subVariables = subPath.Split(',');
            if (subVariables.Length == 2)
            {
                foreach (var userSID in UserSids)
                {
                    subVariables = subPath.Split(',');
                    using var subkey = baseKey.OpenSubKey(subVariables[0].Replace("HKCU", $"{userSID}\\"), true);
                    if (subkey == null) { continue; }
                    try { subkey.DeleteValue(subVariables[1], false); }
                    catch { }
                }
            }
            else
            {
                foreach (var userSID in UserSids)
                {
                    subVariables = subPath.Split(',');
                    using var key = baseKey.OpenSubKey(subVariables[0].Replace("HKCU", $"{userSID}\\"), true);
                    if (key == null) { continue; }
                    try
                    {
                        if (int.TryParse(subVariables[2], out var result))
                        {
                            key.SetValue(subVariables[1], result, RegistryValueKind.DWord);
                        }
                        else
                        {
                            key.SetValue(subVariables[1], subVariables[2], RegistryValueKind.String);
                        }
                    }
                    catch { }
                }
            }
        }
    }
}