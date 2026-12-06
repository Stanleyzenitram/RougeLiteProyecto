using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Keeps track of meshes, materials, textures and profiles generated at runtime
    /// so they can be released when the demo is torn down.
    /// </summary>
    public static class DemoAssets
    {
        private static readonly List<Object> Tracked = new List<Object>();

        public static T Track<T>(T asset) where T : Object
        {
            if (asset != null && !Tracked.Contains(asset))
                Tracked.Add(asset);
            return asset;
        }

        public static void Release(Object asset)
        {
            if (asset == null)
                return;
            Tracked.Remove(asset);
            SafeDestroy(asset);
        }

        public static void DisposeAll()
        {
            for (int i = Tracked.Count - 1; i >= 0; i--)
            {
                if (Tracked[i] != null)
                    SafeDestroy(Tracked[i]);
            }
            Tracked.Clear();
        }

        public static void SafeDestroy(Object obj)
        {
            if (obj == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(obj);
            else
                Object.DestroyImmediate(obj);
        }
    }
}
