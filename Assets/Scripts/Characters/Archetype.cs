using UnityEngine;

namespace CRPG.MISCA
{
    /// <summary>
    /// Lightweight “class / archetype” config.
    /// Use this to stamp defaults onto a Character at runtime.
    /// </summary>
    [CreateAssetMenu(fileName = "Archetype", menuName = "CRPG/Archetype")]
    public class Archetype : ScriptableObject
    {
        [Header("Display")]
        public string displayName = "Adventurer";

        [Header("Starting Level & EXP")]
        public int startingLevel = 1;
        public int expPerLevel = 100;

        [Header("Base M.I.S.C.A.")]
        public int baseMAG = 1;
        public int baseINT = 1;
        public int baseSTR = 1;
        public int baseCHA = 1;
        public int baseAGI = 1;

        [Header("Derived Formulas (coefficients)")]
        public int hpBase = 10;      // flat base HP
        public int hpPerLevel = 6;   // HP gained per level
        public int hpFromSTR = 3;    // per-point STR contribution

        public int mpBase = 5;       // flat base MP
        public int mpPerLevel = 4;   // MP gained per level
        public int mpFromMAG = 4;    // per-point MAG contribution

        [Tooltip("Percent to convert AGI into dodge chance; e.g., 2.5 => 2.5% per AGI")]
        public float dodgePerAGIPercent = 2.5f;

        [Tooltip("Percent to convert CHA into morale bonus; UI-facing, can be repurposed")]
        public float moralePerCHAPercent = 1.0f;

        public virtual void StampDefaults(Character ch)
        {
            ch.Level = Mathf.Max(1, startingLevel);
            ch.ExperienceToNextLevel = Mathf.Max(1, expPerLevel);
            ch.Stats.Magic.SetBase(baseMAG);
            ch.Stats.Intelligence.SetBase(baseINT);
            ch.Stats.Strength.SetBase(baseSTR);
            ch.Stats.Charisma.SetBase(baseCHA);
            ch.Stats.Agility.SetBase(baseAGI);
        }

        public virtual int ComputeMaxHP(Character ch)
        {
            return Mathf.Max(1,
                hpBase +
                (ch.Level - 1) * hpPerLevel +
                ch.Stats.Strength.CurrentValue * hpFromSTR);
        }

        public virtual int ComputeMaxMP(Character ch)
        {
            return Mathf.Max(0,
                mpBase +
                (ch.Level - 1) * mpPerLevel +
                ch.Stats.Magic.CurrentValue * mpFromMAG);
        }

        public virtual float ComputeDodgeChance(Character ch)
        {
            return Mathf.Clamp01((ch.Stats.Agility.CurrentValue * dodgePerAGIPercent) / 100f);
        }
    }
}