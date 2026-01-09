
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using HuntingDog.Core;
//using Microsoft.SqlServer.Management.Smo.RegSvrEnum;
using Microsoft.SqlServer.Management.Common;
using Microsoft.SqlServer.Management.Sdk.Sfc;
using Microsoft.SqlServer.Management.Smo;
using Microsoft.SqlServer.Management.UI.VSIntegration;
using Microsoft.SqlServer.Management.UI.VSIntegration.Editors;
//using EnvDTE100;
//using EnvDTE;
using Microsoft.SqlServer.Management.UI.VSIntegration.ObjectExplorer;

namespace DatabaseObjectSearcher
{
    public class ObjectExplorerManager
    {
        protected readonly Log log = LogFactory.GetLog();

        private static IObjectExplorerService _objExplorer = null;

        public event Action<SqlConnectionInfo> OnNewServerConnected;

        public event Action OnServerDisconnected;

        //public  List<NavigatorServer> GetServers()
        //{
        //    var r = new List<NavigatorServer>();
        //    foreach (var srvConnectionInfo in GetAllServers())
        //    {
        //        var nvServer = new NavigatorServer(srvConnectionInfo, srvConnectionInfo.ServerName);
        //        r.Add(nvServer);
        //    }
        //    return r;
        //}

        private MethodInfo _editTableMethod = null;

        public IObjectExplorerService GetObjectExplorer()
        {
            if (_objExplorer == null)
            {
                // For VSIX: Use SSMSServiceProvider
                // For COM Add-in: Fall back to ServiceCache
                try
                {
                    if (HuntingDog.VSIX.SSMSServiceProvider.Instance != null)
                    {
                        _objExplorer = HuntingDog.VSIX.SSMSServiceProvider.Instance.ObjectExplorerService;
                    }
                }
                catch
                {
                    // SSMSServiceProvider not available, try ServiceCache (COM Add-in)
                    _objExplorer = (IObjectExplorerService) ServiceCache.ServiceProvider.GetService(typeof(IObjectExplorerService));
                }
            }

            return _objExplorer;
        }

        public void Init()
        {
            // New TreeView-based event subscription for SSMS 18+
            try
            {
                log.Info("ObjectExplorerManager: Initializing TreeView-based event subscription");

                // 1. Get IObjectExplorerService
                var objectExplorer = GetObjectExplorer();
                if (objectExplorer == null)
                {
                    log.Warn("ObjectExplorerManager: IObjectExplorerService not available");
                    return;
                }

                // 2. Access TreeView via Reflection (Object Explorer is internally a TreeView)
                var treeProperty = objectExplorer.GetType().GetProperty("Tree",
                    BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase);

                if (treeProperty == null)
                {
                    log.Warn("ObjectExplorerManager: TreeView property not found via reflection");
                    return;
                }

                TreeView tree = (TreeView)treeProperty.GetValue(objectExplorer, null);
                if (tree == null)
                {
                    log.Warn("ObjectExplorerManager: TreeView is null");
                    return;
                }

                // 3. Subscribe to TreeView events
                tree.AfterSelect += TreeView_AfterSelect;
                tree.BeforeExpand += TreeView_BeforeExpand;  // Optional: for server expansion

                log.Info("ObjectExplorerManager: TreeView events subscribed successfully");
            }
            catch (Exception ex)
            {
                log.Error("ObjectExplorerManager: Error initializing TreeView-based event subscription", ex);
                // Continue execution - the extension should still work without event subscription
            }

            // Subscribe to command events for disconnect detection
            try
            {
                EnvDTE.DTE2 dte = null;

                // Try VSIX first, fallback to COM Add-in
                try
                {
                    if (HuntingDog.VSIX.SSMSServiceProvider.Instance != null)
                    {
                        dte = HuntingDog.VSIX.SSMSServiceProvider.Instance.ExtensibilityModel;
                    }
                }
                catch
                {
                    dte = ServiceCache.ExtensibilityModel;
                }

                if (dte != null)
                {
                    var cmdEvents = (EnvDTE.CommandEvents)dte.Events.get_CommandEvents("{00000000-0000-0000-0000-000000000000}", 0);
                    cmdEvents.AfterExecute += this.AfterExecute;
                    log.Info("ObjectExplorerManager: Command events subscribed");
                }
            }
            catch (Exception ex)
            {
                log.Error("ObjectExplorerManager: Error subscribing to command events", ex);
            }
        }

        /// <summary>
        /// TreeView AfterSelect event handler for SSMS 18+
        /// Replaces the old IObjectExplorerEventProvider.SelectionChanged
        /// </summary>
        private void TreeView_AfterSelect(object sender, TreeViewEventArgs e)
        {
            try
            {
                // Get selection via IObjectExplorerService
                var objectExplorer = GetObjectExplorer();
                if (objectExplorer == null)
                    return;

                INodeInformation[] selNodes;
                int selNodesArraySize;
                objectExplorer.GetSelectedNodes(out selNodesArraySize, out selNodes);

                if (selNodes != null && selNodes.Length > 0)
                {
                    foreach (var node in selNodes)
                    {
                        // Check if this is a root server node (parent is null)
                        if (node != null && node.Context != null)
                        {
                            var navContext = node.Context as INavigationContext;
                            if (navContext != null && navContext.Parent == null)
                            {
                                log.Info("ObjectExplorerManager: New Server Connected - " + navContext.Name);

                                // Fire OnNewServerConnected event
                                if (OnNewServerConnected != null)
                                {
                                    OnNewServerConnected((SqlConnectionInfo)navContext.Connection);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                log.Error("ObjectExplorerManager: TreeView_AfterSelect error", ex);
            }
        }

        /// <summary>
        /// TreeView BeforeExpand event handler (optional)
        /// Can be used to detect when a server node is being expanded
        /// </summary>
        private void TreeView_BeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            try
            {
                // Optional: Add logic here if needed
                // Currently just a placeholder for future enhancements
            }
            catch (Exception ex)
            {
                log.Error("ObjectExplorerManager: TreeView_BeforeExpand error", ex);
            }
        }

        void Provider_SelectionChanged(Object sender, NodesChangedEventArgs args)
        {
            try
            {
                var t = args.GetType();
                var pi = t.GetProperty("ChangedNodes");
                var coll = (ICollection) pi.GetValue(args, null);

                foreach (INavigationContext n in coll)
                {
                    if ((n != null) && (n.Parent == null))
                    {
                        log.Info("New Server Connected " + n.Name + " -  " + n.Connection.ServerName);

                        // this could mean that new server was added
                        var res = " server " + n.Name + n.Connection.ServerName;

                        if (OnNewServerConnected != null)
                        {
                            OnNewServerConnected( (SqlConnectionInfo)n.Connection);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                log.Error("Error processing OnSelectionChanged event: " + ex.Message, ex);
            }
        }

        public void AfterExecute(String Guid, Int32 ID, Object CustomIn, Object CustomOut)
        {
            log.Info("After execute command:" + ID + " guid:" + Guid);

            // this could mean that server was removed
            if (ID == 516)
            {
                log.Info("Server disconnected..!");

                if (OnServerDisconnected != null)
                {
                    OnServerDisconnected();
                }
            }
        }

        private Object GetTreeControl_for2008R2Only()
        {
            Type t = GetObjectExplorer().GetType();
            PropertyInfo treeProperty = t.GetProperty("Tree", BindingFlags.Instance | BindingFlags.NonPublic);
            var objectTreeControl = treeProperty.GetValue(GetObjectExplorer(), null);
            return objectTreeControl;
        }

        // Reflection-based hierarchy access for SSMS 18+
        private IExplorerHierarchy GetHierarchyForConnection(SqlConnectionInfo connection)
        {
            try
            {
                Type t = GetObjectExplorer().GetType();
                var getHierarchyMethod = t.GetMethod("GetHierarchy", BindingFlags.Instance | BindingFlags.NonPublic);

                if (getHierarchyMethod != null)
                {
                    return getHierarchyMethod.Invoke(GetObjectExplorer(), new Object[] { connection, String.Empty }) as IExplorerHierarchy;
                }
                else
                {
                    log.Warn("ObjectExplorerManager: GetHierarchy method not found via reflection");
                    return null;
                }
            }
            catch (Exception ex)
            {
                log.Error("ObjectExplorerManager: GetHierarchyForConnection failed", ex);
                return null;
            }
        }

        public IEnumerable<IExplorerHierarchy> GetExplorerHierarchies()
        {
            // Simplified for SSMS 18+ - uses reflection to access internal hierarchies
            Type t = GetObjectExplorer().GetType();
            FieldInfo hierField = t.GetField("hierarchies", BindingFlags.Instance | BindingFlags.NonPublic);

            if (hierField == null)
            {
                log.Warn("ObjectExplorerManager: 'hierarchies' field not found via reflection");
                yield break;
            }

            var hierValue = hierField.GetValue(GetObjectExplorer());

            // Try Hashtable first (most common for SSMS 18+)
            if (hierValue is Hashtable)
            {
                var connHT = (Hashtable)hierValue;
                foreach (IExplorerHierarchy srvHierarchy in connHT.Values)
                {
                    yield return srvHierarchy;
                }
            }
            // Fallback: Try Dictionary<string, IExplorerHierarchy>
            else if (hierValue is IEnumerable<KeyValuePair<string, IExplorerHierarchy>>)
            {
                var hierDictionary = (IEnumerable<KeyValuePair<string, IExplorerHierarchy>>)hierValue;
                foreach (var keyValue in hierDictionary)
                {
                    yield return keyValue.Value;
                }
            }
            else
            {
                log.Warn("ObjectExplorerManager: Unknown type for 'hierarchies' field: " + (hierValue?.GetType().FullName ?? "null"));
            }
        }

        public List<SqlConnectionInfo> GetAllServers()
        {
            try
            {
                List<SqlConnectionInfo> servers = new List<SqlConnectionInfo>();

                foreach (IExplorerHierarchy srvHerarchy in GetExplorerHierarchies())
                {
                    IServiceProvider provider = srvHerarchy.Root as IServiceProvider;

                    if (provider != null)
                    {
                        INodeInformation containedItem = provider.GetService(typeof(INodeInformation)) as INodeInformation;
                        servers.Add(containedItem.Connection as SqlConnectionInfo);
                    }
                }

                return servers;
            }
            catch (Exception ex)
            {
                log.Error("ObjectExplorer manager failed:" + ex.Message, ex);
                throw;
            }
        }

        // select server on object window
        public void SelectServer(SqlConnectionInfo connection)
        {
            IExplorerHierarchy hierarchy = GetHierarchyForConnection(connection);
            SelectNode(hierarchy.Root);
        }

        [SuppressMessage("Microsoft.Reliability", "CA2000")]
        public void OpenTable2(NamedSmoObject tbl, SqlConnectionInfo connection, Server server)
        {
            String fileName = null;
            
            // step1 - get script to edit table - SelectFromTableOrView(Server server, Urn urn, int topNValue)
            // step2 - create a file

            try
            {
                var t = Type.GetType("Microsoft.SqlServer.Management.UI.VSIntegration.ObjectExplorer.OpenTableHelperClass,ObjectExplorer", true, true);
                var miSelectFromTable = t.GetMethod("SelectFromTableOrView", BindingFlags.Static | BindingFlags.Public);

                //signature is: public static string SelectFromTableOrView(Server server, Urn urn, int topNValue)
                String script = (String) miSelectFromTable.Invoke(null, new Object[] { server, tbl.Urn, 200 });
                fileName = CreateFile(script);

                // invoke designer
                var mc = new ManagedConnection();
                mc.Connection = connection;

                if (_editTableMethod == null)
                {
                    foreach (var mi in ServiceCache.ScriptFactory.GetType().GetMethods(BindingFlags.Instance | BindingFlags.NonPublic))
                    {
                        if ((mi.Name == "CreateDesigner") && (mi.GetParameters().Length == 5))
                        {
                            _editTableMethod = mi;
                            break;
                        }
                    }
                }

                if (_editTableMethod != null)
                {
                    _editTableMethod.Invoke(ServiceCache.ScriptFactory, new Object[] { DocumentType.OpenTable, DocumentOptions.ManageConnection, new Urn(tbl.Urn.ToString() + "/Data"), mc, fileName });
                }
                else
                {
                    log.Error("Could not find CreateDesigner method");
                }
            }
            catch (Exception ex)
            {
                log.Error("Failed OpenTable2", ex);
            }
            finally
            {
                if (!String.IsNullOrEmpty(fileName) && File.Exists(fileName))
                {
                    File.Delete(fileName);
                }
            }
        }

        public static String CreateFile(String script)
        {
            var path = String.Format(CultureInfo.InvariantCulture, "{0}.{1}", new Object[] { Path.GetTempFileName(), "dtq" });
            var builder = new StringBuilder();
            builder.Append("[D035CF15-9EDB-4855-AF42-88E6F6E66540, 2.00]\r\n");
            builder.Append("Begin Query = \"Query1.dtq\"\r\n");
            builder.Append("Begin RunProperties =\r\n");
            builder.AppendFormat("{0}{1}{2}", "SQL = \"", script, "\"\r\n");
            builder.Append("ParamPrefix = \"@\"\r\n");
            builder.Append("ParamSuffix = \"\"\r\n");
            builder.Append("ParamSuffix = \"\\\"\r\n");
            builder.Append("End\r\n");
            builder.Append("End\r\n");

            using (var writer = new StreamWriter(path, false, Encoding.Unicode))
            {
                writer.Write(builder.ToString());
            }

            return path;
        }

        internal void OpenTable(NamedSmoObject objectToSelect, SqlConnectionInfo connection)
        {
            try
            {
                IExplorerHierarchy hierarchy = GetHierarchyForConnection(connection);

                if (hierarchy == null)
                {
                    return; // there is nothing we can really do if we don't have one of these
                }

                HierarchyTreeNode databasesNode = GetUserDatabasesNode(hierarchy.Root);
                var resultNode = FindNodeForSmoObject(databasesNode, objectToSelect);

                //MSSQLController.Current.SearchWindow.Activate();

                if (resultNode != null)
                {
                    OpenTable(resultNode, connection);
                }
            }
            catch (Exception ex)
            {
                log.Error("Error opening table: " + objectToSelect.Name, ex);
            }
        }

        internal void SelectSMOObjectInObjectExplorer(NamedSmoObject objectToSelect, SqlConnectionInfo connection)
        {
            if (objectToSelect.State == SqlSmoState.Dropped)
            {
                log.Info("Trying to locate dropped object:" + objectToSelect.Name);
                return;
            }

            IExplorerHierarchy hierarchy = GetHierarchyForConnection(connection);

            if (hierarchy == null)
            {
                return; // there is nothing we can really do if we don't have one of these
            }

            HierarchyTreeNode databasesNode = GetUserDatabasesNode(hierarchy.Root);
            var resultNode = FindNodeForSmoObject(databasesNode, objectToSelect);

            if (resultNode != null)
            {
                SelectNode(resultNode);
            }
        }

        private HierarchyTreeNode GetUserDatabasesNode(HierarchyTreeNode rootNode)
        {
            if (rootNode != null)
            {
                // root should always be expandable
                if (rootNode.Expandable)
                {
                    EnumerateChildrenSynchronously(rootNode);
                    rootNode.Expand();

                    // TODO this is horrible code - it assumes the first node will ALWAYS be the "Databases" node in the object explorer, which may not always be the case
                    // however I couldn't think of a clean way to always find the right node
                    return (HierarchyTreeNode) rootNode.Nodes[0];
                }
            }

            return null;
        }

        private string GetNodeNameFor(NamedSmoObject smoObject)
        {
            return smoObject.ToString().Replace("[", "").Replace("]", "");
        }

        private HierarchyTreeNode FindTableNode(HierarchyTreeNode nodeDatabases, NamedSmoObject tableSmoObject)
        {
            var tableToSelect = (Table)tableSmoObject;
            return FindRecursively(nodeDatabases, tableToSelect.Parent, "Tables", GetNodeNameFor(tableSmoObject));
        }

        private HierarchyTreeNode FindNodeForSmoObject(HierarchyTreeNode nodeDatabases, NamedSmoObject objectToSelect)
        {
            if (objectToSelect is Table)
            {
                return FindTableNode(nodeDatabases, objectToSelect);
            }
            else if(objectToSelect is View)
            {
                var viewToSelect = (View)objectToSelect;
                return FindRecursively(nodeDatabases, viewToSelect.Parent, "Views", GetNodeNameFor(objectToSelect));
            }
            else if (objectToSelect is StoredProcedure)
            {
                var procedure = (StoredProcedure)objectToSelect;
                return FindRecursively(nodeDatabases, procedure.Parent, "Programmability", "Stored Procedures", GetNodeNameFor(objectToSelect));
            }
            else if (objectToSelect is UserDefinedFunction)
            {
                var func = (UserDefinedFunction)objectToSelect;
                string functionNodeName = func.FunctionType==UserDefinedFunctionType.Scalar?"Scalar-valued Functions":"Table-valued Functions";
                return FindRecursively(nodeDatabases, func.Parent, "Programmability", "Functions", functionNodeName, GetNodeNameFor(objectToSelect));
            }

            return null;

        }

        HierarchyTreeNode FindRecursively(HierarchyTreeNode parent,Database database, params string[] nodes)
        {
            var databaseNode = FindDatabaseNodeByName(parent, database);
            if (databaseNode == null)
                return null;

            HierarchyTreeNode currentLevel = databaseNode;
            foreach(var nodeName in nodes)
            {
                 currentLevel = FindChildNodeByName(currentLevel, nodeName);

                 if (currentLevel == null)
                 {
                     return null;
                 }

            }

            return currentLevel;
        }

        HierarchyTreeNode FindDatabaseNodeByName(HierarchyTreeNode parentNode, Database database)
        {
            var databaseNode =  FindChildNodeByName(parentNode, database.Name);
            if (databaseNode != null)
                return databaseNode;

            // trying to find node with (Read-Only) text at the end as read only database node will change its text
            var readonlyDatabaseName = FindChildNodeByName(parentNode, database.Name + " (Read-Only)");
            if (readonlyDatabaseName != null)
                return readonlyDatabaseName;

            var standbyDatabaseName = FindChildNodeByName(parentNode, database.Name + " (Standby / Read-Only)");
            return standbyDatabaseName;
        }

        HierarchyTreeNode FindChildNodeByName(HierarchyTreeNode parentNode, string name)
        {
             if (!parentNode.Expandable)
                 return null;
                           
            EnumerateChildrenSynchronously(parentNode);
            parentNode.Expand();

            foreach (HierarchyTreeNode child in parentNode.Nodes)
            {
                if (child.Text.ToLower() == name.ToLower())
                    return child;
            }

            return null;             
        } 

    
        private void OpenTable(HierarchyTreeNode node, SqlConnectionInfo connection)
        {
            var t = Type.GetType("Microsoft.SqlServer.Management.UI.VSIntegration.ObjectExplorer.OpenTableHelperClass,ObjectExplorer", true, true);
            var mi = t.GetMethod("EditTopNRows", BindingFlags.Static | BindingFlags.Public);
            var ncT = Type.GetType("Microsoft.SqlServer.Management.UI.VSIntegration.ObjectExplorer.NodeContext,ObjectExplorer", true, true);

            IServiceProvider provider = node as IServiceProvider;
            INodeInformation containedItem = provider.GetService(typeof(INodeInformation)) as INodeInformation;

            var inst = Activator.CreateInstance(ncT, containedItem);

            if (inst == null)
            {
                throw new Exception("Cannot create type" + ncT.ToString());
            }

            mi.Invoke(null, new Object[] { containedItem, 200 });
        }

        private void SelectNode(HierarchyTreeNode node)
        {
            IServiceProvider provider = node as IServiceProvider;

            if (provider != null)
            {
                INodeInformation containedItem = provider.GetService(typeof(INodeInformation)) as INodeInformation;

                if (containedItem != null)
                {
                    IObjectExplorerService objExplorer = GetObjectExplorer();
                    objExplorer.SynchronizeTree(containedItem);
                }
            }
        }

        // another exciting opportunity to use reflection
        private void EnumerateChildrenSynchronously(HierarchyTreeNode node)
        {
            Type t = node.GetType();
            MethodInfo method = t.GetMethod("EnumerateChildren", new Type[] { typeof(Boolean) });

            if (method != null)
            {
                method.Invoke(node, new Object[] { false });
            }
            else
            {
                // fail
                node.EnumerateChildren();
            }
        }
    }
}
