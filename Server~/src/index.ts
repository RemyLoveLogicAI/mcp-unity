// Import MCP SDK components
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';
import { StdioServerTransport } from '@modelcontextprotocol/sdk/server/stdio.js';
import { McpUnity } from './unity/mcpUnity.js';
import { Logger, LogLevel } from './utils/logger.js';
import { registerMenuItemTool } from './tools/menuItemTool.js';
import { registerSelectGameObjectTool } from './tools/selectGameObjectTool.js';
import { registerAddPackageTool } from './tools/addPackageTool.js';
import { registerRunTestsTool } from './tools/runTestsTool.js';
import { registerSendConsoleLogTool } from './tools/sendConsoleLogTool.js';
import { registerGetConsoleLogsTool } from './tools/getConsoleLogsTool.js';
import { registerUpdateComponentTool } from './tools/updateComponentTool.js';
import { registerAddAssetToSceneTool } from './tools/addAssetToSceneTool.js';
import { registerUpdateGameObjectTool } from './tools/updateGameObjectTool.js';
import { registerCreateSceneTool } from './tools/createSceneTool.js';
import { registerOpenSceneTool } from './tools/openSceneTool.js';
import { registerSaveSceneTool } from './tools/saveSceneTool.js';
import { registerSetActiveSceneTool } from './tools/setActiveSceneTool.js';
import { registerUnloadSceneTool } from './tools/unloadSceneTool.js';
import { registerReadScriptTool } from './tools/readScriptTool.js';
import { registerCreateScriptTool } from './tools/createScriptTool.js';
import { registerDeleteScriptTool } from './tools/deleteScriptTool.js';
import { registerClearConsoleTool } from './tools/clearConsoleTool.js';
import { registerDeleteGameObjectTool } from './tools/deleteGameObjectTool.js';
import { registerDuplicateGameObjectTool } from './tools/duplicateGameObjectTool.js';
import { registerSetEditorStateTool } from './tools/setEditorStateTool.js';
import { registerCopyAssetTool } from './tools/copyAssetTool.js';
import { registerMoveAssetTool } from './tools/moveAssetTool.js';
import { registerDeleteAssetTool } from './tools/deleteAssetTool.js';
import { registerCreateAssetFolderTool } from './tools/createAssetFolderTool.js';
import { registerCreateMaterialTool } from './tools/createMaterialTool.js';
import { registerDestroyComponentTool } from './tools/destroyComponentTool.js';
import { registerSetGameObjectParentTool } from './tools/setGameObjectParentTool.js';
import { registerCaptureScreenshotTool } from './tools/captureScreenshotTool.js';
import { registerGetPerformanceStatsTool } from './tools/getPerformanceStatsTool.js';
import { registerFindMissingReferencesTool } from './tools/findMissingReferencesTool.js';
import { registerGetXrStateTool } from './tools/getXrStateTool.js';
import { registerGetMenuItemsResource } from './resources/getMenuItemResource.js';
import { registerGetConsoleLogsResource } from './resources/getConsoleLogsResource.js';
import { registerGetHierarchyResource } from './resources/getScenesHierarchyResource.js';
import { registerGetPackagesResource } from './resources/getPackagesResource.js';
import { registerGetAssetsResource } from './resources/getAssetsResource.js';
import { registerGetTestsResource } from './resources/getTestsResource.js';
import { registerGetGameObjectResource } from './resources/getGameObjectResource.js';
import { registerGetOpenScenesResource } from './resources/getOpenScenesResource.js';
import { registerGetEditorStateResource } from './resources/getEditorStateResource.js';
import { registerGetComponentTypesResource } from './resources/getComponentTypesResource.js';
import { registerGameObjectHandlingPrompt } from './prompts/gameobjectHandlingPrompt.js';

// Initialize loggers
const serverLogger = new Logger('Server', LogLevel.INFO);
const unityLogger = new Logger('Unity', LogLevel.INFO);
const toolLogger = new Logger('Tools', LogLevel.INFO);
const resourceLogger = new Logger('Resources', LogLevel.INFO);

// Initialize the MCP server
const server = new McpServer (
  {
    name: "MCP Unity Server",
    version: "1.0.0"
  },
  {
    capabilities: {
      tools: {},
      resources: {},
      prompts: {},
    },
  }
);

// Initialize MCP HTTP bridge with Unity editor
const mcpUnity = new McpUnity(unityLogger);

// Register all tools into the MCP server
registerMenuItemTool(server, mcpUnity, toolLogger);
registerSelectGameObjectTool(server, mcpUnity, toolLogger);
registerAddPackageTool(server, mcpUnity, toolLogger);
registerRunTestsTool(server, mcpUnity, toolLogger);
registerSendConsoleLogTool(server, mcpUnity, toolLogger);
registerGetConsoleLogsTool(server, mcpUnity, toolLogger);
registerUpdateComponentTool(server, mcpUnity, toolLogger);
registerAddAssetToSceneTool(server, mcpUnity, toolLogger);
registerUpdateGameObjectTool(server, mcpUnity, toolLogger);
registerCreateSceneTool(server, mcpUnity, toolLogger);
registerOpenSceneTool(server, mcpUnity, toolLogger);
registerSaveSceneTool(server, mcpUnity, toolLogger);
registerSetActiveSceneTool(server, mcpUnity, toolLogger);
registerUnloadSceneTool(server, mcpUnity, toolLogger);
registerReadScriptTool(server, mcpUnity, toolLogger);
registerCreateScriptTool(server, mcpUnity, toolLogger);
registerDeleteScriptTool(server, mcpUnity, toolLogger);
registerClearConsoleTool(server, mcpUnity, toolLogger);
registerDeleteGameObjectTool(server, mcpUnity, toolLogger);
registerDuplicateGameObjectTool(server, mcpUnity, toolLogger);
registerSetEditorStateTool(server, mcpUnity, toolLogger);
registerCopyAssetTool(server, mcpUnity, toolLogger);
registerMoveAssetTool(server, mcpUnity, toolLogger);
registerDeleteAssetTool(server, mcpUnity, toolLogger);
registerCreateAssetFolderTool(server, mcpUnity, toolLogger);
registerCreateMaterialTool(server, mcpUnity, toolLogger);
registerDestroyComponentTool(server, mcpUnity, toolLogger);
registerSetGameObjectParentTool(server, mcpUnity, toolLogger);
registerCaptureScreenshotTool(server, mcpUnity, toolLogger);
registerGetPerformanceStatsTool(server, mcpUnity, toolLogger);
registerFindMissingReferencesTool(server, mcpUnity, toolLogger);
registerGetXrStateTool(server, mcpUnity, toolLogger);

// Register all resources into the MCP server
registerGetTestsResource(server, mcpUnity, resourceLogger);
registerGetGameObjectResource(server, mcpUnity, resourceLogger);
registerGetMenuItemsResource(server, mcpUnity, resourceLogger);
registerGetConsoleLogsResource(server, mcpUnity, resourceLogger);
registerGetHierarchyResource(server, mcpUnity, resourceLogger);
registerGetPackagesResource(server, mcpUnity, resourceLogger);
registerGetAssetsResource(server, mcpUnity, resourceLogger);
registerGetOpenScenesResource(server, mcpUnity, resourceLogger);
registerGetEditorStateResource(server, mcpUnity, resourceLogger);
registerGetComponentTypesResource(server, mcpUnity, resourceLogger);

// Register all prompts into the MCP server
registerGameObjectHandlingPrompt(server);

// Server startup function
async function startServer() {
  try {
    // Initialize STDIO transport for MCP client communication
    const stdioTransport = new StdioServerTransport();
    
    // Connect the server to the transport
    await server.connect(stdioTransport);

    serverLogger.info('MCP Server started');
    
    // Get the client name from the MCP server
    const clientName = server.server.getClientVersion()?.name || 'Unknown MCP Client';
    serverLogger.info(`Connected MCP client: ${clientName}`);
    
    // Start Unity Bridge connection with client name in headers
    await mcpUnity.start(clientName);
    
  } catch (error) {
    serverLogger.error('Failed to start server', error);
    process.exit(1);
  }
}

// Start the server
startServer();

// Handle shutdown
process.on('SIGINT', async () => {
  serverLogger.info('Shutting down...');
  await mcpUnity.stop();
  process.exit(0);
});

// Handle uncaught exceptions
process.on('uncaughtException', (error) => {
  serverLogger.error('Uncaught exception', error);
});

// Handle unhandled promise rejections
process.on('unhandledRejection', (reason) => {
  serverLogger.error('Unhandled rejection', reason);
});
