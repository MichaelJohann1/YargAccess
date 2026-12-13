using System;
using YARG.Core.Chart;

namespace YargAccess
{
    // How far ahead of a note its sound plays: Look-ahead, or Drums Look-ahead for drums and vocal
    // percussion, in milliseconds of real time (user, 2026-12-12: milliseconds again, no note values).
    // Real time, so a slowed song keeps the same reaction time.
    public static class CueLead
    {
        public static int Ms(bool drums)
        {
            var d = drums ? ModSettings.DrumLookAhead : ModSettings.LookAhead;
            int ms;
            return d != null && int.TryParse(d.Value, out ms) && ms > 0 ? ms : (drums ? 200 : 300);
        }

        // Changes when the setting changes, so the sounds are scheduled again.
        public static string Key(bool drums) { return Ms(drums).ToString(); }

        // For the log, in English.
        public static string Describe(bool drums) { return Ms(drums) + " ms"; }

        // The lead in real seconds.
        public static double NominalSeconds(bool drums) { return Ms(drums) / 1000.0; }

        // Song seconds before song time `time` at which its sound plays: the real-time lead times the
        // song speed. `sync` and `time` are unused; the signature is kept for the callers.
        public static double Before(SyncTrack sync, bool drums, double time, double speed)
        {
            return NominalSeconds(drums) * (speed > 0 ? speed : 1.0);
        }

        // The hit bar riser lasts as long as the lead in real time.
        public static double RiserSeconds(double songLead, double speed)
        {
            return Math.Round(songLead / (speed > 0 ? speed : 1.0), 2);
        }
    }
}
