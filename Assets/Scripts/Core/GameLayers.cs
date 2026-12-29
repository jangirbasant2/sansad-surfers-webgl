using UnityEngine;

namespace SansadSurfers.Core
{
    public static class GameLayers
    {
        public const int Default = 0;
        public const int Player = 8;
        public const int Train = 9;
        public const int Barrier = 10;
        public const int Ramp = 11;
        public const int Coin = 12;
        public const int Powerup = 13;
        public const int Environment = 14;
        public const int TrafficDecor = 15;

        public const string TagPlayer = "Player";
        public const string TagTrain = "Train";
        public const string TagBarrier = "Barrier";
        public const string TagCoin = "Coin";
        public const string TagPowerup = "Powerup";
        public const string TagRamp = "Ramp";

        public static int ObstacleMask =>
            (1 << Train) | (1 << Barrier) | (1 << Default);

        public static int SupportMask =>
            (1 << Train) | (1 << Ramp) | (1 << Default);

        public static int CollectibleMask =>
            (1 << Coin) | (1 << Powerup) | (1 << Default);

        public static void ConfigureRuntimeCollisionMatrix()
        {
            Physics.queriesHitTriggers = true;

            int[] playerTargets = { Train, Barrier, Ramp, Coin, Powerup };
            for (int a = Player; a <= TrafficDecor; a++)
            {
                for (int b = a; b <= TrafficDecor; b++)
                {
                    bool collide = false;
                    if (a == Player)
                    {
                        for (int k = 0; k < playerTargets.Length; k++)
                        {
                            if (b == playerTargets[k]) { collide = true; break; }
                        }
                    }
                    Physics.IgnoreLayerCollision(a, b, !collide);
                }
            }
        }

        public static void SetLayerRecursive(GameObject root, int layer)
        {
            if (root == null) return;
            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
        }

        public static void TrySetTag(GameObject go, string tagName)
        {
            if (go == null || string.IsNullOrEmpty(tagName)) return;
            try
            {
                go.tag = tagName;
            }
            catch
            {
                // Ignore if tag has not been registered yet in isolated unit test scene
            }
        }
    }
}
