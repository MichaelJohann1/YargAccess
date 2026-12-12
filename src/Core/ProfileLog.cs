using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine.InputSystem;
using YARG.Core.Game;
using YARG.Input;
using YARG.Player;

namespace YargAccess
{
    // Profile details for the log, so a "my buttons don't work" report can be read from the log alone
    // (user, 2026-12-12): every profile when the game starts, a profile's binds when it connects, the
    // controller type picked for a gamepad, and each bind added or removed in the binding editor.
    public static class ProfileLog
    {
        static bool _installed;

        public static void Install()
        {
            if (_installed) return;
            _installed = true;
            try
            {
                ControlBinding.BindingAdded += (b, c) => LogBindChange("Bind added", b, c);
                ControlBinding.BindingRemoved += (b, c) => LogBindChange("Bind removed", b, c);
            }
            catch (Exception ex) { ModLog.Warn("ProfileLog.Install", ex); }
            LogAll();
        }

        // Every saved profile, and the binds of the connected ones.
        static void LogAll()
        {
            try
            {
                var profiles = PlayerContainer.Profiles;
                var lines = new List<string> { "Profiles: " + profiles.Count };
                foreach (var pr in profiles)
                {
                    var player = PlayerContainer.GetPlayerFromProfile(pr);
                    lines.Add("  " + Describe(pr) + (player != null ? ", connected, devices: " + SessionLog.Devices(player) : ", not connected"));
                }
                MelonLogger.Msg(string.Join("\n", lines.ToArray()));
            }
            catch (Exception ex) { ModLog.Warn("ProfileLog.LogAll", ex); }
        }

        public static string Describe(YargProfile pr)
        {
            return pr.Name + (pr.IsBot ? " (bot)" : "") + ", game mode " + pr.GameMode + ", instrument " + pr.CurrentInstrument;
        }

        // The profile's game mode binds, one per line, with "none" for a control nothing is bound to.
        public static string Binds(YargPlayer p)
        {
            try
            {
                var b = p.Bindings;
                if (b == null) return "  binds: none";
                var lines = new List<string>();
                foreach (var binding in b[p.Profile.GameMode]) lines.Add("  " + binding.Name + ": " + Controls(binding));
                int menu = 0;
                foreach (var binding in b.MenuBindings) if (Controls(binding) != "none") menu++;
                lines.Add("  menu binds set: " + menu);
                return string.Join("\n", lines.ToArray());
            }
            catch (Exception ex) { return "  binds: unknown (" + ex.GetType().Name + ")"; }
        }

        // "Xbox Controller A, Keyboard 1", or "none".
        static string Controls(ControlBinding binding)
        {
            var list = binding.GetType().GetProperty("Bindings", BindingFlags.Public | BindingFlags.Instance)?.GetValue(binding, null) as IEnumerable;
            if (list == null) return "none";
            var names = new List<string>();
            foreach (var single in list)
            {
                var control = single?.GetType().GetProperty("Control", BindingFlags.Public | BindingFlags.Instance)?.GetValue(single, null) as InputControl;
                if (control != null) names.Add(ControlName(control));
            }
            return names.Count > 0 ? string.Join(", ", names.ToArray()) : "none";
        }

        static string ControlName(InputControl c) { return SessionLog.DeviceName(c.device) + " " + c.displayName; }

        // Only edits in the binding editor: loading profiles and setting default binds add every bind,
        // which would fill the log (the default binds get their own line).
        static void LogBindChange(string what, ControlBinding b, InputControl c)
        {
            if (Menu.CurrentName != "Profile Info") return;
            try { MelonLogger.Msg(what + ": " + (b != null ? b.Name : "?") + " = " + (c != null ? ControlName(c) : "?")); }
            catch (Exception ex) { ModLog.Warn("ProfileLog.LogBindChange", ex); }
        }

        public static void LogDefaultBinds(ProfileBindings bindings, InputDevice device, string kind, bool done)
        {
            try
            {
                var pr = bindings != null ? bindings.Profile : null;
                MelonLogger.Msg("Default binds " + (done ? "set" : "not set (device not on the profile)") + " for "
                    + (pr != null ? pr.Name : "?") + ": " + SessionLog.DeviceName(device) + (kind != null ? " as " + kind : ""));
            }
            catch (Exception ex) { ModLog.Warn("ProfileLog.LogDefaultBinds", ex); }
        }
    }
}

namespace YargAccess.Patches
{
    // The controller type picked for a gamepad ("Which kind of controller is this?": Gamepad, CRKD
    // Guitar, WiitarThing Guitar and so on), which decides its default binds.
    [HarmonyPatch]
    static class DefaultBindsLogPatch
    {
        static MethodBase TargetMethod()
        {
            return AccessTools.GetDeclaredMethods(typeof(ProfileBindings))
                .FirstOrDefault(m => m.Name == "SetDefaultBinds" && m.GetParameters().Length == 2);
        }

        static bool Prepare() => PatchGuard.Has(typeof(ProfileBindings), "SetDefaultBinds") && TargetMethod() != null;

        static void Postfix(ProfileBindings __instance, Gamepad gamepad, object mode, bool __result)
        {
            ProfileLog.LogDefaultBinds(__instance, gamepad, mode != null ? mode.ToString() : null, __result);
        }
    }

    [HarmonyPatch(typeof(ProfileBindings), nameof(ProfileBindings.SetDefaultBinds), new[] { typeof(InputDevice) })]
    static class DefaultBindsDeviceLogPatch
    {
        static bool Prepare() => PatchGuard.Has(typeof(ProfileBindings), "SetDefaultBinds");
        static void Postfix(ProfileBindings __instance, InputDevice device, bool __result)
        {
            ProfileLog.LogDefaultBinds(__instance, device, null, __result);
        }
    }
}
