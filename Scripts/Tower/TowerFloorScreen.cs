using System;
using System.Collections;
using System.Collections.Generic;
using ClimbTo100.Runtime;
using ClimbTo100.Shared;
using ClimbTo100.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ClimbTo100.Tower
{
    public sealed class TowerFloorScreen : MonoBehaviour
    {
        [Serializable]
        private struct MonsterTemplate
        {
            public string id;
            public string name;
            public string role;
            public string avatarResource;
            public Color color;
            public CharacterStats stats;
            public TalentData talent;
        }

        private sealed class MonsterInstance
        {
            public MonsterTemplate template;
            public CharacterStats stats;
            public MonsterRank rank;
            public int level;
        }

        private struct AttackResult
        {
            public int damage;
            public bool critical;
            public bool evaded;
        }

        private readonly List<MonsterInstance> monsters = new List<MonsterInstance>();
        private MonsterTemplate[] monsterTemplates;
        private Transform monsterRoot;
        private Text floorText;
        private Text playerNameText;
        private RectTransform playerStatsRoot;
        private Text playerKillsText;
        private Text talentText;
        private Text logText;
        private GameObject battlePanel;
        private Image battlePlayerAvatar;
        private Image battleMonsterAvatar;
        private Image battlePlayerFlash;
        private Image battleMonsterFlash;
        private Image battlePlayerHpFill;
        private Image battleMonsterHpFill;
        private Text battlePlayerNameText;
        private Text battleMonsterNameText;
        private Text battleMonsterTalentText;
        private Text battlePlayerHpText;
        private Text battleMonsterHpText;
        private Text battleStatusText;
        private ScrollRect battleLogScroll;
        private RectTransform battleLogContent;
        private readonly List<string> battleLogLines = new List<string>();
        private Button battleContinueButton;
        private GameObject defeatOverlay;
        private Text defeatTitleText;
        private Text defeatStatsText;
        private Text defeatTalentText;
        private Text defeatHintText;
        private bool battlePlaying;

        private static readonly Color BackgroundColor = new Color(0.035f, 0.045f, 0.075f);
        private static readonly Color PanelColor = new Color(0.095f, 0.125f, 0.18f);
        private static readonly Color TextColor = new Color(0.96f, 0.92f, 0.82f);
        private static readonly Color MutedTextColor = new Color(0.58f, 0.68f, 0.78f);
        private static readonly Color HighlightColor = new Color(0.96f, 0.68f, 0.28f);
        private static readonly Color PrimaryButtonColor = new Color(0.08f, 0.58f, 0.38f);
        private static readonly Color BattleOverlayColor = new Color(0.025f, 0.035f, 0.06f, 0.96f);
        private static readonly Color AvatarBackColor = new Color(0.13f, 0.17f, 0.24f);
        private const string PlayerColor = "#6BFFD0";
        private const string MonsterColor = "#FF8A5C";
        private const string DamageColor = "#FFD45A";
        private const string CriticalColor = "#FF5A4A";
        private const string EvadeColor = "#52E0FF";
        private const string ComboColor = "#52E0FF";
        private const string LifestealColor = "#6BFF8A";
        private const string NormalTextHex = "#F5EBD1";

        private void Awake()
        {
            EnsureFallbackRun();
            BuildMonsters();
            BuildLayout();
            GenerateFloor("点击一个怪物开始战斗。清空本层全部怪物后进入下一层。");
        }

        private void EnsureFallbackRun()
        {
            if (RunState.HasRun)
            {
                return;
            }

            RunState.StartRun(
                "debug_warrior",
                "铁拳壮汉",
                new CharacterStats { hp = 118, attack = 15, defense = 11, speed = 7, crit = 4, evade = 2, combo = 2 },
                CreateTalent("debug_start", "临时天赋", "直接运行楼层场景时使用。", TalentRarity.Common, TalentCategory.Attack));
        }

        private void BuildMonsters()
        {
            monsterTemplates = new[]
            {
                new MonsterTemplate
                {
                    id = "slime",
                    name = "小史莱姆",
                    role = "生命偏高",
                    avatarResource = "monster_slime",
                    color = new Color(0.28f, 0.62f, 0.36f),
                    stats = new CharacterStats { hp = 42, attack = 7, defense = 3, speed = 4, crit = 2 },
                    talent = CreateTalent("slime_core", "黏液核心", "生命和吸血类掉落。", TalentRarity.Common, TalentCategory.Health)
                },
                new MonsterTemplate
                {
                    id = "skeleton",
                    name = "骷髅兵",
                    role = "攻击直接",
                    avatarResource = "monster_skeleton",
                    color = new Color(0.72f, 0.68f, 0.58f),
                    stats = new CharacterStats { hp = 36, attack = 11, defense = 3, speed = 6, crit = 4 },
                    talent = CreateTalent("bone_blade", "骨刃", "攻击类掉落。", TalentRarity.Common, TalentCategory.Attack)
                },
                new MonsterTemplate
                {
                    id = "spider",
                    name = "毒蜘蛛",
                    role = "速度暴击",
                    avatarResource = "monster_spider",
                    color = new Color(0.55f, 0.34f, 0.62f),
                    stats = new CharacterStats { hp = 30, attack = 9, defense = 2, speed = 12, crit = 10, evade = 6 },
                    talent = CreateTalent("venom_step", "毒步", "速度、闪避和暴击类掉落。", TalentRarity.Rare, TalentCategory.Evade)
                },
                new MonsterTemplate
                {
                    id = "stone_beast",
                    name = "石甲兽",
                    role = "防御厚重",
                    avatarResource = "monster_stone_beast",
                    color = new Color(0.42f, 0.43f, 0.4f),
                    stats = new CharacterStats { hp = 50, attack = 8, defense = 8, speed = 3, crit = 1 },
                    talent = CreateTalent("stone_skin", "石肤", "防御和生命类掉落。", TalentRarity.Rare, TalentCategory.Defense)
                },
                new MonsterTemplate
                {
                    id = "berserker",
                    name = "狂战士",
                    role = "高风险高攻击",
                    avatarResource = "monster_berserker",
                    color = new Color(0.68f, 0.25f, 0.18f),
                    stats = new CharacterStats { hp = 38, attack = 15, defense = 1, speed = 8, crit = 7, combo = 6 },
                    talent = CreateTalent("rage", "狂怒", "攻击、暴击和连击类掉落。", TalentRarity.Epic, TalentCategory.Combo)
                },
                new MonsterTemplate
                {
                    id = "blood_bat",
                    name = "血蝠",
                    role = "吸血续航",
                    avatarResource = "monster_spider",
                    color = new Color(0.64f, 0.16f, 0.28f),
                    stats = new CharacterStats { hp = 32, attack = 10, defense = 2, speed = 13, crit = 5, lifesteal = 6 },
                    talent = CreateTalent("blood_thirst", "嗜血", "吸血和攻击类掉落。", TalentRarity.Rare, TalentCategory.Lifesteal)
                },
                new MonsterTemplate
                {
                    id = "shadow_wolf",
                    name = "影狼",
                    role = "闪避迅捷",
                    avatarResource = "monster_berserker",
                    color = new Color(0.24f, 0.28f, 0.42f),
                    stats = new CharacterStats { hp = 34, attack = 12, defense = 2, speed = 15, crit = 7, evade = 7 },
                    talent = CreateTalent("shadow_pelt", "影皮", "闪避和速度类掉落。", TalentRarity.Rare, TalentCategory.Evade)
                },
                new MonsterTemplate
                {
                    id = "dual_rogue",
                    name = "双刀盗贼",
                    role = "连击暴击",
                    avatarResource = "monster_skeleton",
                    color = new Color(0.42f, 0.34f, 0.62f),
                    stats = new CharacterStats { hp = 36, attack = 13, defense = 3, speed = 12, crit = 8, combo = 7 },
                    talent = CreateTalent("dual_blades", "双刃", "连击、速度和暴击类掉落。", TalentRarity.Epic, TalentCategory.Combo)
                },
                new MonsterTemplate
                {
                    id = "iron_guard",
                    name = "铁甲守卫",
                    role = "重甲防御",
                    avatarResource = "monster_stone_beast",
                    color = new Color(0.45f, 0.48f, 0.52f),
                    stats = new CharacterStats { hp = 58, attack = 9, defense = 11, speed = 3, crit = 1 },
                    talent = CreateTalent("iron_wall", "铁壁", "生命和防御类掉落。", TalentRarity.Epic, TalentCategory.Defense)
                },
                new MonsterTemplate
                {
                    id = "abyss_mage",
                    name = "深渊术士",
                    role = "传说天赋",
                    avatarResource = "monster_slime",
                    color = new Color(0.48f, 0.22f, 0.72f),
                    stats = new CharacterStats { hp = 44, attack = 16, defense = 4, speed = 9, crit = 10, evade = 4, combo = 4, lifesteal = 4 },
                    talent = CreateTalent("abyss_contract", "深渊契约", "四条属性的传说掉落。", TalentRarity.Legendary, TalentCategory.Hybrid)
                }
            };
        }

        private void BuildLayout()
        {
            var root = CreatePanel("Root", GetScreenParent(), BackgroundColor);
            Stretch(root.rectTransform);

            floorText = CreateText("Floor", root.transform, string.Empty, 46, FontStyle.Bold, TextAnchor.MiddleCenter, HighlightColor);
            SetRect(floorText.rectTransform, new Vector2(0.06f, 0.9f), new Vector2(0.94f, 0.98f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            playerNameText = CreateText("PlayerName", root.transform, string.Empty, 24, FontStyle.Bold, TextAnchor.MiddleLeft, TextColor);
            SetRect(playerNameText.rectTransform, new Vector2(0.06f, 0.85f), new Vector2(0.54f, 0.89f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            playerStatsRoot = CreateEmpty("PlayerStats", root.transform);
            SetRect(playerStatsRoot, new Vector2(0.06f, 0.76f), new Vector2(0.58f, 0.85f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            playerKillsText = CreateText("PlayerKills", root.transform, string.Empty, 22, FontStyle.Bold, TextAnchor.MiddleLeft, TextColor);
            SetRect(playerKillsText.rectTransform, new Vector2(0.62f, 0.8f), new Vector2(0.94f, 0.85f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            monsterRoot = CreateEmpty("Monsters", root.transform);
            SetRect((RectTransform)monsterRoot, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var grid = monsterRoot.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(480f, 185f);
            grid.spacing = new Vector2(20f, 18f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.MiddleCenter;

            talentText = CreateText("Talents", root.transform, string.Empty, 22, FontStyle.Normal, TextAnchor.UpperLeft, TextColor);
            SetRect(talentText.rectTransform, new Vector2(0.06f, 0.2f), new Vector2(0.94f, 0.33f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            logText = CreateText("BattleLog", root.transform, string.Empty, 24, FontStyle.Bold, TextAnchor.UpperLeft, TextColor);
            SetRect(logText.rectTransform, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.185f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            battlePanel = CreateBattlePanel(root.transform);
            defeatOverlay = CreateDefeatOverlay(root.transform);
        }

        private void GenerateFloor(string message)
        {
            monsters.Clear();
            ClearChildren(monsterRoot);

            var isBossFloor = RunState.Floor % 10 == 0;
            var count = isBossFloor ? 1 : UnityEngine.Random.Range(3, 6);
            for (var i = 0; i < count; i++)
            {
                var template = monsterTemplates[UnityEngine.Random.Range(0, monsterTemplates.Length)];
                var rank = isBossFloor ? MonsterRank.Boss : RollMonsterRank();
                monsters.Add(new MonsterInstance
                {
                    template = template,
                    level = RunState.Floor,
                    rank = rank,
                    stats = ScaleMonsterStats(template.stats, rank)
                });
            }

            RefreshFloorView();

            logText.text = message;
        }

        private void RefreshFloorView()
        {
            RefreshHeader();
            ClearChildren(monsterRoot);
            for (var i = 0; i < monsters.Count; i++)
            {
                CreateMonsterCard(monsters[i], i);
            }
        }

        private MonsterRank RollMonsterRank()
        {
            return UnityEngine.Random.value < 0.22f ? MonsterRank.Elite : MonsterRank.Normal;
        }

        private CharacterStats ScaleMonsterStats(CharacterStats stats, MonsterRank rank)
        {
            var rankMultiplier = rank == MonsterRank.Boss ? 1.85f : rank == MonsterRank.Elite ? 1.35f : 1f;
            var multiplier = 1f + (RunState.Floor - 1) * 0.09f;
            return TalentRules.ClampBattleStats(stats.Scale(multiplier * rankMultiplier));
        }

        private void RefreshHeader()
        {
            floorText.text = "第 " + RunState.Floor + " 层";
            playerNameText.text = RunState.CharacterName;
            PopulateStatsGrid(playerStatsRoot, RunState.CurrentStats, 20);
            playerKillsText.text = "击败怪物：" + RunState.DefeatedMonsters;
            talentText.text = FormatTalentList();
        }

        private string FormatTalentList()
        {
            if (RunState.Talents.Count == 0)
            {
                return "已获得天赋：无";
            }

            var lines = new List<string> { "已获得天赋：" };
            foreach (var stack in RunState.Talents)
            {
                lines.Add(FormatTalentName(stack.talent) + " Lv." + stack.level + "/" + stack.talent.MaxLevel + "  " + FormatTalentEffects(stack.talent, stack.level));
            }

            return string.Join("\n", lines);
        }

        private void CreateMonsterCard(MonsterInstance monster, int index)
        {
            var panel = CreatePanel(monster.template.id + "_" + index, monsterRoot, RankPanelColor(monster.rank));
            var button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = panel;
            button.onClick.AddListener(() => FightMonster(index));

            var rankStrip = CreatePanel("RankStrip", panel.transform, RankTagColor(monster.rank));
            SetRect(rankStrip.rectTransform, new Vector2(0f, 0f), new Vector2(0.018f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);

            var portrait = CreatePanel("Portrait", panel.transform, monster.template.color);
            SetRect(portrait.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.32f, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            ApplyAvatar(portrait, monster.template.avatarResource);

            var name = CreateText("Name", panel.transform, FormatMonsterName(monster), 24, FontStyle.Bold, TextAnchor.MiddleLeft, RankColor(monster.rank));
            SetRect(name.rectTransform, new Vector2(0.36f, 0.68f), new Vector2(0.95f, 0.92f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var rankTag = CreateText("RankTag", panel.transform, RankName(monster.rank), 19, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            SetRect(rankTag.rectTransform, new Vector2(0.78f, 0.7f), new Vector2(0.95f, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var rankTagBack = CreatePanel("RankTagBack", panel.transform, RankTagColor(monster.rank));
            rankTagBack.transform.SetSiblingIndex(rankTag.transform.GetSiblingIndex());
            SetRect(rankTagBack.rectTransform, new Vector2(0.78f, 0.7f), new Vector2(0.95f, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var role = CreateText("Role", panel.transform, monster.template.role, 18, FontStyle.Normal, TextAnchor.MiddleLeft, MutedTextColor);
            SetRect(role.rectTransform, new Vector2(0.36f, 0.52f), new Vector2(0.95f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var statsRoot = CreateEmpty("Stats", panel.transform);
            SetRect(statsRoot, new Vector2(0.36f, 0.22f), new Vector2(0.95f, 0.52f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            PopulateStatsGrid(statsRoot, monster.stats, 17);

            var talentButton = CreatePanel("TalentButton", panel.transform, new Color(0.035f, 0.07f, 0.095f, 0.88f));
            SetRect(talentButton.rectTransform, new Vector2(0.36f, 0.06f), new Vector2(0.95f, 0.2f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var talentAction = talentButton.gameObject.AddComponent<Button>();
            talentAction.targetGraphic = talentButton;
            ApplyButtonColors(talentAction, RankTagColor(monster.rank));
            talentAction.onClick.AddListener(() => ShowMonsterTalent(monster));
            var talentText = CreateText("Label", talentButton.transform, "天赋：" + FormatTalentName(monster.template.talent), 17, FontStyle.Bold, TextAnchor.MiddleLeft, TextColor);
            SetRect(talentText.rectTransform, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        private void ShowMonsterTalent(MonsterInstance monster)
        {
            logText.text = FormatTalentName(monster.template.talent) + "\n"
                           + monster.template.talent.description + "\n"
                           + "属性：" + FormatTalentEffects(monster.template.talent, 1)
                           + "\n击败后获取概率：" + Mathf.RoundToInt(DropChance(monster.rank) * 100f) + "%";
        }

        private void FightMonster(int index)
        {
            if (battlePlaying || index < 0 || index >= monsters.Count)
            {
                return;
            }

            StartCoroutine(PlayBattle(monsters[index]));
        }

        private IEnumerator PlayBattle(MonsterInstance monster)
        {
            battlePlaying = true;
            battlePanel.SetActive(true);
            battleContinueButton.gameObject.SetActive(false);
            battleContinueButton.onClick.RemoveAllListeners();

            battlePlayerAvatar.color = Color.white;
            ApplyAvatar(battlePlayerAvatar, AvatarResourceForCharacter(RunState.CharacterId));
            battleMonsterAvatar.color = Color.white;
            ApplyAvatar(battleMonsterAvatar, monster.template.avatarResource);
            battlePlayerNameText.text = RunState.CharacterName;
            battleMonsterNameText.text = FormatMonsterName(monster);
            battleMonsterNameText.color = RankColor(monster.rank);
            battleMonsterTalentText.text = "天赋：" + FormatTalentName(monster.template.talent) + "\n" + FormatTalentEffects(monster.template.talent, 1);

            var playerHp = RunState.CurrentStats.hp;
            var monsterHp = monster.stats.hp;
            var rounds = 0;
            var playerFirst = RunState.CurrentStats.speed >= monster.stats.speed;
            UpdateBattleHp(playerHp, RunState.CurrentStats.hp, monsterHp, monster.stats.hp);
            ClearBattleLog();
            AppendBattleLog("遭遇 " + FormatMonsterName(monster));
            AppendBattleLog("战斗开始");
            yield return new WaitForSeconds(0.45f);

            while (playerHp > 0 && monsterHp > 0 && rounds < 80)
            {
                rounds++;
                AppendBattleLog(ColorText("第 " + rounds + " 回合", DamageColor));

                if (playerFirst)
                {
                    yield return PerformAttackSequence(RunState.CurrentStats, monster.stats, battlePlayerAvatar.rectTransform, battleMonsterAvatar.rectTransform, false, damage => monsterHp = Mathf.Max(0, monsterHp - damage), heal => playerHp = Mathf.Min(RunState.CurrentStats.hp, playerHp + heal), () => monsterHp > 0, () => UpdateBattleHp(playerHp, RunState.CurrentStats.hp, monsterHp, monster.stats.hp));
                    if (monsterHp > 0)
                    {
                        yield return PerformAttackSequence(monster.stats, RunState.CurrentStats, battleMonsterAvatar.rectTransform, battlePlayerAvatar.rectTransform, true, damage => playerHp = Mathf.Max(0, playerHp - damage), heal => monsterHp = Mathf.Min(monster.stats.hp, monsterHp + heal), () => playerHp > 0, () => UpdateBattleHp(playerHp, RunState.CurrentStats.hp, monsterHp, monster.stats.hp));
                    }
                }
                else
                {
                    yield return PerformAttackSequence(monster.stats, RunState.CurrentStats, battleMonsterAvatar.rectTransform, battlePlayerAvatar.rectTransform, true, damage => playerHp = Mathf.Max(0, playerHp - damage), heal => monsterHp = Mathf.Min(monster.stats.hp, monsterHp + heal), () => playerHp > 0, () => UpdateBattleHp(playerHp, RunState.CurrentStats.hp, monsterHp, monster.stats.hp));
                    if (playerHp > 0)
                    {
                        yield return PerformAttackSequence(RunState.CurrentStats, monster.stats, battlePlayerAvatar.rectTransform, battleMonsterAvatar.rectTransform, false, damage => monsterHp = Mathf.Max(0, monsterHp - damage), heal => playerHp = Mathf.Min(RunState.CurrentStats.hp, playerHp + heal), () => monsterHp > 0, () => UpdateBattleHp(playerHp, RunState.CurrentStats.hp, monsterHp, monster.stats.hp));
                    }
                }

                yield return new WaitForSeconds(0.2f);
            }

            if (playerHp <= 0)
            {
                AppendBattleLog(ColorText("挑战失败", CriticalColor));
                yield return new WaitForSeconds(0.45f);
                battlePanel.SetActive(false);
                battlePlaying = false;
                ShowDefeatOverlay(monster, rounds);
                yield break;
            }

            RunState.RecordMonsterDefeated();
            var message = "战胜了 " + FormatMonsterName(monster) + "，用时 " + rounds + " 回合。";

            if (UnityEngine.Random.value < DropChance(monster.rank))
            {
                var wasMax = RunState.IsTalentAtMax(monster.template.talent.id);
                var level = RunState.AddTalent(monster.template.talent);
                message += wasMax
                    ? "\n天赋已达到上限：" + FormatTalentName(monster.template.talent) + " Lv." + level
                    : "\n获得天赋：" + FormatTalentName(monster.template.talent) + " Lv." + level + "/" + monster.template.talent.MaxLevel + "（" + FormatTalentEffects(monster.template.talent, 1) + "）";
            }
            else
            {
                message += "\n没有获得怪物天赋。";
            }

            monsters.Remove(monster);
            var floorCleared = monsters.Count == 0;
            if (floorCleared)
            {
                RunState.AdvanceFloor();
                message += "\n本层怪物已全部击败。";
            }
            else
            {
                message += "\n本层还剩 " + monsters.Count + " 只怪物。";
            }

            AppendBattleLog(ColorText("胜利", LifestealColor));
            AppendBattleLog(message);
            battleContinueButton.gameObject.SetActive(true);
            battleContinueButton.onClick.AddListener(() =>
            {
                battlePanel.SetActive(false);
                battlePlaying = false;
                if (floorCleared)
                {
                    GenerateFloor(message + "\n已进入第 " + RunState.Floor + " 层。");
                }
                else
                {
                    RefreshFloorView();
                    logText.text = message;
                }
            });
        }

        private IEnumerator PerformAttackSequence(CharacterStats attacker, CharacterStats defender, RectTransform attackerAvatar, RectTransform targetAvatar, bool hitPlayer, Action<int> applyDamage, Action<int> healAttacker, Func<bool> targetAlive, UnityAction refreshHp)
        {
            const int maxComboCount = 6;
            const float attackStepDelay = 1.5f;
            var comboCount = 0;
            while (true)
            {
                var result = RollAttack(attacker, defender);
                StartCoroutine(ShakeAvatar(attackerAvatar, result.critical));
                if (result.evaded)
                {
                    AppendBattleLog(ActorText(!hitPlayer) + " 攻击 " + ActorText(hitPlayer));
                    AppendBattleLog(ActorText(hitPlayer) + ColorText(" 闪避了攻击！", EvadeColor));
                    StartCoroutine(SpawnFloatingText(targetAvatar, "闪避", new Color(0.55f, 0.9f, 1f), 34, false));
                    yield return new WaitForSeconds(attackStepDelay);
                }
                else
                {
                    applyDamage(result.damage);
                    var heal = Mathf.FloorToInt(result.damage * Mathf.Clamp(attacker.lifesteal, 0, TalentRules.MaxLifesteal) / 100f);
                    if (heal > 0)
                    {
                        healAttacker(heal);
                    }

                    refreshHp();
                    AppendBattleLog(ActorText(!hitPlayer) + " 攻击 " + ActorText(hitPlayer) + "，造成 " + ColorText(result.damage.ToString(), DamageColor) + " 点伤害");
                    if (result.critical)
                    {
                        AppendBattleLog(ColorText("暴击！", CriticalColor));
                    }

                    if (heal > 0)
                    {
                        AppendBattleLog(ColorText("吸血恢复 " + heal + " 点生命", LifestealColor));
                        StartCoroutine(SpawnFloatingText(attackerAvatar, "+" + heal, new Color(0.32f, 1f, 0.48f), 28, false));
                    }

                    StartCoroutine(FlashAvatar(hitPlayer ? battlePlayerFlash : battleMonsterFlash, result.critical));
                    StartCoroutine(SpawnFloatingDamage(targetAvatar, result.damage, result.critical));
                    yield return new WaitForSeconds(attackStepDelay);
                }

                if (!targetAlive() || comboCount >= maxComboCount || UnityEngine.Random.Range(0, 100) >= Mathf.Clamp(attacker.combo, 0, TalentRules.MaxCombo))
                {
                    break;
                }

                comboCount++;
                AppendBattleLog(ActorText(!hitPlayer) + " " + ColorText("触发连击！", ComboColor));
                yield return new WaitForSeconds(0.3f);
            }
        }

        private void ShowDefeatOverlay(MonsterInstance monster, int rounds)
        {
            defeatOverlay.SetActive(true);
            defeatTitleText.text = "挑战失败";
            defeatStatsText.text = "败给：" + FormatMonsterName(monster) + "\n"
                                   + "到达：第 " + RunState.Floor + " 层\n"
                                   + "击败：" + RunState.DefeatedMonsters + " 只\n"
                                   + "回合：" + rounds;
            defeatTalentText.text = FormatTalentList();
            defeatHintText.text = "点击任意位置返回角色选择";
        }

        private void ReturnToCharacterSelect()
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.BackToCharacterSelect();
            }
            else
            {
                RunState.ResetRun();
            }
        }

        private static AttackResult RollAttack(CharacterStats attacker, CharacterStats defender)
        {
            if (UnityEngine.Random.Range(0, 100) < Mathf.Clamp(defender.evade, 0, TalentRules.MaxEvade))
            {
                return new AttackResult { damage = 0, critical = false, evaded = true };
            }

            var damage = Mathf.Max(1, attacker.attack - Mathf.FloorToInt(defender.defense * 0.55f));
            var critical = UnityEngine.Random.Range(0, 100) < Mathf.Clamp(attacker.crit, 0, TalentRules.MaxCrit);
            if (critical)
            {
                damage *= 2;
            }

            return new AttackResult { damage = damage, critical = critical, evaded = false };
        }

        private void UpdateBattleHp(int playerHp, int playerMaxHp, int monsterHp, int monsterMaxHp)
        {
            battlePlayerHpText.text = "生命 " + playerHp + " / " + playerMaxHp;
            battleMonsterHpText.text = "生命 " + monsterHp + " / " + monsterMaxHp;
            SetHealthFill(battlePlayerHpFill, playerHp, playerMaxHp);
            SetHealthFill(battleMonsterHpFill, monsterHp, monsterMaxHp);
        }

        private void ClearBattleLog()
        {
            battleLogLines.Clear();
            if (battleStatusText != null)
            {
                battleStatusText.text = string.Empty;
            }
        }

        private void AppendBattleLog(string message)
        {
            if (battleStatusText == null)
            {
                return;
            }

            battleLogLines.Add(message);
            if (battleLogLines.Count > 80)
            {
                battleLogLines.RemoveAt(0);
            }

            battleStatusText.text = string.Join("\n", battleLogLines);
            var lineHeight = Mathf.Max(28f, battleStatusText.fontSize + 8f);
            var visibleLines = 0;
            for (var i = 0; i < battleLogLines.Count; i++)
            {
                visibleLines += 1;
                for (var c = 0; c < battleLogLines[i].Length; c++)
                {
                    if (battleLogLines[i][c] == '\n')
                    {
                        visibleLines++;
                    }
                }
            }

            var contentHeight = Mathf.Max(180f, visibleLines * lineHeight + 18f);
            battleLogContent.sizeDelta = new Vector2(0f, contentHeight);
            StartCoroutine(ScrollBattleLogToBottom());
        }

        private IEnumerator ScrollBattleLogToBottom()
        {
            yield return null;
            if (battleLogScroll != null)
            {
                battleLogScroll.verticalNormalizedPosition = 0f;
            }
        }

        private static void SetHealthFill(Image fill, int hp, int maxHp)
        {
            var ratio = maxHp <= 0 ? 0f : Mathf.Clamp01((float)hp / maxHp);
            fill.rectTransform.anchorMax = new Vector2(ratio, 1f);
            fill.color = ratio > 0.55f
                ? new Color(0.24f, 0.78f, 0.28f)
                : ratio > 0.25f
                    ? new Color(0.95f, 0.65f, 0.18f)
                    : new Color(0.9f, 0.18f, 0.14f);
        }

        private IEnumerator ShakeAvatar(RectTransform target, bool critical)
        {
            var origin = target.anchoredPosition;
            var duration = critical ? 0.36f : 0.22f;
            var strength = critical ? 18f : 9f;
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                target.anchoredPosition = origin + new Vector2(UnityEngine.Random.Range(-strength, strength), UnityEngine.Random.Range(-strength * 0.45f, strength * 0.45f));
                yield return null;
            }

            target.anchoredPosition = origin;
        }

        private static IEnumerator FlashAvatar(Image target, bool critical)
        {
            if (target == null)
            {
                yield break;
            }

            var duration = critical ? 0.18f : 0.12f;
            var hold = critical ? 0.045f : 0.025f;
            target.color = new Color(1f, 1f, 1f, critical ? 0.9f : 0.72f);
            yield return new WaitForSeconds(hold);

            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                target.color = Color.Lerp(target.color, new Color(1f, 1f, 1f, 0f), t);
                yield return null;
            }

            target.color = new Color(1f, 1f, 1f, 0f);
        }

        private IEnumerator SpawnFloatingDamage(RectTransform target, int damage, bool critical)
        {
            yield return SpawnFloatingText(target, critical ? "暴击 -" + damage : "-" + damage, critical ? new Color(1f, 0.18f, 0.12f) : new Color(1f, 0.88f, 0.28f), critical ? 44 : 32, critical);
        }

        private IEnumerator SpawnFloatingText(RectTransform target, string value, Color textColor, int fontSize, bool critical)
        {
            var text = CreateText("FloatingText", target.parent, value, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, textColor);
            var rect = text.rectTransform;
            rect.anchorMin = target.anchorMin;
            rect.anchorMax = target.anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(300f, 90f);
            rect.anchoredPosition = target.anchoredPosition + new Vector2(0f, target.rect.height * 0.38f);
            rect.localScale = Vector3.one * 0.45f;

            var start = rect.anchoredPosition;
            var end = start + new Vector2(0f, critical ? 120f : 82f);
            var color = text.color;
            var elapsed = 0f;
            var duration = critical ? 0.9f : 0.72f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var punch = Mathf.Sin(Mathf.Clamp01(t / 0.22f) * Mathf.PI);
                var shake = critical ? Mathf.Sin(t * 80f) * (1f - t) * 18f : 0f;
                rect.anchoredPosition = Vector2.Lerp(start, end, 1f - Mathf.Pow(1f - t, 2f)) + new Vector2(shake, punch * 16f);
                var scale = t < 0.22f
                    ? Mathf.Lerp(0.45f, critical ? 1.45f : 1.28f, t / 0.22f)
                    : Mathf.Lerp(critical ? 1.45f : 1.28f, 1f, (t - 0.22f) / 0.78f);
                rect.localScale = Vector3.one * scale;
                text.color = new Color(color.r, color.g, color.b, 1f - t);
                yield return null;
            }

            Destroy(text.gameObject);
        }

        private static void PopulateStatsGrid(RectTransform root, CharacterStats stats, int fontSize)
        {
            ClearChildren(root);
            CreateStatRow(root, 0, "生命", stats.hp, string.Empty, "攻击", stats.attack, string.Empty, fontSize);
            CreateStatRow(root, 1, "防御", stats.defense, string.Empty, "速度", stats.speed, string.Empty, fontSize);
            CreateStatRow(root, 2, "暴击", stats.crit, "%", "闪避", stats.evade, "%", fontSize);
            CreateStatRow(root, 3, "连击", stats.combo, "%", "吸血", stats.lifesteal, "%", fontSize);
        }

        private static void CreateStatRow(RectTransform root, int row, string leftLabel, int leftValue, string leftSuffix, string rightLabel, int rightValue, string rightSuffix, int fontSize)
        {
            var rowHeight = 1f / 4f;
            var yMax = 1f - row * rowHeight;
            var yMin = yMax - rowHeight;
            CreateStatText(root, leftLabel, new Vector2(0f, yMin), new Vector2(0.12f, yMax), TextAnchor.MiddleLeft, fontSize, MutedTextColor);
            CreateStatText(root, FormatStatValue(leftValue, leftSuffix), new Vector2(0.12f, yMin), new Vector2(0.27f, yMax), TextAnchor.MiddleRight, fontSize, TextColor);
            CreateStatText(root, rightLabel, new Vector2(0.34f, yMin), new Vector2(0.46f, yMax), TextAnchor.MiddleLeft, fontSize, MutedTextColor);
            CreateStatText(root, FormatStatValue(rightValue, rightSuffix), new Vector2(0.46f, yMin), new Vector2(0.61f, yMax), TextAnchor.MiddleRight, fontSize, TextColor);
        }

        private static void CreateStatText(RectTransform root, string value, Vector2 anchorMin, Vector2 anchorMax, TextAnchor alignment, int fontSize, Color color)
        {
            var text = CreateText("Stat", root, value, fontSize, FontStyle.Bold, alignment, color);
            SetRect(text.rectTransform, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        private static string FormatStatValue(int value, string suffix)
        {
            return value + suffix;
        }

        private static string FormatBonus(CharacterStats bonus)
        {
            var parts = new List<string>();
            AddBonus(parts, "生命", bonus.hp, string.Empty);
            AddBonus(parts, "攻击", bonus.attack, string.Empty);
            AddBonus(parts, "防御", bonus.defense, string.Empty);
            AddBonus(parts, "速度", bonus.speed, string.Empty);
            AddBonus(parts, "暴击", bonus.crit, "%");
            AddBonus(parts, "闪避", bonus.evade, "%");
            AddBonus(parts, "连击", bonus.combo, "%");
            AddBonus(parts, "吸血", bonus.lifesteal, "%");
            return parts.Count == 0 ? "无属性" : string.Join("  ", parts);
        }

        private static TalentData CreateTalent(string id, string name, string description, TalentRarity rarity, TalentCategory focus)
        {
            return new TalentData
            {
                id = id,
                name = name,
                description = description,
                rarity = rarity,
                category = focus,
                effects = RollEffects(rarity, focus)
            };
        }

        private static TalentEffect[] RollEffects(TalentRarity rarity, TalentCategory focus)
        {
            var effects = new TalentEffect[TalentRules.EffectCountFor(rarity)];
            for (var i = 0; i < effects.Length; i++)
            {
                var category = UnityEngine.Random.value < 0.55f ? focus : RandomEffectCategory();
                if (category == TalentCategory.Hybrid)
                {
                    category = RandomEffectCategory();
                }

                effects[i] = new TalentEffect { category = category, value = RollEffectValue(rarity, category) };
            }

            return effects;
        }

        private static TalentCategory RandomEffectCategory()
        {
            switch (UnityEngine.Random.Range(0, 8))
            {
                case 0: return TalentCategory.Health;
                case 1: return TalentCategory.Attack;
                case 2: return TalentCategory.Defense;
                case 3: return TalentCategory.Speed;
                case 4: return TalentCategory.Crit;
                case 5: return TalentCategory.Evade;
                case 6: return TalentCategory.Combo;
                default: return TalentCategory.Lifesteal;
            }
        }

        private static int RollEffectValue(TalentRarity rarity, TalentCategory category)
        {
            var tier = rarity == TalentRarity.Legendary ? 3 : rarity == TalentRarity.Epic ? 2 : rarity == TalentRarity.Rare ? 1 : 0;
            switch (category)
            {
                case TalentCategory.Health:
                    return UnityEngine.Random.Range(10 + tier * 4, 17 + tier * 7);
                case TalentCategory.Attack:
                    return UnityEngine.Random.Range(1 + tier, 4 + tier * 2);
                case TalentCategory.Defense:
                case TalentCategory.Speed:
                    return UnityEngine.Random.Range(1 + tier / 2, 3 + tier);
                case TalentCategory.Crit:
                case TalentCategory.Evade:
                case TalentCategory.Combo:
                case TalentCategory.Lifesteal:
                    return UnityEngine.Random.Range(2 + tier, 5 + tier);
                default:
                    return 1;
            }
        }

        private static string FormatTalentEffects(TalentData talent, int level)
        {
            if (talent.effects == null || talent.effects.Length == 0)
            {
                return FormatBonus(talent.TotalBonus.Scale(level));
            }

            var parts = new List<string>();
            foreach (var effect in talent.effects)
            {
                parts.Add(EffectName(effect.category) + " +" + effect.value * level + EffectSuffix(effect.category));
            }

            return ColorText(string.Join("  ", parts), NormalTextHex);
        }

        private static string EffectName(TalentCategory category)
        {
            switch (category)
            {
                case TalentCategory.Health: return "生命";
                case TalentCategory.Attack: return "攻击";
                case TalentCategory.Defense: return "防御";
                case TalentCategory.Speed: return "速度";
                case TalentCategory.Crit: return "暴击";
                case TalentCategory.Evade: return "闪避";
                case TalentCategory.Combo: return "连击";
                case TalentCategory.Lifesteal: return "吸血";
                default: return "属性";
            }
        }

        private static string EffectSuffix(TalentCategory category)
        {
            return category == TalentCategory.Crit || category == TalentCategory.Evade || category == TalentCategory.Combo || category == TalentCategory.Lifesteal ? "%" : string.Empty;
        }

        private static float DropChance(MonsterRank rank)
        {
            if (rank == MonsterRank.Boss)
            {
                return 1f;
            }

            return rank == MonsterRank.Elite ? 0.6f : 0.3f;
        }

        private static string FormatMonsterName(MonsterInstance monster)
        {
            return "Lv." + monster.level + " " + monster.template.name;
        }

        private static string RankName(MonsterRank rank)
        {
            switch (rank)
            {
                case MonsterRank.Elite:
                    return "精英";
                case MonsterRank.Boss:
                    return "Boss";
                default:
                    return "普通";
            }
        }

        private static Color RankColor(MonsterRank rank)
        {
            switch (rank)
            {
                case MonsterRank.Elite:
                    return new Color(0.72f, 0.48f, 0.95f);
                case MonsterRank.Boss:
                    return new Color(1f, 0.28f, 0.18f);
                default:
                    return HighlightColor;
            }
        }

        private static Color RankPanelColor(MonsterRank rank)
        {
            switch (rank)
            {
                case MonsterRank.Elite:
                    return new Color(0.16f, 0.105f, 0.24f);
                case MonsterRank.Boss:
                    return new Color(0.24f, 0.09f, 0.095f);
                default:
                    return PanelColor;
            }
        }

        private static Color RankTagColor(MonsterRank rank)
        {
            switch (rank)
            {
                case MonsterRank.Elite:
                    return new Color(0.52f, 0.3f, 0.86f);
                case MonsterRank.Boss:
                    return new Color(0.86f, 0.18f, 0.14f);
                default:
                    return new Color(0.78f, 0.52f, 0.18f);
            }
        }

        private static string FormatTalentName(TalentData talent)
        {
            return ColorText(talent.name, TalentColor(talent.rarity));
        }

        private static string TalentColor(TalentRarity rarity)
        {
            switch (rarity)
            {
                case TalentRarity.Rare:
                    return "#52A8FF";
                case TalentRarity.Epic:
                    return "#B87AFF";
                case TalentRarity.Legendary:
                    return "#FFB12E";
                default:
                    return "#F5AD47";
            }
        }

        private static string ActorText(bool isPlayer)
        {
            return ColorText(isPlayer ? "玩家" : "怪物", isPlayer ? PlayerColor : MonsterColor);
        }

        private static string ColorText(string value, string color)
        {
            return "<color=" + color + ">" + value + "</color>";
        }

        private GameObject CreateBattlePanel(Transform parent)
        {
            var panel = CreatePanel("BattlePanel", parent, BattleOverlayColor);
            Stretch(panel.rectTransform);

            var title = CreateText("BattleTitle", panel.transform, "战斗", 44, FontStyle.Bold, TextAnchor.MiddleCenter, HighlightColor);
            SetRect(title.rectTransform, new Vector2(0.1f, 0.9f), new Vector2(0.9f, 0.98f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var playerBox = CreatePanel("PlayerBox", panel.transform, PanelColor);
            SetRect(playerBox.rectTransform, new Vector2(0.06f, 0.48f), new Vector2(0.46f, 0.84f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            battlePlayerNameText = CreateText("Name", playerBox.transform, string.Empty, 26, FontStyle.Bold, TextAnchor.MiddleCenter, TextColor);
            SetRect(battlePlayerNameText.rectTransform, new Vector2(0.08f, 0.8f), new Vector2(0.92f, 0.96f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            battlePlayerAvatar = CreatePanel("Avatar", playerBox.transform, AvatarBackColor);
            SetRect(battlePlayerAvatar.rectTransform, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.8f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            battlePlayerFlash = CreatePanel("Flash", battlePlayerAvatar.transform, new Color(1f, 1f, 1f, 0f));
            Stretch(battlePlayerFlash.rectTransform);
            battlePlayerFlash.raycastTarget = false;
            battlePlayerHpFill = CreateHealthBar(playerBox.transform);
            battlePlayerHpText = CreateText("Hp", playerBox.transform, string.Empty, 26, FontStyle.Bold, TextAnchor.MiddleCenter, TextColor);
            SetRect(battlePlayerHpText.rectTransform, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.17f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var monsterBox = CreatePanel("MonsterBox", panel.transform, PanelColor);
            SetRect(monsterBox.rectTransform, new Vector2(0.54f, 0.48f), new Vector2(0.94f, 0.84f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            battleMonsterNameText = CreateText("Name", monsterBox.transform, string.Empty, 26, FontStyle.Bold, TextAnchor.MiddleCenter, TextColor);
            SetRect(battleMonsterNameText.rectTransform, new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.96f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            battleMonsterAvatar = CreatePanel("Avatar", monsterBox.transform, AvatarBackColor);
            SetRect(battleMonsterAvatar.rectTransform, new Vector2(0.1f, 0.42f), new Vector2(0.9f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            battleMonsterFlash = CreatePanel("Flash", battleMonsterAvatar.transform, new Color(1f, 1f, 1f, 0f));
            Stretch(battleMonsterFlash.rectTransform);
            battleMonsterFlash.raycastTarget = false;
            battleMonsterTalentText = CreateText("Talent", monsterBox.transform, string.Empty, 20, FontStyle.Bold, TextAnchor.UpperCenter, TextColor);
            SetRect(battleMonsterTalentText.rectTransform, new Vector2(0.08f, 0.25f), new Vector2(0.92f, 0.41f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            battleMonsterHpFill = CreateHealthBar(monsterBox.transform);
            battleMonsterHpText = CreateText("Hp", monsterBox.transform, string.Empty, 26, FontStyle.Bold, TextAnchor.MiddleCenter, TextColor);
            SetRect(battleMonsterHpText.rectTransform, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.17f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var logPanel = CreatePanel("BattleLogPanel", panel.transform, new Color(0.035f, 0.05f, 0.08f, 0.92f));
            SetRect(logPanel.rectTransform, new Vector2(0.08f, 0.2f), new Vector2(0.92f, 0.44f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            battleLogScroll = logPanel.gameObject.AddComponent<ScrollRect>();
            battleLogScroll.horizontal = false;
            battleLogScroll.vertical = true;
            battleLogScroll.movementType = ScrollRect.MovementType.Clamped;

            var viewport = CreatePanel("Viewport", logPanel.transform, new Color(0f, 0f, 0f, 0f));
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            battleLogScroll.viewport = viewport.rectTransform;

            battleLogContent = CreateEmpty("Content", viewport.transform);
            SetRect(battleLogContent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 180f));
            battleLogScroll.content = battleLogContent;

            battleStatusText = CreateText("BattleLogText", battleLogContent, string.Empty, 22, FontStyle.Bold, TextAnchor.UpperLeft, TextColor);
            SetRect(battleStatusText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-24f, -16f));

            var buttonImage = CreatePanel("ContinueButton", panel.transform, PrimaryButtonColor);
            SetRect(buttonImage.rectTransform, new Vector2(0.28f, 0.08f), new Vector2(0.72f, 0.17f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            battleContinueButton = buttonImage.gameObject.AddComponent<Button>();
            battleContinueButton.targetGraphic = buttonImage;
            ApplyButtonColors(battleContinueButton, PrimaryButtonColor);
            var label = CreateText("Label", buttonImage.transform, "继续", 32, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            Stretch(label.rectTransform);

            panel.gameObject.SetActive(false);
            return panel.gameObject;
        }

        private static Image CreateHealthBar(Transform parent)
        {
            var background = CreatePanel("HpBar", parent, new Color(0.025f, 0.035f, 0.055f));
            SetRect(background.rectTransform, new Vector2(0.1f, 0.18f), new Vector2(0.9f, 0.24f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var fill = CreatePanel("Fill", background.transform, new Color(0.24f, 0.78f, 0.28f));
            SetRect(fill.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            return fill;
        }

        private static string AvatarResourceForCharacter(string characterId)
        {
            switch (characterId)
            {
                case "ranger":
                    return "hero_ranger";
                case "mystic":
                    return "hero_mystic";
                default:
                    return "hero_warrior";
            }
        }

        private GameObject CreateDefeatOverlay(Transform parent)
        {
            var overlay = CreatePanel("DefeatOverlay", parent, new Color(0.02f, 0.03f, 0.055f, 0.96f));
            Stretch(overlay.rectTransform);
            var button = overlay.gameObject.AddComponent<Button>();
            button.targetGraphic = overlay;
            button.onClick.AddListener(ReturnToCharacterSelect);

            var panel = CreatePanel("DefeatPanel", overlay.transform, new Color(0.075f, 0.095f, 0.14f, 0.96f));
            SetRect(panel.rectTransform, new Vector2(0.12f, 0.16f), new Vector2(0.88f, 0.84f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var topLine = CreatePanel("TopLine", panel.transform, new Color(0.86f, 0.18f, 0.14f, 0.9f));
            SetRect(topLine.rectTransform, new Vector2(0f, 0.965f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);

            defeatTitleText = CreateText("Title", panel.transform, string.Empty, 48, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.34f, 0.24f));
            SetRect(defeatTitleText.rectTransform, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.94f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            defeatStatsText = CreateText("Stats", panel.transform, string.Empty, 28, FontStyle.Bold, TextAnchor.UpperLeft, TextColor);
            SetRect(defeatStatsText.rectTransform, new Vector2(0.12f, 0.48f), new Vector2(0.88f, 0.76f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var talentPanel = CreatePanel("TalentPanel", panel.transform, new Color(0.035f, 0.05f, 0.085f, 0.92f));
            SetRect(talentPanel.rectTransform, new Vector2(0.1f, 0.22f), new Vector2(0.9f, 0.46f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            defeatTalentText = CreateText("Talents", talentPanel.transform, string.Empty, 22, FontStyle.Normal, TextAnchor.UpperLeft, TextColor);
            SetRect(defeatTalentText.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            defeatHintText = CreateText("Hint", panel.transform, string.Empty, 22, FontStyle.Bold, TextAnchor.MiddleCenter, MutedTextColor);
            SetRect(defeatHintText.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.18f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
        }

        private static void AddBonus(ICollection<string> parts, string label, int value, string suffix)
        {
            if (value != 0)
            {
                parts.Add(label + " +" + value + suffix);
            }
        }

        private Transform GetScreenParent()
        {
            var parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                return transform;
            }

            var canvasObject = new GameObject("TowerFloorCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 1f;
            return canvasObject.transform;
        }

        private static RectTransform CreateEmpty(string name, Transform parent)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child.GetComponent<RectTransform>();
        }

        private static Image CreatePanel(string name, Transform parent, Color color)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(Image));
            child.transform.SetParent(parent, false);
            var image = child.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void ApplyAvatar(Image image, string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName))
            {
                return;
            }

            var texture = Resources.Load<Texture2D>("Avatars/" + resourceName);
            if (texture == null)
            {
                return;
            }

            image.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            image.preserveAspect = true;
            image.color = Color.white;
        }

        private static Text CreateText(string name, Transform parent, string text, int fontSize, FontStyle style, TextAnchor alignment, Color color)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(Text));
            child.transform.SetParent(parent, false);
            var label = child.GetComponent<Text>();
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.alignment = alignment;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.supportRichText = true;
            var shadow = child.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.36f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return label;
        }

        private static void ApplyButtonColors(Button button, Color color)
        {
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.16f);
            colors.selectedColor = Color.Lerp(color, HighlightColor, 0.18f);
            colors.disabledColor = new Color(0.24f, 0.29f, 0.33f, 0.55f);
            button.colors = colors;
        }

        private static void Stretch(RectTransform rectTransform)
        {
            SetRect(rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        private static void SetRect(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.pivot = pivot;
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = sizeDelta;
        }

        private static void ClearChildren(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }
    }
}
