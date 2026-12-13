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
    public static class ExperienceCap
    {
        private const string HarmonyId = "berserker465.levelthis.ebfcompatibility.xpcap";
        private const string LogPrefix = "[Level This! EBF Compatibility] ";

        static ExperienceCap()
        {
            try
            {
                var type = AccessTools.TypeByName("LevelUp.HealthLevelling");
                var target = type == null ? null : AccessTools.Method(type, "PostPostApplyDamage",
                    new[] { typeof(DamageInfo), typeof(float) });

                if (target == null || target.IsStatic || target.ReturnType != typeof(void))
                    throw new InvalidOperationException("Unsupported Level This! damage method.");

                new Harmony(HarmonyId).Patch(target, transpiler: new HarmonyMethod(
                    typeof(ExperienceCap), nameof(InjectRequirementCap)));

                Log.Message(LogPrefix + "XP ceiling integration enabled.");
            }
            catch (Exception ex)
            {
                Log.Warning(LogPrefix + "XP ceiling patch not applied: " + ex);
            }
        }

        public static float ApplyCap(float requirement)
        {
            float cap = ExperienceCapMod.Settings?.MaxXpPerLevel ?? 0f;

            // Preserve the original behavior when the setting is disabled or invalid.
            if (cap <= 0f || float.IsNaN(cap) || float.IsInfinity(cap))
                return requirement;

            // Retain Level This!'s original handling of invalid or non-positive
            // requirements, but allow a valid cap to limit positive infinity.
            if (float.IsNaN(requirement) || requirement <= 0f)
                return requirement;

            return Math.Min(requirement, cap);
        }

        public static IEnumerable<CodeInstruction> InjectRequirementCap(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();

            // The denominator of the damage / requirement division identifies the
            // selected XP requirement, without assuming a fixed local index.
            var divisions = code.Select((instruction, index) => new { instruction, index })
                .Where(x => x.instruction.opcode == OpCodes.Div)
                .ToList();

            if (divisions.Count != 1 || divisions[0].index < 2)
                throw new InvalidOperationException("Expected one damage-to-XP division.");

            int division = divisions[0].index;
            int local = LocalIndex(code[division - 1], false);
            if (local < 0 || LocalIndex(code[division - 2], false) < 0)
                throw new InvalidOperationException("Unexpected damage-to-XP division operands.");

            var isNaN = typeof(float).GetMethod(nameof(float.IsNaN), new[] { typeof(float) });
            var isInfinity = typeof(float).GetMethod(nameof(float.IsInfinity), new[] { typeof(float) });
            var matches = new List<int>();

            // Find the final requirement store immediately followed by its
            // NaN and infinity validation. The cap must run before validation
            // so that a finite ceiling also handles an overflowed requirement.
            for (int i = 0; i + 5 < division; i++)
            {
                if (LocalIndex(code[i], true) == local
                    && LocalIndex(code[i + 1], false) == local
                    && Calls(code[i + 2], isNaN)
                    && (code[i + 3].opcode == OpCodes.Brtrue || code[i + 3].opcode == OpCodes.Brtrue_S)
                    && LocalIndex(code[i + 4], false) == local
                    && Calls(code[i + 5], isInfinity))
                    matches.Add(i);
            }

            if (matches.Count != 1)
                throw new InvalidOperationException("Could not uniquely identify the validated XP requirement.");

            int index = matches[0];
            var store = code[index];
            if (store.blocks.Count != 0)
                throw new InvalidOperationException("Unexpected exception boundary on XP requirement.");

            var call = new CodeInstruction(OpCodes.Call,
                AccessTools.Method(typeof(ExperienceCap), nameof(ApplyCap)));

            // Both levelling-mode branches may jump directly to the store.
            // Transfer its labels so neither branch can bypass the cap.
            call.labels.AddRange(store.labels);
            store.labels.Clear();
            code.Insert(index, call);
            return code;
        }

        private static bool Calls(CodeInstruction instruction, MethodInfo method)
        {
            return method != null
                && (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
                && Equals(instruction.operand, method);
        }

        private static int LocalIndex(CodeInstruction instruction, bool store)
        {
            var op = instruction.opcode;
            if (op == (store ? OpCodes.Stloc_0 : OpCodes.Ldloc_0)) return 0;
            if (op == (store ? OpCodes.Stloc_1 : OpCodes.Ldloc_1)) return 1;
            if (op == (store ? OpCodes.Stloc_2 : OpCodes.Ldloc_2)) return 2;
            if (op == (store ? OpCodes.Stloc_3 : OpCodes.Ldloc_3)) return 3;
            if (op != (store ? OpCodes.Stloc : OpCodes.Ldloc)
                && op != (store ? OpCodes.Stloc_S : OpCodes.Ldloc_S))
                return -1;

            if (instruction.operand is LocalVariableInfo local)
                return local.LocalIndex;
            if (instruction.operand is int i) return i;
            if (instruction.operand is byte b) return b;
            if (instruction.operand is sbyte sb) return sb;
            if (instruction.operand is short s) return s;
            if (instruction.operand is ushort us) return us;
            return -1;
        }
    }
}
