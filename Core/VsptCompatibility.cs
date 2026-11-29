using System;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace OptiTime
{
    /// <summary>
    /// Detects VSPT: Path Tracing (VsRtx), either via its ahead-of-time VintagestoryLib.dll
    /// patch or via the enabled "vspt" mod. Even when the mod zip is removed from Mods, a
    /// patched VintagestoryLib.dll keeps altered signatures and hooks active on disk.
    /// </summary>
    public static class VsptCompatibility
    {
        private const string VsptModId = "vspt";
        private static readonly string[] PatchedEngineTypeNames =
        {
            "VsRtx.Engine.RtxSeams",
            "VsRtx.Engine.RtxHookVersion",
            "VsRtx.Engine.RtxPlatformSites"
        };

        public static bool IsPatchedEngine { get; private set; }
        public static bool IsModLoaded { get; private set; }
        public static bool IsDetected => IsPatchedEngine || IsModLoaded;

        public static bool Detect(ICoreAPI api = null)
        {
            IsPatchedEngine = HasPatchedEngineTypes(typeof(ClientMain).Assembly);
            IsModLoaded = IsVsptModEnabled(api);
            return IsDetected;
        }

        internal static bool HasPatchedEngineTypes(Assembly engineAssembly)
        {
            if (engineAssembly == null)
            {
                return false;
            }

            try
            {
                foreach (string typeName in PatchedEngineTypeNames)
                {
                    if (engineAssembly.GetType(typeName, false) != null)
                    {
                        return true;
                    }
                }
            }
            catch
            {
                // Fail safe to false when inspecting a broken or partial assembly.
            }

            return false;
        }

        internal static bool IsVsptModEnabled(ICoreAPI api)
        {
            try
            {
                return api?.ModLoader?.IsModEnabled(VsptModId) == true;
            }
            catch
            {
                return false;
            }
        }

        internal static void Reset()
        {
            IsPatchedEngine = false;
            IsModLoaded = false;
        }
    }
}
