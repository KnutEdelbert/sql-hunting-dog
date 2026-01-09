using System;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;
using HuntingDog.Core;

namespace HuntingDog.VSIX
{
    /// <summary>
    /// This class implements the tool window that hosts the SQL Hunting Dog UI.
    /// </summary>
    [Guid("7146B360-D37D-44A1-8D4C-5E7E36EA81D4")]
    public class HuntingDogToolWindow : ToolWindowPane
    {
        private static readonly Log log = LogFactory.GetLog();
        private ucHost hostControl;

        /// <summary>
        /// Initializes a new instance of the <see cref="HuntingDogToolWindow"/> class.
        /// </summary>
        public HuntingDogToolWindow() : base(null)
        {
            try
            {
                this.Caption = "Hunting Dog (Ctrl+D)";

                // Create the host control that contains the WPF Face
                hostControl = new ucHost();

                // Set it as the content of the tool window
                this.Content = hostControl;

                // Subscribe to the hide event from the Face
                if (hostControl.DogFace != null)
                {
                    hostControl.DogFace.HideRequested += OnHideRequested;
                }

                log.Info("HuntingDogToolWindow created successfully");
            }
            catch (Exception ex)
            {
                log.Error("HuntingDogToolWindow: Constructor failed", ex);
                throw;
            }
        }

        private void OnHideRequested()
        {
            try
            {
                ThreadHelper.ThrowIfNotOnUIThread();

                var frame = (Microsoft.VisualStudio.Shell.Interop.IVsWindowFrame)this.Frame;
                if (frame != null)
                {
                    frame.Hide();
                }

                log.Info("HuntingDogToolWindow hidden");
            }
            catch (Exception ex)
            {
                log.Error("HuntingDogToolWindow: OnHideRequested failed", ex);
            }
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing)
                {
                    log.Info("HuntingDogToolWindow: Dispose called");

                    if (hostControl != null)
                    {
                        if (hostControl.DogFace != null)
                        {
                            hostControl.DogFace.HideRequested -= OnHideRequested;
                            hostControl.DogFace.Stop();
                        }

                        hostControl.Dispose();
                        hostControl = null;
                    }
                }
            }
            catch (Exception ex)
            {
                log.Error("HuntingDogToolWindow: Dispose failed", ex);
            }
            finally
            {
                base.Dispose(disposing);
            }
        }

        /// <summary>
        /// Forces the tool window to show itself and focus.
        /// Called when user presses Ctrl+D while window is already visible.
        /// </summary>
        public void ForceShowYourself()
        {
            try
            {
                ThreadHelper.ThrowIfNotOnUIThread();

                if (hostControl?.DogFace != null)
                {
                    hostControl.DogFace.ForceShowYourself();
                }
            }
            catch (Exception ex)
            {
                log.Error("HuntingDogToolWindow: ForceShowYourself failed", ex);
            }
        }
    }
}
