using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;

namespace LevelThisEbfCompatibility
{
    [StaticConstructorOnStartup]
    public static class Compatibility
    {
        private const string HarmonyId = "berserker465.levelthis.ebfcompatibility";
        private const string Prefix = "[Level This! EBF Compatibility] ";
        private static Func<BodyPartRecord, Pawn, bool, float> ebfMaxHealth;
        private static MethodInfo originalMaxHealth;

        static Compatibility()
        {
            try
            {
                var levelThis = AccessTools.TypeByName("LevelUp.HarmonyPatches");
                var ebf = AccessTools.TypeByName("EBF.EBFEndpoints");

                if (levelThis == null || ebf == null)
                    throw new InvalidOperationException("Required mod types were not found.");

                var target = AccessTools.Method(levelThis, "ComputePartHealth",
                    new[] { typeof(HediffSet), typeof(BodyPartRecord) });
                var endpoint = AccessTools.Method(ebf, "GetMaxHealthWithEBF",
                    new[] { typeof(BodyPartRecord), typeof(Pawn), typeof(bool) });
                originalMaxHealth = AccessTools.Method(typeof(BodyPartDef), "GetMaxHealth",
                    new[] { typeof(Pawn) });

                if (target == null || !target.IsStatic || target.ReturnType != typeof(float)
                    || endpoint == null || !endpoint.IsStatic || endpoint.ReturnType != typeof(float)
                    || originalMaxHealth == null || originalMaxHealth.IsStatic
                    || originalMaxHealth.ReturnType != typeof(float))
                    throw new InvalidOperationException("The installed mods have an unsupported method signature.");

                ebfMaxHealth = (Func<BodyPartRecord, Pawn, bool, float>)Delegate.CreateDelegate(
                    typeof(Func<BodyPartRecord, Pawn, bool, float>), endpoint);

                new Harmony(HarmonyId).Patch(target, transpiler: new HarmonyMethod(
                    typeof(Compatibility), nameof(ReplaceMaxHealthCall)));

                Log.Message(Prefix + "EBF integration enabled.");
            }
            catch (Exception ex)
            {
                Log.Warning(Prefix + "Compatibility patch not applied: " + ex);
            }
        }

        // Replace only the maximum-HP lookup. The existing Level This! method
        // still handles injuries, missing parts and its own health-scaling rules.
        public static IEnumerable<CodeInstruction> ReplaceMaxHealthCall(
            IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            var matches = code.Select((instruction, index) => new { instruction, index })
                .Where(x => (x.instruction.opcode == OpCodes.Call
                    || x.instruction.opcode == OpCodes.Callvirt)
                    && x.instruction.operand is MethodInfo method
                    && method.Equals(originalMaxHealth))
                .ToList();

            if (matches.Count != 1)
                throw new InvalidOperationException("Expected exactly one original max-HP lookup; found "
                    + matches.Count + ". Restore the original Level This! DLL if it was modified.");

            var index = matches[0].index;
            var instruction = code[index];
            if (instruction.blocks.Count != 0)
                throw new InvalidOperationException("The max-HP lookup has unexpected exception boundaries.");

            // At this point the stack holds the BodyPartDef and Pawn.
            // Add ComputePartHealth's second argument (the actual body part).
            // Preserve any branch labels on the original instruction.
            instruction.opcode = OpCodes.Ldarg_1;
            instruction.operand = null;
            code.Insert(index + 1, new CodeInstruction(OpCodes.Call,
                AccessTools.Method(typeof(Compatibility), nameof(GetAdjustedMaxHealth))));
            return code;
        }

        public static float GetAdjustedMaxHealth(BodyPartDef definition, Pawn pawn, BodyPartRecord part)
        {
            return ebfMaxHealth(part, pawn, true);
        }
    }
}
