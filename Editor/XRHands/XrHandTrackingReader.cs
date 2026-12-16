using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace McpUnity.Tools
{
    /// <summary>
    /// Reads hand-tracking joint poses from the com.unity.xr.hands package and hands them to
    /// GetXrStateTool through XrHandTrackingProvider. Lives in its own assembly, which Unity only
    /// compiles when that package is installed (see the asmdef's defineConstraints), so the main
    /// McpUnity.Editor assembly never references the package.
    /// </summary>
    internal static class XrHandTrackingReader
    {
        [InitializeOnLoadMethod]
        private static void Register()
        {
            XrHandTrackingProvider.Register(Read);
        }

        private static XrHandsSnapshot Read()
        {
            List<XRHandSubsystem> subsystems = new List<XRHandSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);

            foreach (XRHandSubsystem subsystem in subsystems)
            {
                if (subsystem.running)
                {
                    return new XrHandsSnapshot
                    {
                        Left = ReadHand(subsystem.leftHand),
                        Right = ReadHand(subsystem.rightHand)
                    };
                }
            }

            return null;
        }

        private static XrHandData ReadHand(XRHand hand)
        {
            XrHandData data = new XrHandData { IsTracked = hand.isTracked };
            if (!data.IsTracked)
            {
                return data;
            }

            // Iterate by index rather than comparing against the BeginMarker/EndMarker members:
            // the package documents that casting BeginMarker to an integer doesn't give a correct
            // start, and it can share a value with Wrist, so an equality check against it would
            // silently drop the wrist.
            for (int i = XRHandJointID.BeginMarker.ToIndex(); i < XRHandJointID.EndMarker.ToIndex(); i++)
            {
                XRHandJointID jointId = XRHandJointIDUtility.FromIndex(i);
                if (!hand.GetJoint(jointId).TryGetPose(out Pose pose))
                {
                    continue;
                }

                data.Joints.Add(new XrHandJointData
                {
                    Id = NameOf(jointId),
                    Position = pose.position,
                    Rotation = pose.rotation
                });
            }

            return data;
        }

        /// <summary>
        /// Enum.ToString can return either alias when two members share a value, so name the
        /// wrist explicitly instead of risking it being labelled with the marker's name.
        /// </summary>
        private static string NameOf(XRHandJointID jointId)
        {
            return jointId == XRHandJointID.Wrist ? "Wrist" : jointId.ToString();
        }
    }
}
