using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace QuietLogsMod
{
    /// <summary>The plugin: binds the two settings and patches the game's own debug lines (<see cref="Mute"/>).</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.quietlogs", Name = "Quiet Logs", Version = "0.1.0";
        internal const string Description = "Mutes the game's own debug lines from the puma and the hoarding bug. Warnings, errors and other mods' lines are never touched.";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> MutePuma, MuteHoarderBug;

        void Awake()
        {
            Log = Logger;
            MutePuma = Config.Bind("General", "MutePuma", true,
                "Mute the game's own debug lines from the puma (PumaAI): every plain Debug.Log line it writes, such as \"Get end target tree\", " +
                "\"tree 3 distance\" and \"Set puma tree mode to idle\". Its warnings and errors are kept. Takes effect at once. Only affects your own log.");
            MuteHoarderBug = Config.Bind("General", "MuteHoarderBug", true,
                "Mute the hoarding bug's \"HoarderBug(Clone): Setting target object and going towards it.\" line (HoarderBugAI.SetGoTowardsTargetObject), " +
                "written each time a bug picks an item to go for. Its other lines, warnings and errors are kept. Takes effect at once. Only affects your own log.");
            LethalConfigSupport.TryRegister(Config, Description, Logger, "General/MutePuma", "General/MuteHoarderBug");
            Mute.Apply(new Harmony(Guid));
            Log.LogInfo($"{Name} {Version} loaded; puma lines {(MutePuma.Value ? "muted" : "shown")}, hoarding bug line {(MuteHoarderBug.Value ? "muted" : "shown")}");
        }
    }

    /// <summary>A transpiler on each game method that writes the lines: every call to Debug.Log(object) or
    /// Debug.Log(object, Object) in it is swapped for one of ours, which writes the line only when its setting is off. Nothing
    /// else in the method changes, other Debug calls (LogWarning, LogError, DrawLine...) are left alone, and it runs before
    /// any other mod's transpiler (Priority.First), so a line another mod adds to these methods is never muted.</summary>
    internal static class Mute
    {
        static readonly MethodInfo log1 = AccessTools.Method(typeof(Debug), nameof(Debug.Log), new[] { typeof(object) });
        static readonly MethodInfo log2 = AccessTools.Method(typeof(Debug), nameof(Debug.Log), new[] { typeof(object), typeof(UnityEngine.Object) });

        /// <summary>How many calls v81 has, to say so if the game has changed.</summary>
        const int PumaV81 = 116, HoarderV81 = 1;

        static readonly Dictionary<MethodBase, int> found = new Dictionary<MethodBase, int>();

        internal static void Apply(Harmony h)
        {
            int puma = 0, hoarder = 0;
            foreach (var m in Methods(typeof(PumaAI))) puma += Patch(h, m, nameof(PumaTranspiler));
            var target = AccessTools.Method(typeof(HoarderBugAI), "SetGoTowardsTargetObject");
            if (target != null) hoarder = Patch(h, target, nameof(HoarderTranspiler));
            else Plugin.Log.LogWarning("HoarderBugAI.SetGoTowardsTargetObject wasn't found: the hoarding bug line can't be muted (has the game changed?)");
            Plugin.Log.LogInfo($"Puma: {puma} debug lines muted in {found.Count(kv => kv.Key.DeclaringType != typeof(HoarderBugAI) && kv.Value > 0)} methods (v81 has {PumaV81})");
            Plugin.Log.LogInfo($"Hoarding bug: {hoarder} debug line muted in SetGoTowardsTargetObject (v81 has {HoarderV81})");
            if (puma != PumaV81 || hoarder != HoarderV81)
                Plugin.Log.LogWarning($"The game's code isn't what this was made for (v81): {puma} puma and {hoarder} hoarding bug lines found. The lines found are still muted; please report it if new lines get through.");
        }

        /// <summary>Every method of this type and its nested types (lambdas, coroutines) that has a body.</summary>
        static IEnumerable<MethodBase> Methods(Type t)
        {
            const BindingFlags all = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var m in t.GetMethods(all)) if (!m.IsAbstract && !m.ContainsGenericParameters && m.GetMethodBody() != null) yield return m;
            foreach (var n in t.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                if (!n.ContainsGenericParameters) foreach (var m in Methods(n)) yield return m;
        }

        /// <summary>Patches one method if it has any of the calls; returns how many.</summary>
        static int Patch(Harmony h, MethodBase m, string transpiler)
        {
            int n;
            try { n = PatchProcessor.ReadMethodBody(m).Count(i => IsLog(i.Key, i.Value)); }
            catch (Exception e) { Plugin.Log.LogDebug($"Skipped {m.DeclaringType?.Name}.{m.Name}: {e.Message}"); return 0; }
            if (n == 0) return 0;
            try
            {
                h.Patch(m, transpiler: new HarmonyMethod(typeof(Mute), transpiler) { priority = Priority.First });
                found[m] = n;
                Plugin.Log.LogInfo($"  {m.DeclaringType?.Name}.{m.Name}: {n} muted");
                return n;
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't patch {m.DeclaringType?.Name}.{m.Name}: {e.Message}"); return 0; }
        }

        static bool IsLog(CodeInstruction i) => IsLog(i.opcode, i.operand);
        static bool IsLog(System.Reflection.Emit.OpCode op, object operand) => (op == System.Reflection.Emit.OpCodes.Call || op == System.Reflection.Emit.OpCodes.Callvirt)
            && operand is MethodInfo mi && (mi == log1 || mi == log2);

        static IEnumerable<CodeInstruction> Swap(IEnumerable<CodeInstruction> code, string one, string two)
        {
            foreach (var i in code)
            {
                if (IsLog(i))
                {
                    // the same instruction (so its labels and blocks stay), calling ours instead
                    i.operand = AccessTools.Method(typeof(Mute), (MethodInfo)i.operand == log1 ? one : two);
                    yield return i;
                }
                else yield return i;
            }
        }

        static IEnumerable<CodeInstruction> PumaTranspiler(IEnumerable<CodeInstruction> code) => Swap(code, nameof(Puma1), nameof(Puma2));
        static IEnumerable<CodeInstruction> HoarderTranspiler(IEnumerable<CodeInstruction> code) => Swap(code, nameof(Hoarder1), nameof(Hoarder2));

        // what the game's calls become: the line is written only when muting is off
        public static void Puma1(object message) { if (!Plugin.MutePuma.Value) Debug.Log(message); }
        public static void Puma2(object message, UnityEngine.Object context) { if (!Plugin.MutePuma.Value) Debug.Log(message, context); }
        public static void Hoarder1(object message) { if (!Plugin.MuteHoarderBug.Value) Debug.Log(message); }
        public static void Hoarder2(object message, UnityEngine.Object context) { if (!Plugin.MuteHoarderBug.Value) Debug.Log(message, context); }
    }
}
