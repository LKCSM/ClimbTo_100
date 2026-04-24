using System;
using UnityEngine;

namespace ClimbTo100.Shared
{
    public enum MonsterRank
    {
        Normal,
        Elite,
        Boss
    }

    public enum TalentRarity
    {
        Common,
        Rare,
        Epic,
        Legendary
    }

    public enum TalentCategory
    {
        Health,
        Attack,
        Defense,
        Speed,
        Crit,
        Evade,
        Combo,
        Lifesteal,
        Hybrid
    }

    [Serializable]
    public struct CharacterStats
    {
        public int hp;
        public int attack;
        public int defense;
        public int speed;
        public int crit;
        public int evade;
        public int combo;
        public int lifesteal;

        public static CharacterStats operator +(CharacterStats left, CharacterStats right)
        {
            return new CharacterStats
            {
                hp = left.hp + right.hp,
                attack = left.attack + right.attack,
                defense = left.defense + right.defense,
                speed = left.speed + right.speed,
                crit = left.crit + right.crit,
                evade = left.evade + right.evade,
                combo = left.combo + right.combo,
                lifesteal = left.lifesteal + right.lifesteal
            };
        }

        public CharacterStats Scale(float multiplier)
        {
            return new CharacterStats
            {
                hp = Mathf.RoundToInt(hp * multiplier),
                attack = Mathf.RoundToInt(attack * multiplier),
                defense = Mathf.RoundToInt(defense * multiplier),
                speed = Mathf.RoundToInt(speed * multiplier),
                crit = Mathf.RoundToInt(crit * multiplier),
                evade = Mathf.RoundToInt(evade * multiplier),
                combo = Mathf.RoundToInt(combo * multiplier),
                lifesteal = Mathf.RoundToInt(lifesteal * multiplier)
            };
        }
    }

    [Serializable]
    public struct TalentEffect
    {
        public TalentCategory category;
        public int value;

        public CharacterStats ToStats()
        {
            switch (category)
            {
                case TalentCategory.Health:
                    return new CharacterStats { hp = value };
                case TalentCategory.Attack:
                    return new CharacterStats { attack = value };
                case TalentCategory.Defense:
                    return new CharacterStats { defense = value };
                case TalentCategory.Speed:
                    return new CharacterStats { speed = value };
                case TalentCategory.Crit:
                    return new CharacterStats { crit = value };
                case TalentCategory.Evade:
                    return new CharacterStats { evade = value };
                case TalentCategory.Combo:
                    return new CharacterStats { combo = value };
                case TalentCategory.Lifesteal:
                    return new CharacterStats { lifesteal = value };
                default:
                    return default;
            }
        }
    }

    [Serializable]
    public struct TalentData
    {
        public string id;
        public string name;
        public string description;
        public TalentRarity rarity;
        public TalentCategory category;
        public CharacterStats bonus;
        public TalentEffect[] effects;

        public CharacterStats TotalBonus
        {
            get
            {
                if (effects == null || effects.Length == 0)
                {
                    return bonus;
                }

                var result = default(CharacterStats);
                foreach (var effect in effects)
                {
                    result = result + effect.ToStats();
                }

                return result;
            }
        }

        public int MaxLevel => TalentRules.MaxLevelFor(rarity);
    }

    [Serializable]
    public struct TalentStack
    {
        public TalentData talent;
        public int level;

        public CharacterStats TotalBonus => talent.TotalBonus.Scale(level);
        public bool IsMaxLevel => level >= talent.MaxLevel;
    }

    public static class TalentRules
    {
        public const int MaxCrit = 55;
        public const int MaxEvade = 35;
        public const int MaxCombo = 40;
        public const int MaxLifesteal = 20;

        public static int MaxLevelFor(TalentRarity rarity)
        {
            switch (rarity)
            {
                case TalentRarity.Rare:
                    return 4;
                case TalentRarity.Epic:
                    return 4;
                case TalentRarity.Legendary:
                    return 5;
                default:
                    return 3;
            }
        }

        public static int EffectCountFor(TalentRarity rarity)
        {
            switch (rarity)
            {
                case TalentRarity.Rare:
                    return 2;
                case TalentRarity.Epic:
                    return 3;
                case TalentRarity.Legendary:
                    return 4;
                default:
                    return 1;
            }
        }

        public static CharacterStats ClampBattleStats(CharacterStats stats)
        {
            stats.crit = Mathf.Clamp(stats.crit, 0, MaxCrit);
            stats.evade = Mathf.Clamp(stats.evade, 0, MaxEvade);
            stats.combo = Mathf.Clamp(stats.combo, 0, MaxCombo);
            stats.lifesteal = Mathf.Clamp(stats.lifesteal, 0, MaxLifesteal);
            return stats;
        }
    }
}
