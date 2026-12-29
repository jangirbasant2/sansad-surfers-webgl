using System;

namespace SansadSurfers.Core
{
    public enum GameState
    {
        Title = 0,
        Playing = 1,
        Paused = 2,
        Ended = 3
    }

    public enum DeathCause
    {
        FrontTrain,
        LowBarrier,
        OverheadGantry,
        GuardCatch,
        AutoShield
    }

    public enum CharacterId
    {
        MitraRunner = 0,
        PadyatraPal = 1,
        MegaSeth = 2,
        MufflerUncle = 3,
        ChaiBhaiya = 4
    }

    public enum PowerUpType
    {
        None = 0,
        VoteMagnet = 1,
        PushpakKettle = 2,
        JumlaSprings = 3,
        ExitPoll2x = 4,
        FlyingAuto = 5
    }

    public enum TrainVariant
    {
        VandeBharatBlue = 0,
        VandeBharatSaffron = 1,
        ICFBlue = 2,
        RajdhaniLHB = 3,
        MumbaiLocal = 4
    }

    public enum ObstacleKind
    {
        TrainFrontFatal = 0,
        TrainSideStumble = 1,
        TrainRoofWalkable = 2,
        RampSlope = 3,
        BarrierLowJump = 4,
        BarrierHighRoll = 5
    }

    [Serializable]
    public struct CharacterSpec
    {
        public CharacterId id;
        public string displayName;
        public int unlockCost;
        public string bio;
        public string prefabName;

        public static readonly CharacterSpec[] Roster = new CharacterSpec[]
        {
            new CharacterSpec
            {
                id = CharacterId.MitraRunner,
                displayName = "Mitra Runner",
                unlockCost = 0,
                bio = "Always ready for a high-speed rail yatra — zero stops, maximum photo-ops!",
                prefabName = "Char_MitraRunner"
            },
            new CharacterSpec
            {
                id = CharacterId.PadyatraPal,
                displayName = "Padyatra Pal",
                unlockCost = 150,
                bio = "Walked 3,000 km for fitness; now sprinting the express track!",
                prefabName = "Char_PadyatraPal"
            },
            new CharacterSpec
            {
                id = CharacterId.MegaSeth,
                displayName = "Mega Seth",
                unlockCost = 350,
                bio = "Buying every railway platform one Kursi Coin at a time!",
                prefabName = "Char_MegaSeth"
            },
            new CharacterSpec
            {
                id = CharacterId.MufflerUncle,
                displayName = "Muffler Uncle",
                unlockCost = 600,
                bio = "Wrapped up warm and running strictly on common-man energy!",
                prefabName = "Char_MufflerUncle"
            },
            new CharacterSpec
            {
                id = CharacterId.ChaiBhaiya,
                displayName = "Chai Bhaiya",
                unlockCost = 900,
                bio = "Hot masala chai delivered to your moving Vande Bharat roof in 3 seconds!",
                prefabName = "Char_ChaiBhaiya"
            }
        };

        public static CharacterSpec Get(CharacterId id)
        {
            int idx = (int)id;
            if (idx < 0 || idx >= Roster.Length) return Roster[0];
            return Roster[idx];
        }
    }
}
