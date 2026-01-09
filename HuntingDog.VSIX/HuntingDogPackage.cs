using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using HuntingDog.Core;
using Task = System.Threading.Tasks.Task;

namespace HuntingDog.VSIX
{
    /// <summary>
    /// This is the package that glues all the pieces together for the SQL Hunting Dog extension.
    /// </summary>
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [Guid(HuntingDogPackage.PackageGuidString)]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [ProvideToolWindow(typeof(HuntingDogToolWindow), Style = VsDockStyle.Float, Window = ToolWindowGuids80.Outputwindow)]
    [ProvideOptionPage(typeof(HuntingDogOptionsPage), "Hunting Dog", "General", 0, 0, true)]
    public sealed class HuntingDogPackage : AsyncPackage
    {
        public const string PackageGuidString = "B00DF00D-1234-1234-AAAA-BAADC0DE9991";
        private static readonly Log log = LogFactory.GetLog();

        public HuntingDogPackage()
        {
        }

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            try
            {
                log.Info("HuntingDogPackage: InitializeAsync started");

                // When initialized asynchronously, the current thread may be a background thread at this point.
                // Do any initialization that requires the UI thread after switching to the UI thread.
                await this.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

                // Initialize SSMSServiceProvider
                await SSMSServiceProvider.InitializeAsync(this);
                log.Info("HuntingDogPackage: SSMSServiceProvider initialized");

                // Initialize Command
                await HuntingDogCommand.InitializeAsync(this);
                log.Info("HuntingDogPackage: HuntingDogCommand initialized");

                log.Info("HuntingDogPackage: InitializeAsync completed");
            }
            catch (Exception ex)
            {
                log.Error("HuntingDogPackage: InitializeAsync failed", ex);
                throw;
            }
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing)
                {
                    log.Info("HuntingDogPackage: Dispose called");
                    SSMSServiceProvider.Cleanup();
                }
            }
            catch (Exception ex)
            {
                log.Error("HuntingDogPackage: Dispose failed", ex);
            }
            finally
            {
                base.Dispose(disposing);
            }
        }
    }

    /// <summary>
    /// Options page for Hunting Dog settings
    /// </summary>
    public class HuntingDogOptionsPage : DialogPage
    {
        private string launchingHotKey = "D";

        [System.ComponentModel.Category("Keyboard")]
        [System.ComponentModel.DisplayName("Launching Hot Key")]
        [System.ComponentModel.Description("The key to use with Ctrl to launch Hunting Dog (single letter). Default: D")]
        public string LaunchingHotKey
        {
            get { return launchingHotKey; }
            set
            {
                if (!string.IsNullOrEmpty(value) && value.Length == 1 && char.IsLetter(value[0]))
                {
                    launchingHotKey = value.ToUpper();
                }
            }
        }
    }
}
