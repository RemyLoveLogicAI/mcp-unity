using System;
using System.Collections.Generic;
using UnityEngine;

namespace McpUnity.Tools
{
    /// <summary>
    /// One tracked hand joint's pose, as reported by an optional hand-tracking reader.
    /// </summary>
    public sealed class XrHandJointData
    {
        public string Id;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    /// <summary>
    /// One hand's tracking state and, when tracked, its joint poses.
    /// </summary>
    public sealed class XrHandData
    {
        public bool IsTracked;
        public List<XrHandJointData> Joints = new List<XrHandJointData>();
    }

    /// <summary>
    /// Both hands' state at the moment of the read.
    /// </summary>
    public sealed class XrHandsSnapshot
    {
        public XrHandData Left;
        public XrHandData Right;
    }

    /// <summary>
    /// Hook for hand-tracking joint data. Stays null unless the optional McpUnity.Editor.XRHands
    /// assembly is compiled, which only happens when com.unity.xr.hands is installed - keeping
    /// every reference to that package out of this assembly, so it compiles without it.
    /// </summary>
    public static class XrHandTrackingProvider
    {
        /// <summary>
        /// Returns the current hand snapshot, or null if no hand-tracking subsystem is running.
        /// </summary>
        public static Func<XrHandsSnapshot> Read;
    }
}
