using Mirror;
using UnityEngine;

namespace BigWalkArchipelago.Core.Keys
{
    // The Spawn Secret Door carries its own lock away when it opens: place the key for the player.
    internal static class OpenDoorKey
    {
        private const SaveablePropName Key = SaveablePropName.bigKeyOverflow;

        // Where the lock stands while the door is shut.
        private static readonly Vector3 Doorway = new(-199.8f, 33f, -515.1f);
        private const float ReachMetres = 3f;

        internal static void Tick()
        {
            if (!NetworkServer.active || !KeyFeatures.FeaturesInPlay || !KeyFeatures.IsGranted(Key))
                return;

            var prop = GourdRegistry.FindProp(Key);
            if (prop == null || !IsCarriedToTheDoor(prop))
                return;

            var plinth = GourdRegistry.TryGetHomeFor(Key);
            if (plinth == null)
                return;

            ReceivedItemSpawner.ReleaseFromHands(prop);
            prop.ServerSetPinned(plinth);
            Plugin.Log.LogInfo($"[{nameof(OpenDoorKey)}] {Key} brought to its open door: placed in its lock.");
        }

        private static bool IsCarriedToTheDoor(Prop prop)
        {
            var players = PlayerCharacter.allPlayerCharacters;
            if (players == null)
                return false;

            foreach (var player in players)
            {
                if (player != null && player.hands != null && player.hands.heldProp == prop
                    && Vector3.Distance(player.transform.position, Doorway) < ReachMetres)
                    return true;
            }

            return false;
        }
    }
}
