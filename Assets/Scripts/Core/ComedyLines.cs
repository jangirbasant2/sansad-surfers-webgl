using UnityEngine;

namespace SansadSurfers.Core
{
    public static class ComedyLines
    {
        private static readonly string[][] Headlines =
        {
            new[] { "TRAIN WON THE DEBATE!", "EXPRESS FILES A COMPLAINT!", "PLATFORM DECLARES A DRAW!" },
            new[] { "BARRIER GETS THE LAST WORD!", "RUNNER TAKES A BALLOTPAPER TUMBLE!", "TRACKSIDE SOMERSAULT SESSION!" },
            new[] { "GANTRY CALLS FOR A HEAD COUNT!", "HEADLINE MEETS HEADROOM!", "LOW ROOF, HIGH DRAMA!" },
            new[] { "WHISTLE WINS THE FLOOR!", "GUARD REQUESTS A TIME OUT!", "SURRENDER MOTION PASSED!" },
            new[] { "AUTO SAYS PEEP PEEP!", "SHIELD TAKES A TEA BREAK!", "MARIGOLD EXIT!" }
        };
        private static readonly string[] AmbientLines =
        {
            "STATION NOTICE: CHAI ON A BREAK",
            "NEXT STOP: PLATFORM PE CHARCHA",
            "ANNOUNCEMENT: WHISTLE KI BAARI",
            "THE DAILY JUMLA: CHAPPAL FOUND"
        };

        public static string Headline(DeathCause cause)
        {
            var lines = Headlines[Mathf.Clamp((int)cause, 0, Headlines.Length - 1)];
            return "BREAKING NEWS: " + lines[Random.Range(0, lines.Length)];
        }

        public static string Ambient() => AmbientLines[Random.Range(0, AmbientLines.Length)];
    }
}
