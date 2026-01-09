using System;
using EnvDTE;
using EnvDTE80;
using Microsoft.SqlServer.Management.UI.VSIntegration;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using HuntingDog.Core;
using Task = System.Threading.Tasks.Task;

namespace HuntingDog.VSIX
{
    /// <summary>
    /// Service provider for SSMS integration.
    /// Replaces the static ServiceCache class from the COM Add-in version.
    /// </summary>
    public class SSMSServiceProvider
    {
        private static readonly Log log = LogFactory.GetLog();
        private static SSMSServiceProvider _instance;
        private static readonly object _lock = new object();

        private IServiceProvider _serviceProvider;
        private DTE2 _dte;
        private IObjectExplorerService _objectExplorerService;
        private IScriptFactory _scriptFactory;

        private SSMSServiceProvider()
        {
        }

        /// <summary>
        /// Gets the singleton instance.
        /// </summary>
        public static SSMSServiceProvider Instance
        {
            get
            {
                lock (_lock)
                {
                    if (_instance == null)
                    {
                        throw new InvalidOperationException("SSMSServiceProvider not initialized. Call InitializeAsync first.");
                    }
                    return _instance;
                }
            }
        }

        /// <summary>
        /// Initializes the service provider asynchronously.
        /// Must be called from the UI thread.
        /// </summary>
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            lock (_lock)
            {
                if (_instance != null)
                {
                    log.Info("SSMSServiceProvider already initialized");
                    return;
                }

                _instance = new SSMSServiceProvider();
            }

            await _instance.InitializeInternalAsync(serviceProvider);
        }

        private async Task InitializeInternalAsync(IServiceProvider serviceProvider)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            try
            {
                log.Info("SSMSServiceProvider: Initializing services");

                _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));

                // Get DTE2 (ExtensibilityModel)
                _dte = await ((Microsoft.VisualStudio.Shell.IAsyncServiceProvider)serviceProvider)
                    .GetServiceAsync(typeof(DTE)) as DTE2;

                if (_dte == null)
                {
                    throw new InvalidOperationException("Failed to get DTE2 service");
                }
                log.Info("SSMSServiceProvider: DTE2 service acquired");

                // Get IObjectExplorerService
                _objectExplorerService = serviceProvider.GetService(typeof(IObjectExplorerService)) as IObjectExplorerService;
                if (_objectExplorerService == null)
                {
                    log.Warn("SSMSServiceProvider: IObjectExplorerService not available (may not be critical)");
                }
                else
                {
                    log.Info("SSMSServiceProvider: IObjectExplorerService acquired");
                }

                // Get IScriptFactory
                _scriptFactory = serviceProvider.GetService(typeof(IScriptFactory)) as IScriptFactory;
                if (_scriptFactory == null)
                {
                    log.Warn("SSMSServiceProvider: IScriptFactory not available (may not be critical)");
                }
                else
                {
                    log.Info("SSMSServiceProvider: IScriptFactory acquired");
                }

                log.Info("SSMSServiceProvider: Initialization completed");
            }
            catch (Exception ex)
            {
                log.Error("SSMSServiceProvider: Initialization failed", ex);
                throw;
            }
        }

        /// <summary>
        /// Cleans up resources.
        /// </summary>
        public static void Cleanup()
        {
            lock (_lock)
            {
                if (_instance != null)
                {
                    log.Info("SSMSServiceProvider: Cleanup");
                    _instance._dte = null;
                    _instance._objectExplorerService = null;
                    _instance._scriptFactory = null;
                    _instance._serviceProvider = null;
                    _instance = null;
                }
            }
        }

        /// <summary>
        /// Gets the DTE2 service (ExtensibilityModel).
        /// Equivalent to ServiceCache.ExtensibilityModel in the old code.
        /// </summary>
        public DTE2 ExtensibilityModel
        {
            get
            {
                if (_dte == null)
                {
                    throw new InvalidOperationException("ExtensibilityModel (DTE2) not initialized");
                }
                return _dte;
            }
        }

        /// <summary>
        /// Gets the IScriptFactory service.
        /// Equivalent to ServiceCache.ScriptFactory in the old code.
        /// </summary>
        public IScriptFactory ScriptFactory
        {
            get
            {
                if (_scriptFactory == null)
                {
                    log.Warn("ScriptFactory requested but not available");
                }
                return _scriptFactory;
            }
        }

        /// <summary>
        /// Gets the IObjectExplorerService.
        /// Used for Object Explorer integration.
        /// </summary>
        public IObjectExplorerService ObjectExplorerService
        {
            get
            {
                if (_objectExplorerService == null)
                {
                    log.Warn("ObjectExplorerService requested but not available");
                }
                return _objectExplorerService;
            }
        }

        /// <summary>
        /// Gets the underlying IServiceProvider.
        /// Equivalent to ServiceCache.ServiceProvider in the old code.
        /// </summary>
        public IServiceProvider ServiceProvider
        {
            get
            {
                if (_serviceProvider == null)
                {
                    throw new InvalidOperationException("ServiceProvider not initialized");
                }
                return _serviceProvider;
            }
        }
    }
}
