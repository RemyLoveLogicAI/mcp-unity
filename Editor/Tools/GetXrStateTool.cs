using UnityEngine;
using UnityEngine.XR;
using Newtonsoft.Json.Linq;
#if MCPUNITY_XR_HANDS
using System.Collections.Generic;
using UnityEngine.XR.Hands;
#endif

namespace McpUnity.Tools
{
    /// <summary>
    /// Tool for reading live XR headset and controller pose/input, plus hand-tracking joint
    /// poses when the com.unity.xr.hands package is installed and hands are actively tracked.
    /// Uses Unity's built-in UnityEngine.XR InputDevices API, so it needs no package to report
    /// head/controller data - it works with any active OpenXR/Oculus runtime (e.g. a Meta Quest
    /// connected via Link/Air Link while the Editor is in Play Mode, or the XR Device Simulator).
    /// </summary>
    public class GetXrStateTool : McpToolBase
    {
        public GetXrStateTool()
        {
            Name = "get_xr_state";
            Description = "Reads live XR headset and controller pose/input (position, rotation, " +
                "buttons, triggers, thumbstick) via Unity's built-in XR input API, plus " +
                "hand-tracking joint poses when the com.unity.xr.hands package is installed and " +
                "hands are actively tracked. Requires the headset to actually be tracking - e.g. a " +
                "Meta Quest connected via Link/Air Link while the Editor is in Play Mode, or " +
                "Unity's XR Device Simulator. Reports isTracked/available as false rather than " +
                "fabricating data when nothing is tracking";
        }

        public override JObject Execute(JObject parameters)
        {
            JObject head = ReadNode(XRNode.Head, includeButtons: false);
            JObject controllers = new JObject
            {
                ["left"] = ReadNode(XRNode.LeftHand, includeButtons: true),
                ["right"] = ReadNode(XRNode.RightHand, includeButtons: true)
            };
            JObject handTracking = ReadHandTracking();

            bool anyTracked = (bool)head["isTracked"]
                || (bool)controllers["left"]["isTracked"]
                || (bool)controllers["right"]["isTracked"];

            string message = anyTracked
                ? "Read live XR state - see isTracked/available on each section for what's actually tracking right now"
                : "No XR device is currently tracking (headset not connected/active, or the Editor " +
                    "isn't in Play Mode with Quest Link/Air Link or the XR Device Simulator running)";

            return new JObject
            {
                ["success"] = true,
                ["type"] = "text",
                ["message"] = message,
                ["head"] = head,
                ["controllers"] = controllers,
                ["handTracking"] = handTracking
            };
        }

        /// <summary>
        /// Reads pose (and, for hands, button/axis input) for one XR node. Missing features or an
        /// untracked/absent device report isTracked:false rather than throwing or fabricating data.
        /// </summary>
        private static JObject ReadNode(XRNode node, bool includeButtons)
        {
            InputDevice device = InputDevices.GetDeviceAtXRNode(node);

            bool isTracked = device.isValid
                && device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked)
                && tracked;

            JObject result = new JObject { ["isTracked"] = isTracked };

            if (!isTracked)
            {
                return result;
            }

            if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
            {
                result["position"] = Vector3ToJObject(position);
            }

            if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
            {
                result["rotation"] = QuaternionToJObject(rotation);
            }

            if (!includeButtons)
            {
                return result;
            }

            if (device.TryGetFeatureValue(CommonUsages.primaryButton, out bool primaryButton))
            {
                result["primaryButton"] = primaryButton;
            }

            if (device.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondaryButton))
            {
                result["secondaryButton"] = secondaryButton;
            }

            if (device.TryGetFeatureValue(CommonUsages.menuButton, out bool menuButton))
            {
                result["menuButton"] = menuButton;
            }

            if (device.TryGetFeatureValue(CommonUsages.trigger, out float trigger))
            {
                result["trigger"] = trigger;
            }

            if (device.TryGetFeatureValue(CommonUsages.grip, out float grip))
            {
                result["grip"] = grip;
            }

            if (device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 thumbstick))
            {
                result["thumbstick"] = new JObject { ["x"] = thumbstick.x, ["y"] = thumbstick.y };
            }

            return result;
        }

        private static JObject ReadHandTracking()
        {
#if MCPUNITY_XR_HANDS
            List<XRHandSubsystem> subsystems = new List<XRHandSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            XRHandSubsystem handSubsystem = subsystems.Count > 0 ? subsystems[0] : null;

            if (handSubsystem == null)
            {
                return new JObject { ["available"] = false };
            }

            return new JObject
            {
                ["available"] = true,
                ["left"] = ReadHand(handSubsystem.leftHand),
                ["right"] = ReadHand(handSubsystem.rightHand)
            };
#else
            return new JObject
            {
                ["available"] = false,
                ["note"] = "The com.unity.xr.hands package isn't installed - install it to get hand-tracking joint data"
            };
#endif
        }

#if MCPUNITY_XR_HANDS
        private static JObject ReadHand(XRHand hand)
        {
            if (!hand.isTracked)
            {
                return new JObject { ["isTracked"] = false };
            }

            JArray joints = new JArray();
            foreach (XRHandJointID jointId in System.Enum.GetValues(typeof(XRHandJointID)))
            {
                if (jointId == XRHandJointID.Invalid
                    || jointId == XRHandJointID.BeginMarker
                    || jointId == XRHandJointID.EndMarker)
                {
                    continue;
                }

                XRHandJoint joint = hand.GetJoint(jointId);
                if (!joint.TryGetPose(out Pose pose))
                {
                    continue;
                }

                joints.Add(new JObject
                {
                    ["id"] = jointId.ToString(),
                    ["position"] = Vector3ToJObject(pose.position),
                    ["rotation"] = QuaternionToJObject(pose.rotation)
                });
            }

            return new JObject
            {
                ["isTracked"] = true,
                ["joints"] = joints
            };
        }
#endif

        private static JObject Vector3ToJObject(Vector3 vector)
        {
            return new JObject { ["x"] = vector.x, ["y"] = vector.y, ["z"] = vector.z };
        }

        private static JObject QuaternionToJObject(Quaternion quaternion)
        {
            return new JObject
            {
                ["x"] = quaternion.x,
                ["y"] = quaternion.y,
                ["z"] = quaternion.z,
                ["w"] = quaternion.w
            };
        }
    }
}
