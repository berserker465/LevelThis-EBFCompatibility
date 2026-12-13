using System;
using UnityEngine;
using Verse;

namespace LevelThisEbfCompatibility
{
    public sealed class ExperienceCapSettings : ModSettings
    {
        public float MaxXpPerLevel = 0f;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref MaxXpPerLevel, "maxXpPerLevel", 0f);
            Sanitize();
        }

        public void Sanitize()
        {
            if (float.IsNaN(MaxXpPerLevel) || float.IsInfinity(MaxXpPerLevel) || MaxXpPerLevel < 0f)
                MaxXpPerLevel = 0f;
        }
    }

    public sealed class ExperienceCapMod : Mod
    {
        private readonly ExperienceCapSettings settings;
        private string inputBuffer;

        public static ExperienceCapSettings Settings { get; private set; }

        public ExperienceCapMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<ExperienceCapSettings>();
            settings.Sanitize();
            Settings = settings;
        }

        public override string SettingsCategory()
        {
            return "Level This! - EBF Compatibility Patch";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.Label("Max XP per Level (0 = Unlimited)");
            listing.Label("Maximum damage required to advance one health level, after species health scaling. Applies to both levelling modes.");
            inputBuffer ??= settings.MaxXpPerLevel.ToString();
            Widgets.TextFieldNumeric(listing.GetRect(30f, 1f),
                ref settings.MaxXpPerLevel, ref inputBuffer, 0f, float.MaxValue);
            settings.Sanitize();
            listing.End();
        }
    }
}
