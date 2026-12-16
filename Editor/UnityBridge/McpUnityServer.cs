using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEditor;
using McpUnity.Tools;
using McpUnity.Resources;
using McpUnity.Services;
using McpUnity.Utils;
using WebSocketSharp.Server;
using System.IO;
using System.Diagnostics;
using System.Net.Sockets;

namespace McpUnity.Unity
{
    /// <summary>
    /// MCP Unity Server to communicate Node.js MCP server.
    /// Uses WebSockets to communicate with Node.js.
    /// </summary>
    [InitializeOnLoad]
    public class McpUnityServer : IDisposable
    {
        private static McpUnityServer _instance;

        // Persisted via SessionState (not a plain static field) because entering/exiting Play Mode can
        // trigger a domain reload, which resets static fields before EnteredPlayMode/EnteredEditMode fires.
        // SessionState survives a domain reload for the rest of the Editor session.
        private const string WasListeningBeforePlayModeTransitionKey = "McpUnity.WasListeningBeforePlayModeTransition";

        private readonly Dictionary<string, McpToolBase> _tools = new Dictionary<string, McpToolBase>();
        private readonly Dictionary<string, McpResourceBase> _resources = new Dictionary<string, McpResourceBase>();
        
        private WebSocketServer _webSocketServer;
        private CancellationTokenSource _cts;
        private TestRunnerService _testRunnerService;
        private ConsoleLogsService _consoleLogsService;

        /// <summary>
        /// Static constructor that gets called when Unity loads due to InitializeOnLoad attribute
        /// </summary>
        static McpUnityServer()
        {
            // Subscribe these static-method handlers immediately, not deferred behind the delayCall below.
            // [InitializeOnLoad] static constructors run synchronously as part of completing a domain
            // reload, before Unity dispatches further engine events in the reloaded domain - so this
            // guarantees the subscriptions are in place before EnteredPlayMode/EnteredEditMode can fire.
            // The delayCall's lazy Instance access, by contrast, waits for a later editor update and could
            // run after such an event already fired, missing it entirely (e.g. leaving a manually-started
            // bridge, with AutoStartServer disabled, never restarted after a play-mode transition whose
            // domain reload outraced the delayCall).
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;

            AssemblyReloadEvents.afterAssemblyReload -= OnAfterAssemblyReload;
            AssemblyReloadEvents.afterAssemblyReload += OnAfterAssemblyReload;

            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            EditorApplication.delayCall += () => {
                // Ensure Instance is created and remaining hooks are set up after initial domain load
                var currentInstance = Instance;
            };
        }
        
        /// <summary>
        /// Singleton instance accessor
        /// </summary>
        public static McpUnityServer Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new McpUnityServer();
                }
                return _instance;
            }
        }

        /// <summary>
        /// Current Listening state
        /// </summary>
        public bool IsListening => _webSocketServer?.IsListening ?? false;

        /// <summary>
        /// Dictionary of connected clients with this server
        /// </summary>
        public Dictionary<string, string> Clients { get; } = new Dictionary<string, string>();

        /// <summary>
        /// Private constructor to enforce singleton pattern
        /// </summary>
        private McpUnityServer()
        {
            EditorApplication.quitting -= OnEditorQuitting; // Prevent multiple subscriptions on domain reload
            EditorApplication.quitting += OnEditorQuitting;

            // beforeAssemblyReload/afterAssemblyReload/playModeStateChanged are already subscribed in the
            // static constructor above (see its comment for why), so they're not repeated here.

            InstallServer();
            InitializeServices();
            RegisterResources();
            RegisterTools();

            // Initial start if auto-start is enabled and not recovering from a reload where it was off
            if (McpUnitySettings.Instance.AutoStartServer)
            {
                 StartServer();
            }
        }

        /// <summary>
        /// Disposes the McpUnityServer instance, stopping the WebSocket server and unsubscribing from Unity Editor events.
        /// This method ensures proper cleanup of resources and prevents memory leaks or unexpected behavior during domain reloads or editor shutdown.
        /// </summary>
        public void Dispose()
        {
            StopServer();

            EditorApplication.quitting -= OnEditorQuitting;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            AssemblyReloadEvents.afterAssemblyReload -= OnAfterAssemblyReload;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

            GC.SuppressFinalize(this);
        }
        
        /// <summary>
        /// Start the WebSocket Server to communicate with Node.js
        /// </summary>
        public void StartServer()
        {
            if (IsListening)
            {
                McpLogger.LogInfo($"Server start requested, but already listening on port {McpUnitySettings.Instance.Port}.");
                return;
            }

            try
            {
                var host = McpUnitySettings.Instance.AllowRemoteConnections ? "0.0.0.0" : "localhost";
                _webSocketServer = new WebSocketServer($"ws://{host}:{McpUnitySettings.Instance.Port}");
                _webSocketServer.ReuseAddress = true;
                _webSocketServer.AddWebSocketService("/McpUnity", () => new McpUnitySocketHandler(this));
                _webSocketServer.Start();
                McpLogger.LogInfo($"WebSocket server started successfully on {host}:{McpUnitySettings.Instance.Port}.");
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                McpLogger.LogError($"Failed to start WebSocket server: Port {McpUnitySettings.Instance.Port} is already in use. {ex.Message}");
            }
            catch (Exception ex)
            {
                McpLogger.LogError($"Failed to start WebSocket server: {ex.Message}\n{ex.StackTrace}");
            }
        }
        
        /// <summary>
        /// Stop the WebSocket server
        /// </summary>
        public void StopServer()
        {
            if (!IsListening)
            {
                return;
            }

            try
            {
                _webSocketServer?.Stop(); 
                
                McpLogger.LogInfo("WebSocket server stopped");
            }
            catch (Exception ex)
            {
                McpLogger.LogError($"Error during WebSocketServer.Stop(): {ex.Message}\n{ex.StackTrace}");
            }
            finally
            {
                _webSocketServer = null; 
                Clients.Clear(); 
                McpLogger.LogInfo("WebSocket server stopped and resources cleaned up.");
            }
        }
        
        /// <summary>
        /// Try to get a tool by name
        /// </summary>
        public bool TryGetTool(string name, out McpToolBase tool)
        {
            return _tools.TryGetValue(name, out tool);
        }
        
        /// <summary>
        /// Try to get a resource by name
        /// </summary>
        public bool TryGetResource(string name, out McpResourceBase resource)
        {
            return _resources.TryGetValue(name, out resource);
        }

        /// <summary>
        /// Installs the MCP Node.js server by running 'npm install' and 'npm run build'
        /// in the server directory if 'node_modules' or 'build' folders are missing.
        /// </summary>
        public void InstallServer()
        {
            string serverPath = McpUtils.GetServerPath();

            if (string.IsNullOrEmpty(serverPath) || !Directory.Exists(serverPath))
            {
                McpLogger.LogError($"Server path not found or invalid: {serverPath}. Make sure that MCP Node.js server is installed.");
                return;
            }

            string nodeModulesPath = Path.Combine(serverPath, "node_modules");
            if (!Directory.Exists(nodeModulesPath))
            {
                McpUtils.RunNpmCommand("install", serverPath);
            }

            string buildPath = Path.Combine(serverPath, "build");
            if (!Directory.Exists(buildPath))
            {
                McpUtils.RunNpmCommand("run build", serverPath);
            }
        }
        
        /// <summary>
        /// Register all available tools
        /// </summary>
        private void RegisterTools()
        {
            // Register MenuItemTool
            MenuItemTool menuItemTool = new MenuItemTool();
            _tools.Add(menuItemTool.Name, menuItemTool);
            
            // Register SelectGameObjectTool
            SelectGameObjectTool selectGameObjectTool = new SelectGameObjectTool();
            _tools.Add(selectGameObjectTool.Name, selectGameObjectTool);

            // Register UpdateGameObjectTool
            UpdateGameObjectTool updateGameObjectTool = new UpdateGameObjectTool();
            _tools.Add(updateGameObjectTool.Name, updateGameObjectTool);
            
            // Register PackageManagerTool
            AddPackageTool addPackageTool = new AddPackageTool();
            _tools.Add(addPackageTool.Name, addPackageTool);
            
            // Register RunTestsTool
            RunTestsTool runTestsTool = new RunTestsTool(_testRunnerService);
            _tools.Add(runTestsTool.Name, runTestsTool);
            
            // Register SendConsoleLogTool
            SendConsoleLogTool sendConsoleLogTool = new SendConsoleLogTool();
            _tools.Add(sendConsoleLogTool.Name, sendConsoleLogTool);
            
            // Register UpdateComponentTool
            UpdateComponentTool updateComponentTool = new UpdateComponentTool();
            _tools.Add(updateComponentTool.Name, updateComponentTool);
            
            // Register AddAssetToSceneTool
            AddAssetToSceneTool addAssetToSceneTool = new AddAssetToSceneTool();
            _tools.Add(addAssetToSceneTool.Name, addAssetToSceneTool);

            // Register CreateSceneTool
            CreateSceneTool createSceneTool = new CreateSceneTool();
            _tools.Add(createSceneTool.Name, createSceneTool);

            // Register OpenSceneTool
            OpenSceneTool openSceneTool = new OpenSceneTool();
            _tools.Add(openSceneTool.Name, openSceneTool);

            // Register SaveSceneTool
            SaveSceneTool saveSceneTool = new SaveSceneTool();
            _tools.Add(saveSceneTool.Name, saveSceneTool);

            // Register SetActiveSceneTool
            SetActiveSceneTool setActiveSceneTool = new SetActiveSceneTool();
            _tools.Add(setActiveSceneTool.Name, setActiveSceneTool);

            // Register UnloadSceneTool
            UnloadSceneTool unloadSceneTool = new UnloadSceneTool();
            _tools.Add(unloadSceneTool.Name, unloadSceneTool);

            // Register ReadScriptTool
            ReadScriptTool readScriptTool = new ReadScriptTool();
            _tools.Add(readScriptTool.Name, readScriptTool);

            // Register CreateScriptTool
            CreateScriptTool createScriptTool = new CreateScriptTool();
            _tools.Add(createScriptTool.Name, createScriptTool);

            // Register DeleteScriptTool
            DeleteScriptTool deleteScriptTool = new DeleteScriptTool();
            _tools.Add(deleteScriptTool.Name, deleteScriptTool);

            // Register ClearConsoleTool
            ClearConsoleTool clearConsoleTool = new ClearConsoleTool(_consoleLogsService);
            _tools.Add(clearConsoleTool.Name, clearConsoleTool);

            // Register DeleteGameObjectTool
            DeleteGameObjectTool deleteGameObjectTool = new DeleteGameObjectTool();
            _tools.Add(deleteGameObjectTool.Name, deleteGameObjectTool);

            // Register DuplicateGameObjectTool
            DuplicateGameObjectTool duplicateGameObjectTool = new DuplicateGameObjectTool();
            _tools.Add(duplicateGameObjectTool.Name, duplicateGameObjectTool);

            // Register SetEditorStateTool
            SetEditorStateTool setEditorStateTool = new SetEditorStateTool();
            _tools.Add(setEditorStateTool.Name, setEditorStateTool);

            // Register CopyAssetTool
            CopyAssetTool copyAssetTool = new CopyAssetTool();
            _tools.Add(copyAssetTool.Name, copyAssetTool);

            // Register MoveAssetTool
            MoveAssetTool moveAssetTool = new MoveAssetTool();
            _tools.Add(moveAssetTool.Name, moveAssetTool);

            // Register DeleteAssetTool
            DeleteAssetTool deleteAssetTool = new DeleteAssetTool();
            _tools.Add(deleteAssetTool.Name, deleteAssetTool);

            // Register CreateAssetFolderTool
            CreateAssetFolderTool createAssetFolderTool = new CreateAssetFolderTool();
            _tools.Add(createAssetFolderTool.Name, createAssetFolderTool);

            // Register CreateMaterialTool
            CreateMaterialTool createMaterialTool = new CreateMaterialTool();
            _tools.Add(createMaterialTool.Name, createMaterialTool);

            // Register DestroyComponentTool
            DestroyComponentTool destroyComponentTool = new DestroyComponentTool();
            _tools.Add(destroyComponentTool.Name, destroyComponentTool);

            // Register SetGameObjectParentTool
            SetGameObjectParentTool setGameObjectParentTool = new SetGameObjectParentTool();
            _tools.Add(setGameObjectParentTool.Name, setGameObjectParentTool);

            // Register CaptureScreenshotTool
            CaptureScreenshotTool captureScreenshotTool = new CaptureScreenshotTool();
            _tools.Add(captureScreenshotTool.Name, captureScreenshotTool);

            // Register GetPerformanceStatsTool
            GetPerformanceStatsTool getPerformanceStatsTool = new GetPerformanceStatsTool();
            _tools.Add(getPerformanceStatsTool.Name, getPerformanceStatsTool);

            // Register FindMissingReferencesTool
            FindMissingReferencesTool findMissingReferencesTool = new FindMissingReferencesTool();
            _tools.Add(findMissingReferencesTool.Name, findMissingReferencesTool);

            // Register GetXrStateTool
            GetXrStateTool getXrStateTool = new GetXrStateTool();
            _tools.Add(getXrStateTool.Name, getXrStateTool);
        }
        
        /// <summary>
        /// Register all available resources
        /// </summary>
        private void RegisterResources()
        {
            // Register GetMenuItemsResource
            GetMenuItemsResource getMenuItemsResource = new GetMenuItemsResource();
            _resources.Add(getMenuItemsResource.Name, getMenuItemsResource);
            
            // Register GetConsoleLogsResource
            GetConsoleLogsResource getConsoleLogsResource = new GetConsoleLogsResource(_consoleLogsService);
            _resources.Add(getConsoleLogsResource.Name, getConsoleLogsResource);
            
            // Register GetScenesHierarchyResource
            GetScenesHierarchyResource getScenesHierarchyResource = new GetScenesHierarchyResource();
            _resources.Add(getScenesHierarchyResource.Name, getScenesHierarchyResource);
            
            // Register GetPackagesResource
            GetPackagesResource getPackagesResource = new GetPackagesResource();
            _resources.Add(getPackagesResource.Name, getPackagesResource);
            
            // Register GetAssetsResource
            GetAssetsResource getAssetsResource = new GetAssetsResource();
            _resources.Add(getAssetsResource.Name, getAssetsResource);
            
            // Register GetTestsResource
            GetTestsResource getTestsResource = new GetTestsResource(_testRunnerService);
            _resources.Add(getTestsResource.Name, getTestsResource);
            
            // Register GetGameObjectResource
            GetGameObjectResource getGameObjectResource = new GetGameObjectResource();
            _resources.Add(getGameObjectResource.Name, getGameObjectResource);

            // Register GetOpenScenesResource
            GetOpenScenesResource getOpenScenesResource = new GetOpenScenesResource();
            _resources.Add(getOpenScenesResource.Name, getOpenScenesResource);

            // Register GetEditorStateResource
            GetEditorStateResource getEditorStateResource = new GetEditorStateResource();
            _resources.Add(getEditorStateResource.Name, getEditorStateResource);

            // Register GetComponentTypesResource
            GetComponentTypesResource getComponentTypesResource = new GetComponentTypesResource();
            _resources.Add(getComponentTypesResource.Name, getComponentTypesResource);
        }
        
        /// <summary>
        /// Initialize services used by the server
        /// </summary>
        private void InitializeServices()
        {
            // Initialize the test runner service
            _testRunnerService = new TestRunnerService();
            
            // Initialize the console logs service
            _consoleLogsService = new ConsoleLogsService();
        }

        /// <summary>
        /// Handles the Unity Editor quitting event. Ensures the server is properly stopped and disposed.
        /// </summary>
        private static void OnEditorQuitting()
        {
            McpLogger.LogInfo("Editor is quitting. Ensuring server is stopped.");
            Instance.Dispose();
        }

        /// <summary>
        /// Handles the Unity Editor's 'before assembly reload' event.
        /// Stops the WebSocket server to prevent port conflicts and ensure a clean state before scripts are recompiled.
        /// </summary>
        private static void OnBeforeAssemblyReload()
        {
            if (Instance.IsListening)
            {
                Instance.StopServer();
            }
        }

        /// <summary>
        /// Handles the Unity Editor's 'after assembly reload' event.
        /// If auto-start is enabled, attempts to restart the WebSocket server if it's not already listening.
        /// This ensures the server is operational after script recompilation.
        /// </summary>
        private static void OnAfterAssemblyReload()
        {
            if (McpUnitySettings.Instance.AutoStartServer && !Instance.IsListening)
            {
                Instance.StartServer();
            }
        }

        /// <summary>
        /// Handles changes in Unity Editor's play mode state.
        /// Stops the server around each play/edit mode transition (a domain reload may occur as part of
        /// that transition) and restarts it once the new mode is fully entered, so the bridge - including
        /// tools like set_editor_state and the unity://editor-state resource - stays reachable while the
        /// Editor is in Play Mode, not just in Edit Mode. Restarting is driven by AutoStartServer OR by
        /// whether the server was actually listening right before the transition, so a server started
        /// manually (with AutoStartServer disabled) comes back after the transition instead of staying
        /// down for the rest of the session.
        /// </summary>
        /// <param name="state">The current play mode state change.</param>
        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            switch (state)
            {
                case PlayModeStateChange.ExitingEditMode:
                case PlayModeStateChange.ExitingPlayMode:
                    // About to transition play modes
                    SessionState.SetBool(WasListeningBeforePlayModeTransitionKey, Instance.IsListening);
                    if (Instance.IsListening)
                    {
                        Instance.StopServer();
                    }
                    break;
                case PlayModeStateChange.EnteredPlayMode:
                case PlayModeStateChange.EnteredEditMode:
                    // Settled into the new mode (play or edit)
                    if (!Instance.IsListening &&
                        (McpUnitySettings.Instance.AutoStartServer ||
                         SessionState.GetBool(WasListeningBeforePlayModeTransitionKey, false)))
                    {
                        Instance.StartServer();
                    }
                    break;
            }
        }
    }
}
