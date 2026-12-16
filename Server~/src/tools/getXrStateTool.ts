import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';
import { McpUnityError, ErrorType } from '../utils/errors.js';
import { CallToolResult } from '@modelcontextprotocol/sdk/types.js';

const toolName = 'get_xr_state';
const toolDescription = "Reads live XR headset and controller pose/input (position, rotation, buttons, " +
  "triggers, thumbstick) via Unity's built-in XR input API, plus hand-tracking joint poses when the " +
  'com.unity.xr.hands package is installed and hands are actively tracked. Requires the headset to ' +
  'actually be tracking - e.g. a Meta Quest connected via Link/Air Link while the Editor is in Play ' +
  "Mode, or Unity's XR Device Simulator. Reports isTracked/available as false rather than " +
  'fabricating data when nothing is tracking. All poses are relative to the XR tracking origin, ' +
  "not Unity world space - transform them by the scene's XR Origin to get world positions";
const paramsSchema = z.object({});

/**
 * Creates and registers the Get XR State tool with the MCP server
 * This tool allows reading live XR headset, controller, and hand-tracking state from Unity
 *
 * @param server The MCP server instance to register with
 * @param mcpUnity The McpUnity instance to communicate with Unity
 * @param logger The logger instance for diagnostic information
 */
export function registerGetXrStateTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
  logger.info(`Registering tool: ${toolName}`);

  server.tool(
    toolName,
    toolDescription,
    paramsSchema.shape,
    async () => {
      try {
        logger.info(`Executing tool: ${toolName}`);
        const result = await toolHandler(mcpUnity);
        logger.info(`Tool execution successful: ${toolName}`);
        return result;
      } catch (error) {
        logger.error(`Tool execution failed: ${toolName}`, error);
        throw error;
      }
    }
  );
}

/**
 * Handles reading XR state from Unity
 *
 * @param mcpUnity The McpUnity instance to communicate with Unity
 * @returns A promise that resolves to the tool execution result
 * @throws McpUnityError if the request to Unity fails
 */
async function toolHandler(mcpUnity: McpUnity): Promise<CallToolResult> {
  const response = await mcpUnity.sendRequest({
    method: toolName,
    params: {}
  });

  if (!response.success) {
    throw new McpUnityError(
      ErrorType.TOOL_EXECUTION,
      response.message || 'Failed to read XR state'
    );
  }

  return {
    content: [{
      type: 'text',
      text: JSON.stringify({
        message: response.message,
        head: response.head,
        controllers: response.controllers,
        handTracking: response.handTracking
      }, null, 2)
    }]
  };
}
