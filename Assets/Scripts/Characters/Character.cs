using System;
using UnityEngine;

namespace CRPG.MISCA
{
    /// <summary>
    /// Base Character component used by players, NPCs, and enemies.
    /// Holds M.I.S.C.A., level/exp, HP/MP, and simple combat APIs.
    /// </summary>
    public class Character : MonoBehaviour, IDamageable, IManaUser
    {
        [Header("Identity")]
        [SerializeField] private string characterName = "Nameless";
        [SerializeField] private Archetype archetype;

        [Header("Progression")]
        [SerializeField] private int level = 1;
        [SerializeField] private int currentExp = 0;
        [SerializeField] private int experienceToNextLevel = 100;

        [Header("Stats (M.I.S.C.A.)")]
        [SerializeField] private MiscaBlock stats = new MiscaBlock();

        [Header("Resources")]
        [SerializeField] private int currentHP;
        [SerializeField] private int maxHP;
        [SerializeField] private int currentMP;
        [SerializeField] private int maxMP;

        // Events
        public event Action<Character> OnInitialized;
        public event Action<Character, int> OnDamaged;
        public event Action<Character, int> OnHealed;
        public event Action<Character, int> OnManaSpent;
        public event Action<Character, int> OnManaRestored;
        public event Action<Character> OnDied;
        public event Action<Character, int> OnLeveledUp;

        #region Public API (Properties)
        public string CharacterName
        {
            get => characterName;
            set => characterName = value;
        }

        public Archetype Archetype => archetype;

        public MiscaBlock Stats => stats;

        public int Level
        {
            get => level;
            set => level = Mathf.Max(1, value);
        }

        public int CurrentExp => currentExp;

        public int ExperienceToNextLevel
        {
            get => experienceToNextLevel;
            set => experienceToNextLevel = Mathf.Max(1, value);
        }

        public int CurrentHP => currentHP;
        public int MaxHP => maxHP;
        public int CurrentMP => currentMP;
        public int MaxMP => maxMP;

        public bool IsDead => currentHP <= 0;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnValidate()
        {
            // Keep resources within bounds while editing in Inspector
            currentHP = Mathf.Clamp(currentHP, 0, Mathf.Max(1, maxHP));
            currentMP = Mathf.Clamp(currentMP, 0, Mathf.Max(0, maxMP));
            level = Mathf.Max(1, level);
            experienceToNextLevel = Mathf.Max(1, experienceToNextLevel);
        }
        #endregion

        #region Initialization
        public void InitializeIfNeeded()
        {
            if (archetype != null && (maxHP <= 0 || maxMP <= 0))
            {
                // Stamp defaults only once at first run (or when copied)
                archetype.StampDefaults(this);
                RecalculateDerived();
                currentHP = maxHP;
                currentMP = maxMP;
            }

            OnInitialized?.Invoke(this);
        }

        public void RecalculateDerived()
        {
            if (archetype == null)
            {
                // Fallback formula if no archetype is assigned.
                maxHP = Mathf.Max(1, 10 + (Level - 1) * 5 + Stats.Strength.CurrentValue * 2);
                maxMP = Mathf.Max(0,  5 + (Level - 1) * 3 + Stats.Magic.CurrentValue * 3);
            }
            else
            {
                maxHP = archetype.ComputeMaxHP(this);
                maxMP = archetype.ComputeMaxMP(this);
            }

            // Clamp current resources
            currentHP = Mathf.Clamp(currentHP, 0, maxHP);
            currentMP = Mathf.Clamp(currentMP, 0, maxMP);
        }
        #endregion

        #region Combat / Resources
        public void TakeDamage(int amount)
        {
            if (IsDead) return;

            int dmg = Mathf.Max(0, amount);
            currentHP = Mathf.Max(0, currentHP - dmg);
            OnDamaged?.Invoke(this, dmg);

            if (currentHP <= 0)
            {
                currentHP = 0;
                HandleDeath();
            }
        }

        public void Heal(int amount)
        {
            if (IsDead) return;
            int healed = Mathf.Clamp(amount, 0, maxHP - currentHP);
            currentHP += healed;
            if (healed > 0) OnHealed?.Invoke(this, healed);
        }

        public bool SpendMana(int amount)
        {
            int cost = Mathf.Max(0, amount);
            if (currentMP < cost) return false;
            currentMP -= cost;
            OnManaSpent?.Invoke(this, cost);
            return true;
        }

        public void RestoreMana(int amount)
        {
            int restored = Mathf.Clamp(amount, 0, maxMP - currentMP);
            currentMP += restored;
            if (restored > 0) OnManaRestored?.Invoke(this, restored);
        }

        private void HandleDeath()
        {
            // Hook for ragdoll, loot drop, despawn, etc.
            OnDied?.Invoke(this);
            // Optionally disable control/AI
            // enabled = false;
        }
        #endregion

        #region Leveling
        public void AddExperience(int amount)
        {
            if (amount <= 0) return;
            currentExp += amount;

            while (currentExp >= experienceToNextLevel)
            {
                currentExp -= experienceToNextLevel;
                LevelUp();
            }
        }

        private void LevelUp()
        {
            Level++;

            // Simple default curve: +10% next threshold
            experienceToNextLevel = Mathf.CeilToInt(experienceToNextLevel * 1.10f);

            // Example: award 2 free stat points; you can expose this via UI
            AllocateAutoStatPoints(2);

            RecalculateDerived();
            OnLeveledUp?.Invoke(this, Level);
        }

        /// <summary>
        /// Super-simple auto-allocation you can replace with your own UI.
        /// </summary>
        private void AllocateAutoStatPoints(int points)
        {
            if (points <= 0) return;

            // Example heuristic by archetype
            if (archetype != null && archetype.displayName.ToLower().Contains("mage"))
            {
                stats.Magic.AddAdditive(points);
            }
            else if (archetype != null && archetype.displayName.ToLower().Contains("rogue"))
            {
                stats.Agility.AddAdditive(points);
            }
            else if (archetype != null && archetype.displayName.ToLower().Contains("cleric"))
            {
                stats.Charisma.AddAdditive(1);
                stats.Magic.AddAdditive(points - 1);
            }
            else
            {
                // Default: Strength bias
                stats.Strength.AddAdditive(points);
            }
        }
        #endregion

        #region Modifiers (Buffs/Debuffs/Gear)
        /// <summary>
        /// Apply an additive modifier to a specific stat for durationSeconds.
        /// Use factorMultiplier for multiplicative effects (1.10f = +10%).
        /// Pass durationSeconds <= 0 for permanent until removed/reset.
        /// </summary>
        public void ApplyStatModifier(GeneralMisca.StatType stat, int add, float factorMultiplier = 1f, float durationSeconds = 0f)
        {
            var s = GetStat(stat);
            if (s == null) return;

            s.AddAdditive(add);
            if (!Mathf.Approximately(factorMultiplier, 1f))
                s.AddMultiplier(factorMultiplier);

            RecalculateDerived();

            if (durationSeconds > 0f)
                StartCoroutine(RemoveModifierAfter(stat, add, factorMultiplier, durationSeconds));
        }

        private System.Collections.IEnumerator RemoveModifierAfter(GeneralMisca.StatType stat, int add, float factorMultiplier, float seconds)
        {
            yield return new WaitForSeconds(seconds);

            // Reversing the modifier is approximate if other modifiers were applied later.
            // For production, track modifier handles/IDs.
            var s = GetStat(stat);
            if (s == null) yield break;

            s.AddAdditive(-add);
            if (!Mathf.Approximately(factorMultiplier, 1f))
                s.AddMultiplier(1f / Mathf.Max(0.0001f, factorMultiplier));

            RecalculateDerived();
        }

        public Stat GetStat(GeneralMisca.StatType type)
        {
            return type switch
            {
                GeneralMisca.StatType.Magic => stats.Magic,
                GeneralMisca.StatType.Intelligence => stats.Intelligence,
                GeneralMisca.StatType.Strength => stats.Strength,
                GeneralMisca.StatType.Charisma => stats.Charisma,
                GeneralMisca.StatType.Agility => stats.Agility,
                _ => null
            };
        }
        #endregion

        #region Utility
        public float GetDodgeChance()
        {
            return archetype != null
                ? archetype.ComputeDodgeChance(this)
                : Mathf.Clamp01(stats.Agility.CurrentValue * 0.02f); // fallback 2% per AGI
        }
        #endregion
    }
}