using System;
using System.Reflection;

namespace CompanionRoleplay
{
    public static class SomaticBridge
    {
        private static bool _initialized;
        private static MethodInfo _canFollowMethod;
        private static MethodInfo _isFollowingMethod;
        private static MethodInfo _toggleFollowMethod;
        private static MethodInfo _stopFollowingMethod;

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = asm.GetType("CompanionEmotionsMod.FollowManager")
                         ?? asm.GetType("CompanionSomatic.FollowManager");

                if (type != null)
                {
                    _canFollowMethod = type.GetMethod("CanFollow", BindingFlags.Public | BindingFlags.Static);
                    _isFollowingMethod = type.GetMethod("IsFollowing", BindingFlags.Public | BindingFlags.Static);
                    _toggleFollowMethod = type.GetMethod("ToggleFollow", BindingFlags.Public | BindingFlags.Static);
                    _stopFollowingMethod = type.GetMethod("StopFollowing", BindingFlags.Public | BindingFlags.Static);
                    Plugin.Log?.LogInfo($"[SomaticBridge] Подключено к {type.FullName}");
                    break;
                }
            }
        }

        public static bool CanFollow(Companion comp)
        {
            EnsureInitialized();
            if (_canFollowMethod == null || comp == null) return false;
            return (bool)_canFollowMethod.Invoke(null, new object[] { comp });
        }

        public static bool IsFollowing(Companion comp)
        {
            EnsureInitialized();
            if (_isFollowingMethod == null || comp == null) return false;
            return (bool)_isFollowingMethod.Invoke(null, new object[] { comp });
        }

        public static void ToggleFollow(Companion comp)
        {
            EnsureInitialized();
            if (_toggleFollowMethod == null || comp == null) return;
            _toggleFollowMethod.Invoke(null, new object[] { comp });
        }

        public static void StopFollowing(Companion comp)
        {
            EnsureInitialized();
            if (_stopFollowingMethod == null || comp == null) return;
            _stopFollowingMethod.Invoke(null, new object[] { comp });
        }
    }
}
