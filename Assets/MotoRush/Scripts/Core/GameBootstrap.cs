// =============================================================================
// GameBootstrap.cs
// Starts the game automatically when you press Play in ANY scene
// (no manual scene setup needed): it creates the GameManager, which builds
// the whole world with code.
// =============================================================================
using UnityEngine;

namespace MotoRush.Core
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (UnityCompat.FindFirst<GameManager>() != null) return; // already in the scene
            new GameObject("MotoRush_GameManager").AddComponent<GameManager>();
        }
    }
}
