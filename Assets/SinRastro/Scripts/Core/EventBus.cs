using System;
using UnityEngine;

namespace SinRastro.Core
{
    public static class EventBus
    {
        public static event Action<string> SceneEntered;
        public static event Action<string> SceneLeaving;
        public static event Action<int> SlotSaved;
        public static event Action<int> SlotLoaded;

        internal static void PublishSceneEntered(string path) => SceneEntered?.Invoke(path);
        internal static void PublishSceneLeaving(string path) => SceneLeaving?.Invoke(path);
        internal static void PublishSlotSaved(int slot) => SlotSaved?.Invoke(slot);
        internal static void PublishSlotLoaded(int slot) => SlotLoaded?.Invoke(slot);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            SceneEntered = null;
            SceneLeaving = null;
            SlotSaved = null;
            SlotLoaded = null;
        }
    }
}
