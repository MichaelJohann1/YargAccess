using System.Text.RegularExpressions;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace YargAccess
{
    public static class Keys
    {
        public enum Device { Keyboard, Gamepad, Guitar }

        public static Device Current => InputDriver.LastDevice;

        static string Pick(string keyboard, string pad, string guitar)
        {
            switch (Current)
            {
                case Device.Gamepad: return pad;
                case Device.Guitar: return guitar;
                default: return keyboard;
            }
        }

        public static string Ok => Pick(Loc.T("Enter"), Pad("A"), Loc.T("Green"));
        public static string Back => Pick(Loc.T("Escape"), Pad("B"), Loc.T("Red"));
        public static string UpDown => Pick(Loc.T("Up and Down"), Loc.T("D-pad up and down"), Loc.T("Strum up and down"));
        public static string LeftRight => Pick(Loc.T("Left and Right"), Loc.T("D-pad left and right"), Loc.T("D-pad left and right"));
        public static string Tabs => Pick(Loc.T("Tab and Shift+Tab"), PadText(Loc.T("LB and RB")), Loc.T("Yellow and Orange"));
        public static string ReviewHint => Pick(Loc.T("left and right brackets to move through them, backslash for all"),
            Loc.T("right stick left and right to move through them, right stick down for all"),
            Loc.T("hold Select and press Yellow or Blue to move through them, Select and Green for all"));

        public static string Finish => Pick(Loc.T("Escape"), PadText(Loc.T("Start")), Loc.T("Start"));

        // A colour action's name (Green, Red, Yellow, Blue, Orange) in YARG's language; any other name as given.
        public static string Color(string english)
        {
            switch (english)
            {
                case "Green":  return Loc.T("Green");
                case "Red":    return Loc.T("Red");
                case "Yellow": return Loc.T("Yellow");
                case "Blue":   return Loc.T("Blue");
                case "Orange": return Loc.T("Orange");
                default:       return english;
            }
        }

        // PlayStation pads (DualShock 3 / 4, DualSense) by their own button names: Cross, Circle, Square,
        // Triangle, L1 / R1, L2 / R2, Create (PS5) / Share (PS4) / Select (PS3), Options. The mod's text
        // names Xbox buttons; Pad and PadText swap them when the pad (the given one, else the one used
        // last) is a PlayStation pad. Other pads keep the Xbox names.
        public static bool PlayStation(InputDevice d = null)
        {
            if (d == null) d = Gamepad.current;
            return d is DualShockGamepad;
        }

        public static string Pad(string xbox, InputDevice d = null)
        {
            if (d == null) d = Gamepad.current;
            if (!(d is DualShockGamepad)) return xbox;
            switch (xbox)
            {
                case "A": return Loc.T("Cross");
                case "B": return Loc.T("Circle");
                case "X": return Loc.T("Square");
                case "Y": return Loc.T("Triangle");
                case "LB": return "L1";
                case "RB": return "R1";
                case "LT": return "L2";
                case "RT": return "R2";
                case "View":
                    if (d is DualSenseGamepadHID) return Loc.T("Create");
                    if (d is DualShock3GamepadHID) return "Select";
                    return Loc.T("Share");
                case "Menu":
                case "Start":
                    return d is DualShock3GamepadHID ? "Start" : Loc.T("Options");
                default: return xbox;
            }
        }

        // Swaps the Xbox button names in a line of pad text. A, B, X and Y are swapped only where they
        // stand alone, and not "A" before a lower-case word (the article, "A tap of View") or in
        // "Play A Show"; force swaps every lone A too, for text where A is always the button.
        // Word edges are Latin letters and digits only, so "LTを押す" in Japanese still matches.
        static readonly Regex _padWords = new Regex(@"(?<![A-Za-z0-9À-ɏ'-])(LB|RB|LT|RT|View|Start)(?![A-Za-z0-9À-ɏ'-])");
        static readonly Regex _padBumpers = new Regex(@"\b(left|right) bumper\b", RegexOptions.IgnoreCase);
        static readonly Regex _padLetters = new Regex(@"(?<![A-Za-z0-9À-ɏ'-])(?<!Play )(A(?! \p{Ll})|B|X|Y)(?![A-Za-z0-9À-ɏ'-])");
        static readonly Regex _padLettersForce = new Regex(@"(?<![A-Za-z0-9À-ɏ'-])(A|B|X|Y)(?![A-Za-z0-9À-ɏ'-])");

        public static string PadText(string s, InputDevice d = null, bool force = false)
        {
            if (string.IsNullOrEmpty(s) || !PlayStation(d)) return s;
            s = _padBumpers.Replace(s, m => m.Groups[1].Value.ToLowerInvariant() == "left" ? "L1" : "R1");
            s = _padWords.Replace(s, m => Pad(m.Value, d));
            return (force ? _padLettersForce : _padLetters).Replace(s, m => Pad(m.Value, d));
        }

        public static string Pos(int index, int count)
        {
            if (count <= 1 || index < 0 || !ModSettings.ReadPosition.Value) return "";
            return Loc.F(", {0} of {1}", index + 1, count);
        }

        public static string Role(string role)
        {
            if (string.IsNullOrEmpty(role) || !ModSettings.ReadRoles.Value) return "";
            return ", " + RoleWord(role);
        }

        public static string RoleThen(string role, string value)
        {
            if (!ModSettings.ReadRoles.Value) return value ?? "";
            return string.IsNullOrEmpty(value) ? RoleWord(role) : RoleWord(role) + ", " + value;
        }

        // The role words callers pass in English, translated here (each one a literal so it is listed
        // for translators). A word not listed is spoken as given.
        static string RoleWord(string role)
        {
            switch (role)
            {
                case "button":       return Loc.T("button");
                case "heading":      return Loc.T("heading");
                case "playlist":     return Loc.T("playlist");
                case "checkbox":     return Loc.T("checkbox");
                case "slider":       return Loc.T("slider");
                case "dropdown":     return Loc.T("dropdown");
                case "number":       return Loc.T("number");
                case "edit box":     return Loc.T("edit box");
                case "duration":     return Loc.T("duration");
                case "color":        return Loc.T("color");
                case "hit window":   return Loc.T("hit window");
                case "IP address":   return Loc.T("IP address");
                case "channel list": return Loc.T("channel list");
                case "image file":   return Loc.T("image file");
                default:             return role;
            }
        }
    }
}
