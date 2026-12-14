using System;
using HarmonyLib;
using Verse;

namespace LevelThisEbfCompatibility
{
    // EBF caches the complete adjusted maximum HP, including Pawn.HealthScale.
    // Invalidate only the affected pawn's cache when its Level This! level changes.
    [StaticConstructorOnStartup]
    public static class HealthCacheRefresh
    {
        private const string HarmonyId = "berserker465.levelthis.ebfcompatibility.healthcache";
        private const string LogPrefix = "[Level This! EBF Compatibility] ";

        private static Action<Pawn> resetEbfCache;
        private static HediffDef healthLevelDef;

        static HealthCacheRefresh()
        {
            try
            {
                var levelThis = AccessTools.TypeByName("LevelUp.HealthLevelling");
                var cache = AccessTools.TypeByName("EBF.Util.MaxHealthCache");

                var target = levelThis == null ? null : AccessTools.Method(
                    levelThis, "PostPostApplyDamage", new[] { typeof(DamageInfo), typeof(float) });

                var reset = cache == null ? null : AccessTools.Method(
                    cache, "ResetCacheForPawn", new[] { typeof(Pawn) });

                healthLevelDef = DefDatabase<HediffDef>.GetNamedSilentFail("HealthLevel");

                if (target == null || target.IsStatic || target.ReturnType != typeof(void)
                    || reset == null || !reset.IsStatic || reset.ReturnType != typeof(void)
                    || healthLevelDef == null)
                    throw new InvalidOperationException("Unsupported Level This! or EBF health-cache API.");

                resetEbfCache = (Action<Pawn>)Delegate.CreateDelegate(typeof(Action<Pawn>), reset);

                var harmony = new Harmony(HarmonyId);
                harmony.Patch(target,
                    prefix: new HarmonyMethod(typeof(HealthCacheRefresh), nameof(BeforeDamage)),
                    postfix: new HarmonyMethod(typeof(HealthCacheRefresh), nameof(AfterDamage)));

                Log.Message(LogPrefix + "Health level cache refresh enabled.");
            }
            catch (Exception ex)
            {
                Log.Warning(LogPrefix + "Health level cache refresh not applied: " + ex);
            }
        }

        public static void BeforeDamage(ThingComp __instance, out int __state)
        {
            __state = GetHealthLevel(__instance?.parent as Pawn);
        }

        public static void AfterDamage(ThingComp __instance, int __state)
        {
            var pawn = __instance?.parent as Pawn;
            if (pawn == null || resetEbfCache == null)
                return;

            int newLevel = GetHealthLevel(pawn);

            if (newLevel != __state)
                resetEbfCache(pawn);
        }

        private static int GetHealthLevel(Pawn pawn)
        {
            var set = pawn?.health?.hediffSet;
            if (set == null || healthLevelDef == null)
                return -1;

            var hediff = set.GetFirstHediffOfDef(healthLevelDef);
            if (hediff == null)
                return -1;

            float severity = hediff.Severity;
            if (float.IsNaN(severity) || severity <= 0f)
                return 0;
            if (float.IsInfinity(severity) || severity >= int.MaxValue)
                return int.MaxValue;

            return (int)Math.Floor(severity);
        }
    }
}
