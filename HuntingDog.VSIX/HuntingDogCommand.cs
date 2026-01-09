using System;
using System.ComponentModel.Design;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using HuntingDog.Core;
using Task = System.Threading.Tasks.Task;

namespace HuntingDog.VSIX
{
    /// <summary>
    /// Command handler for the Hunting Dog command.
    /// </summary>
    internal sealed class HuntingDogCommand
    {
        public const int CommandId = 0x0100;
        public static readonly Guid CommandSet = new Guid("B00DF00D-5678-5678-BBBB-BAADC0DE9992");

        private readonly AsyncPackage package;
        private static readonly Log log = LogFactory.GetLog();

        /// <summary>
        /// Initializes a new instance of the <see cref="HuntingDogCommand"/> class.
        /// Adds our command handlers for menu (commands must exist in the command table file)
        /// </summary>
        /// <param name="package">Owner package, not null.</param>
        /// <param name="commandService">Command service to add command to, not null.</param>
        private HuntingDogCommand(AsyncPackage package, OleMenuCommandService commandService)
        {
            this.package = package ?? throw new ArgumentNullException(nameof(package));
            commandService = commandService ?? throw new ArgumentNullException(nameof(commandService));

            var menuCommandID = new CommandID(CommandSet, CommandId);
            var menuItem = new MenuCommand(this.Execute, menuCommandID);
            commandService.AddCommand(menuItem);

            log.Info("HuntingDogCommand registered");
        }

        /// <summary>
        /// Gets the instance of the command.
        /// </summary>
        public static HuntingDogCommand Instance { get; private set; }

        /// <summary>
        /// Gets the service provider from the owner package.
        /// </summary>
        private Microsoft.VisualStudio.Shell.IAsyncServiceProvider ServiceProvider
        {
            get
            {
                return this.package;
            }
        }

        /// <summary>
        /// Initializes the singleton instance of the command.
        /// </summary>
        /// <param name="package">Owner package, not null.</param>
        public static async Task InitializeAsync(AsyncPackage package)
        {
            // Switch to the main thread - the call to AddCommand in HuntingDogCommand's constructor requires
            // the UI thread.
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            OleMenuCommandService commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
            Instance = new HuntingDogCommand(package, commandService);
        }

        /// <summary>
        /// This function is the callback used to execute the command when the menu item is clicked.
        /// See the constructor to see how the menu item is associated with this function using
        /// OleMenuCommandService service and MenuCommand class.
        /// </summary>
        /// <param name="sender">Event sender.</param>
        /// <param name="e">Event args.</param>
        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            try
            {
                log.Info("HuntingDogCommand: Execute called");

                // Get the tool window (create it if it doesn't exist)
                ToolWindowPane window = this.package.FindToolWindow(typeof(HuntingDogToolWindow), 0, true);
                if ((null == window) || (null == window.Frame))
                {
                    log.Error("HuntingDogCommand: Cannot create tool window");
                    throw new NotSupportedException("Cannot create tool window");
                }

                IVsWindowFrame windowFrame = (IVsWindowFrame)window.Frame;

                // Check if window is already visible
                object isVisible;
                windowFrame.GetProperty((int)__VSFPROPID.VSFPROPID_IsVisible, out isVisible);

                if (isVisible != null && (bool)isVisible)
                {
                    // Window is already visible, just activate it and force focus
                    log.Info("HuntingDogCommand: Window already visible, activating");
                    Microsoft.VisualStudio.ErrorHandler.ThrowOnFailure(windowFrame.Show());

                    // Force the Face control to show itself
                    var toolWindow = window as HuntingDogToolWindow;
                    if (toolWindow != null)
                    {
                        toolWindow.ForceShowYourself();
                    }
                }
                else
                {
                    // Show the window for the first time
                    log.Info("HuntingDogCommand: Showing window");
                    Microsoft.VisualStudio.ErrorHandler.ThrowOnFailure(windowFrame.Show());
                }
            }
            catch (Exception ex)
            {
                log.Error("HuntingDogCommand: Execute failed", ex);
                throw;
            }
        }
    }
}
