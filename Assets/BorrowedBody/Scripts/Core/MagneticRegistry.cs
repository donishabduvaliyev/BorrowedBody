using System.Collections.Generic;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Zero-allocation runtime registry for active IMagnetic targets in the loaded world scene.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MagneticRegistry
    {
        private static readonly List<IMagnetic> s_Targets = new List<IMagnetic>(32);

        public static IReadOnlyList<IMagnetic> Targets => s_Targets;

        public static void Register(IMagnetic target)
        {
            if (target == null || s_Targets.Contains(target))
                return;
            s_Targets.Add(target);
        }

        public static void Unregister(IMagnetic target)
        {
            if (target == null)
                return;
            s_Targets.Remove(target);
        }

        public static void Clear()
        {
            s_Targets.Clear();
        }
    }
}
