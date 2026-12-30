using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace DeejNG.Infrastructure.System
{
    public class SystemIntegrationService : ISystemIntegrationService
    {
        #region Private Fields

        private const string APP_NAME = "DeejNG";

        #endregion Private Fields

        #region Public Methods

        public void DisableStartup()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
                key?.DeleteValue(APP_NAME, false);

            }
            catch (Exception ex)
            {

                MessageBox.Show($"Failed to disable startup: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void EnableStartup()
        {
            try
            {
                string exePath = Environment.ProcessPath
                    ?? throw new InvalidOperationException("Unable to locate the application executable.");
                if (!File.Exists(exePath))
                    throw new FileNotFoundException("Unable to locate the application executable.", exePath);

                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true)
                    ?? throw new InvalidOperationException("Unable to open the Windows startup registry key.");
                key.SetValue(APP_NAME, $"\"{exePath}\"", RegistryValueKind.String);
            }
            catch (Exception ex)
            {

                MessageBox.Show($"Failed to enable startup: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        public bool IsStartupEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false);
                var value = key?.GetValue(APP_NAME) as string;
                string? registeredPath = value?.Trim().Trim('"');
                string? exePath = Environment.ProcessPath;

                return !string.IsNullOrEmpty(registeredPath)
                    && !string.IsNullOrEmpty(exePath)
                    && string.Equals(registeredPath, exePath, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to check startup registration: {ex}");
                return false;
            }
        }

        public void SetDisplayIcon()
        {
            try
            {
                var exePath = Environment.ProcessPath;
                if (!File.Exists(exePath))
                {

                    return;
                }

                var myUninstallKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
                string[]? mySubKeyNames = myUninstallKey?.GetSubKeyNames();
                
                for (int i = 0; i < mySubKeyNames?.Length; i++)
                {
                    using var myKey = myUninstallKey?.OpenSubKey(mySubKeyNames[i], true);
                    var displayName = (string?)myKey?.GetValue("DisplayName");
                    
                    if (displayName?.Contains(APP_NAME) == true)
                    {
                        myKey?.SetValue("DisplayIcon", exePath + ",0");

                        break;
                    }
                }
            }
            catch (Exception ex)
            {

                // Don't show message box for icon errors as they're not critical
            }
        }

        #endregion Public Methods

    }
}
