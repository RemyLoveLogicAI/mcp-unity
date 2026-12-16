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
    /// Hook for hand-tracking joint data. Nothing is registered unless the optional
    /// McpUnity.Editor.XRHands assembly is compiled, which only happens when com.unity.xr.hands is
    /// installed - keeping every reference to that package out of this assembly, so it compiles
    /// without it.
    /// </summary>
    public static class XrHandTrackingProvider
    {
        private static Func<XrHandsSnapshot> _reader;

        /// <summary>
        /// True once a hand-tracking reader has registered itself, i.e. the hands package is installed.
        /// </summary>
        public static bool IsRegistered => _reader != null;

        /// <summary>
        /// Registers the function that reads the current hand snapshot.
        /// </summary>
        public static void Register(Func<XrHandsSnapshot> reader)
        {
            _reader = reader;
        }

        /// <summary>
        /// Returns the current hand snapshot, or null if nothing is registered or no hand-tracking
        /// subsystem is running.
        /// </summary>
        public static XrHandsSnapshot Read()
        {
            return _reader?.Invoke();
        }
    }
}
