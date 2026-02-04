using System;
using UnityEngine;

namespace CRPG.MISCA
{
    /// <summary>
    /// One numeric stat with base value + additive and multiplicative modifiers.
    /// Multipliers apply to (base + additive). Order: Add -> Multiply.
    /// </summary>
    [Serializable]
    public class Stat
    {
        [SerializeField] private int baseValue = 1;
        public int BaseValue => baseValue;

        // Runtime modifiers (e.g., gear, buffs, debuffs)
        private int _additive;
        private float _multiplier = 1f;

        public int CurrentValue
        {
            get
            {
                float add = baseValue + _additive;
                return Mathf.Max(0, Mathf.RoundToInt(add * _multiplier));
            }
        }

        public void SetBase(int value) => baseValue = Mathf.Max(0, value);
        public void AddAdditive(int delta) => _additive += delta;
        public void AddMultiplier(float factor) => _multiplier *= Mathf.Max(0f, factor);
        public void ResetModifiers()
        {
            _additive = 0;
            _multiplier = 1f;
        }

        public Stat Clone() => new Stat { baseValue = baseValue };
    }
}