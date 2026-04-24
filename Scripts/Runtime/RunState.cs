using System.Collections.Generic;
using ClimbTo100.Shared;

namespace ClimbTo100.Runtime
{
    public static class RunState
    {
        private static readonly List<TalentStack> talents = new List<TalentStack>();

        public static bool HasRun { get; private set; }
        public static string CharacterId { get; private set; }
        public static string CharacterName { get; private set; }
        public static CharacterStats BaseStats { get; private set; }
        public static CharacterStats CurrentStats { get; private set; }
        public static int Floor { get; private set; }
        public static int DefeatedMonsters { get; private set; }
        public static IReadOnlyList<TalentStack> Talents => talents;

        public static void StartRun(string characterId, string characterName, CharacterStats baseStats, TalentData initialTalent)
        {
            HasRun = true;
            CharacterId = characterId;
            CharacterName = characterName;
            BaseStats = baseStats;
            Floor = 1;
            DefeatedMonsters = 0;
            talents.Clear();
            AddTalent(initialTalent);
        }

        public static int AddTalent(TalentData talent)
        {
            for (var i = 0; i < talents.Count; i++)
            {
                if (talents[i].talent.id != talent.id)
                {
                    continue;
                }

                var stack = talents[i];
                if (stack.IsMaxLevel)
                {
                    return stack.level;
                }

                stack.level++;
                talents[i] = stack;
                RecalculateStats();
                return stack.level;
            }

            talents.Add(new TalentStack { talent = talent, level = 1 });
            RecalculateStats();
            return 1;
        }

        public static int GetTalentLevel(string talentId)
        {
            foreach (var stack in talents)
            {
                if (stack.talent.id == talentId)
                {
                    return stack.level;
                }
            }

            return 0;
        }

        public static bool IsTalentAtMax(string talentId)
        {
            foreach (var stack in talents)
            {
                if (stack.talent.id == talentId)
                {
                    return stack.IsMaxLevel;
                }
            }

            return false;
        }

        public static void RecordMonsterDefeated()
        {
            DefeatedMonsters++;
        }

        public static void AdvanceFloor()
        {
            Floor++;
        }

        public static void ResetRun()
        {
            HasRun = false;
            CharacterId = string.Empty;
            CharacterName = string.Empty;
            BaseStats = default;
            CurrentStats = default;
            Floor = 1;
            DefeatedMonsters = 0;
            talents.Clear();
        }

        private static void RecalculateStats()
        {
            CurrentStats = BaseStats;
            foreach (var stack in talents)
            {
                CurrentStats = CurrentStats + stack.TotalBonus;
            }

            CurrentStats = TalentRules.ClampBattleStats(CurrentStats);
        }
    }
}
