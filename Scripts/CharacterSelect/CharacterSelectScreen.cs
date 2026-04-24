using System;
using System.Collections.Generic;
using ClimbTo100.Runtime;
using ClimbTo100.Shared;
using ClimbTo100.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ClimbTo100.CharacterSelect
{
    public sealed class CharacterSelectScreen : MonoBehaviour
    {
        [Serializable]
        private struct CharacterTemplate
        {
            public string id;
            public string displayName;
            public string role;
            public string avatarResource;
            public Color accentColor;
            public CharacterStats baseStats;
        }

        private sealed class CardView
        {
            public Button button;
            public Image frame;
            public Image portrait;
            public Text nameText;
            public Text roleText;
            public RectTransform statsRoot;
            public Text[] statValueTexts;
            public Text talentText;
        }

        private readonly List<CardView> cardViews = new List<CardView>();
        private CharacterTemplate[] characters;
        private TalentData[] talents;
        private int[] talentIndexes;
        private int selectedIndex = -1;
        private bool compactLayout;
        private Button startButton;
        private Text selectionText;

        private static readonly Color BackgroundColor = new Color(0.035f, 0.045f, 0.075f);
        private static readonly Color PanelColor = new Color(0.095f, 0.125f, 0.18f);
        private static readonly Color TextColor = new Color(0.96f, 0.92f, 0.82f);
        private static readonly Color MutedTextColor = new Color(0.58f, 0.68f, 0.78f);
        private static readonly Color HighlightColor = new Color(0.96f, 0.68f, 0.28f);
        private static readonly Color SelectedFrameColor = new Color(0.1f, 0.78f, 0.82f, 0.32f);
        private static readonly Color PrimaryButtonColor = new Color(0.08f, 0.58f, 0.38f);
        private static readonly Color SecondaryButtonColor = new Color(0.1f, 0.5f, 0.64f);
        private static readonly Color AvatarFallbackColor = new Color(0.13f, 0.17f, 0.24f);
        private const string NormalTextHex = "#F5EBD1";

        private void Awake()
        {
            BuildData();
            talentIndexes = new int[characters.Length];
            BuildLayout();
            RerollTalents();
            SelectCharacter(0);
        }

        private void BuildData()
        {
            characters = new[]
            {
                new CharacterTemplate
                {
                    id = "warrior",
                    displayName = "铁拳壮汉",
                    role = "高生命 / 稳定防御",
                    avatarResource = "hero_warrior",
                    accentColor = new Color(0.66f, 0.23f, 0.18f),
                    baseStats = new CharacterStats { hp = 118, attack = 15, defense = 11, speed = 7, crit = 4, evade = 2, combo = 2 }
                },
                new CharacterTemplate
                {
                    id = "ranger",
                    displayName = "疾风游侠",
                    role = "高速度 / 暴击闪避",
                    avatarResource = "hero_ranger",
                    accentColor = new Color(0.2f, 0.55f, 0.45f),
                    baseStats = new CharacterStats { hp = 90, attack = 17, defense = 6, speed = 14, crit = 10, evade = 8, combo = 4 }
                },
                new CharacterTemplate
                {
                    id = "mystic",
                    displayName = "秘术学徒",
                    role = "技能强化 / 回复成长",
                    avatarResource = "hero_mystic",
                    accentColor = new Color(0.38f, 0.32f, 0.68f),
                    baseStats = new CharacterStats { hp = 82, attack = 20, defense = 5, speed = 10, crit = 7, evade = 4, combo = 3, lifesteal = 4 }
                }
            };

            BuildTalentPool();
        }

        private void BuildTalentPool()
        {
            talents = new[]
            {
                CreateTalent("brute_force", "蛮力开局", "更容易打穿前几层。", TalentRarity.Common, TalentCategory.Attack),
                CreateTalent("thick_skin", "厚皮体质", "提高容错，适合稳扎稳打。", TalentRarity.Common, TalentCategory.Health),
                CreateTalent("light_gear", "轻装上阵", "速度优势更明显。", TalentRarity.Common, TalentCategory.Speed),
                CreateTalent("sharp_eye", "鹰眼", "提高暴击爆发。", TalentRarity.Common, TalentCategory.Crit),
                CreateTalent("shadow_step", "疾影步", "提高闪避能力。", TalentRarity.Rare, TalentCategory.Evade),
                CreateTalent("blood_fang", "血牙", "攻击时偷取生命。", TalentRarity.Rare, TalentCategory.Lifesteal),
                CreateTalent("battle_instinct", "战斗直觉", "攻防节奏全面强化。", TalentRarity.Rare, TalentCategory.Hybrid),
                CreateTalent("double_slash", "二连斩", "攻击后有机会继续攻击。", TalentRarity.Epic, TalentCategory.Combo),
                CreateTalent("scarlet_oath", "猩红契约", "吸血、攻击和暴击并重。", TalentRarity.Epic, TalentCategory.Lifesteal),
                CreateTalent("wind_dance", "风舞", "速度、闪避和连击混合成长。", TalentRarity.Epic, TalentCategory.Speed),
                CreateTalent("war_soul", "不屈战魂", "高品质综合强化。", TalentRarity.Legendary, TalentCategory.Hybrid),
                CreateTalent("endless_combo", "无尽连打", "围绕连击展开的传说天赋。", TalentRarity.Legendary, TalentCategory.Combo)
            };
        }

        private void BuildLayout()
        {
            var screenParent = GetScreenParent(out var canvasRect);
            var isPortrait = canvasRect.height > canvasRect.width;
            compactLayout = isPortrait;
            var root = CreatePanel("Root", screenParent, BackgroundColor);
            Stretch(root.rectTransform);

            var title = CreateText("Title", root.transform, "是男人就上100层", isPortrait ? 46 : 44, FontStyle.Bold, TextAnchor.MiddleCenter, TextColor);
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, isPortrait ? -38f : -54f), new Vector2(800f, isPortrait ? 56f : 80f));

            var subtitle = CreateText("Subtitle", root.transform, "选择角色，抽取天赋，然后开始爬塔", isPortrait ? 24 : 20, FontStyle.Normal, TextAnchor.MiddleCenter, MutedTextColor);
            SetRect(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, isPortrait ? -112f : -105f), new Vector2(800f, isPortrait ? 34f : 40f));

            var cardsRoot = CreateEmpty("Cards", root.transform);
            SetRect(cardsRoot, isPortrait ? new Vector2(0.04f, 0.27f) : new Vector2(0.03f, 0.26f), isPortrait ? new Vector2(0.96f, 0.82f) : new Vector2(0.78f, 0.84f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            if (isPortrait)
            {
                var layout = cardsRoot.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 10f;
                layout.padding = new RectOffset(6, 6, 6, 6);
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
            }
            else
            {
                var layout = cardsRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 22f;
                layout.padding = new RectOffset(8, 8, 8, 8);
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
            }

            for (var i = 0; i < characters.Length; i++)
            {
                cardViews.Add(CreateCard(cardsRoot.transform, i, isPortrait));
            }

            var sidePanel = CreatePanel("TalentPanel", root.transform, PanelColor);
            SetRect(sidePanel.rectTransform, isPortrait ? new Vector2(0.04f, 0.13f) : new Vector2(0.8f, 0.26f), isPortrait ? new Vector2(0.96f, 0.25f) : new Vector2(0.97f, 0.84f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var sideTitle = CreateText("TalentTitle", sidePanel.transform, "随机天赋", isPortrait ? 30 : 28, FontStyle.Bold, isPortrait ? TextAnchor.MiddleLeft : TextAnchor.UpperCenter, HighlightColor);
            SetRect(sideTitle.rectTransform, isPortrait ? new Vector2(0.04f, 0.48f) : new Vector2(0.08f, 0.78f), isPortrait ? new Vector2(0.36f, 0.92f) : new Vector2(0.92f, 0.96f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var sideBody = CreateText("TalentBody", sidePanel.transform, isPortrait ? "刷新全部角色天赋。" : "每名角色都会获得一个随机天赋。\n\n首版规则：点击重随机会刷新全部角色的天赋。", isPortrait ? 22 : 19, FontStyle.Normal, TextAnchor.UpperLeft, TextColor);
            SetRect(sideBody.rectTransform, isPortrait ? new Vector2(0.04f, 0.08f) : new Vector2(0.1f, 0.35f), isPortrait ? new Vector2(0.52f, 0.5f) : new Vector2(0.9f, 0.76f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var rerollButton = CreateButton("RerollButton", sidePanel.transform, "重随机", isPortrait ? 30 : 24, SecondaryButtonColor, RerollTalents);
            SetRect(rerollButton.GetComponent<RectTransform>(), isPortrait ? new Vector2(0.58f, 0.18f) : new Vector2(0.11f, 0.17f), isPortrait ? new Vector2(0.94f, 0.82f) : new Vector2(0.89f, 0.29f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            selectionText = CreateText("SelectionText", root.transform, string.Empty, isPortrait ? 24 : 22, FontStyle.Bold, TextAnchor.MiddleCenter, TextColor);
            SetRect(selectionText.rectTransform, isPortrait ? new Vector2(0.04f, 0.075f) : new Vector2(0.2f, 0.12f), isPortrait ? new Vector2(0.96f, 0.125f) : new Vector2(0.8f, 0.2f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            startButton = CreateButton("StartButton", root.transform, "开始爬塔", isPortrait ? 36 : 30, PrimaryButtonColor, StartGame);
            SetRect(startButton.GetComponent<RectTransform>(), isPortrait ? new Vector2(0.22f, 0.02f) : new Vector2(0.36f, 0.04f), isPortrait ? new Vector2(0.78f, 0.07f) : new Vector2(0.64f, 0.12f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        private CardView CreateCard(Transform parent, int index, bool compact)
        {
            var character = characters[index];
            var panel = CreatePanel(character.id + "Card", parent, PanelColor);
            var layoutElement = panel.gameObject.AddComponent<LayoutElement>();
            layoutElement.minWidth = compact ? 260f : 260f;
            layoutElement.minHeight = compact ? 105f : 360f;

            var button = panel.gameObject.AddComponent<Button>();
            var capturedIndex = index;
            button.onClick.AddListener(() => SelectCharacter(capturedIndex));

            var frame = CreatePanel("SelectedFrame", panel.transform, Color.clear);
            Stretch(frame.rectTransform);
            frame.color = new Color(0f, 0f, 0f, 0f);

            var portrait = CreatePanel("Portrait", panel.transform, AvatarFallbackColor);
            SetRect(portrait.rectTransform, compact ? new Vector2(0.03f, 0.08f) : new Vector2(0.06f, 0.63f), compact ? new Vector2(0.31f, 0.9f) : new Vector2(0.94f, 0.96f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            ApplyAvatar(portrait, character.avatarResource);

            var nameText = CreateText("Name", panel.transform, character.displayName, compact ? 34 : 28, FontStyle.Bold, compact ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, TextColor);
            SetRect(nameText.rectTransform, compact ? new Vector2(0.35f, 0.66f) : new Vector2(0.08f, 0.56f), compact ? new Vector2(0.94f, 0.92f) : new Vector2(0.92f, 0.66f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var roleText = CreateText("Role", panel.transform, character.role, compact ? 22 : 18, FontStyle.Normal, compact ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, MutedTextColor);
            SetRect(roleText.rectTransform, compact ? new Vector2(0.35f, 0.52f) : new Vector2(0.08f, 0.49f), compact ? new Vector2(0.94f, 0.67f) : new Vector2(0.92f, 0.57f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var statsRoot = CreateEmpty("Stats", panel.transform);
            SetRect(statsRoot, compact ? new Vector2(0.35f, 0.3f) : new Vector2(0.1f, 0.25f), compact ? new Vector2(0.94f, 0.51f) : new Vector2(0.9f, 0.47f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var statValueTexts = CreateStatsGrid(statsRoot, compact ? 22 : 18);

            var talentText = CreateText("Talent", panel.transform, string.Empty, compact ? 22 : 18, FontStyle.Bold, TextAnchor.UpperLeft, TextColor);
            SetRect(talentText.rectTransform, compact ? new Vector2(0.35f, 0.05f) : new Vector2(0.1f, 0.04f), compact ? new Vector2(0.94f, 0.29f) : new Vector2(0.9f, 0.24f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            return new CardView
            {
                button = button,
                frame = frame,
                portrait = portrait,
                nameText = nameText,
                roleText = roleText,
                statsRoot = statsRoot,
                statValueTexts = statValueTexts,
                talentText = talentText
            };
        }

        private void RerollTalents()
        {
            if (talentIndexes == null || talents == null)
            {
                return;
            }

            BuildTalentPool();
            for (var i = 0; i < talentIndexes.Length; i++)
            {
                talentIndexes[i] = UnityEngine.Random.Range(0, talents.Length);
            }

            RefreshCards();
        }

        private void SelectCharacter(int index)
        {
            selectedIndex = index;
            RefreshCards();
        }

        private void RefreshCards()
        {
            if (cardViews.Count == 0 || talentIndexes == null)
            {
                return;
            }

            for (var i = 0; i < cardViews.Count; i++)
            {
                var view = cardViews[i];
                var character = characters[i];
                var talent = talents[talentIndexes[i]];
                var finalStats = character.baseStats + talent.TotalBonus;
                var selected = i == selectedIndex;

                view.frame.color = selected ? SelectedFrameColor : new Color(0f, 0f, 0f, 0f);
                view.portrait.color = Color.white;
                UpdateStatsGrid(view.statValueTexts, character.baseStats, finalStats);
                view.talentText.text = compactLayout
                    ? FormatTalentName(talent) + "\n" + FormatTalentEffects(talent, 1)
                    : FormatTalentName(talent) + "  上限Lv." + talent.MaxLevel + "\n" + talent.description + "\n" + FormatTalentEffects(talent, 1);
            }

            if (selectionText != null && selectedIndex >= 0)
            {
                selectionText.text = "已选择：" + characters[selectedIndex].displayName + "    天赋：" + FormatTalentName(talents[talentIndexes[selectedIndex]]);
            }

            if (startButton != null)
            {
                startButton.interactable = selectedIndex >= 0;
            }
        }

        private void StartGame()
        {
            if (selectedIndex < 0)
            {
                return;
            }

            var character = characters[selectedIndex];
            var talent = talents[talentIndexes[selectedIndex]];
            PlayerPrefs.SetString("SelectedCharacterId", character.id);
            PlayerPrefs.SetString("SelectedTalentName", talent.name);
            PlayerPrefs.Save();
            RunState.StartRun(character.id, character.displayName, character.baseStats, talent);
            Debug.Log("Start climb with " + character.displayName + " / " + talent.name);

            if (UIManager.Instance != null)
            {
                UIManager.Instance.Open(UIName.TowerFloor);
            }
        }

        private static Text[] CreateStatsGrid(RectTransform root, int fontSize)
        {
            var values = new Text[8];
            CreateStatRow(root, 0, "生命", values, 0, "攻击", 1, fontSize);
            CreateStatRow(root, 1, "防御", values, 2, "速度", 3, fontSize);
            CreateStatRow(root, 2, "暴击", values, 4, "闪避", 5, fontSize);
            CreateStatRow(root, 3, "连击", values, 6, "吸血", 7, fontSize);
            return values;
        }

        private static void CreateStatRow(RectTransform root, int row, string leftLabel, Text[] values, int leftIndex, string rightLabel, int rightIndex, int fontSize)
        {
            var rowHeight = 1f / 4f;
            var yMax = 1f - row * rowHeight;
            var yMin = yMax - rowHeight;
            CreateStatText(root, leftLabel, new Vector2(0f, yMin), new Vector2(0.12f, yMax), TextAnchor.MiddleLeft, fontSize, MutedTextColor);
            values[leftIndex] = CreateStatText(root, string.Empty, new Vector2(0.12f, yMin), new Vector2(0.27f, yMax), TextAnchor.MiddleRight, fontSize, TextColor);
            CreateStatText(root, rightLabel, new Vector2(0.34f, yMin), new Vector2(0.46f, yMax), TextAnchor.MiddleLeft, fontSize, MutedTextColor);
            values[rightIndex] = CreateStatText(root, string.Empty, new Vector2(0.46f, yMin), new Vector2(0.61f, yMax), TextAnchor.MiddleRight, fontSize, TextColor);
        }

        private static Text CreateStatText(RectTransform root, string value, Vector2 anchorMin, Vector2 anchorMax, TextAnchor alignment, int fontSize, Color color)
        {
            var text = CreateText("Stat", root, value, fontSize, FontStyle.Bold, alignment, color);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetRect(text.rectTransform, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return text;
        }

        private static void UpdateStatsGrid(Text[] values, CharacterStats baseStats, CharacterStats finalStats)
        {
            if (values == null || values.Length < 8)
            {
                return;
            }

            values[0].text = FormatStatValue(baseStats.hp, finalStats.hp, string.Empty);
            values[1].text = FormatStatValue(baseStats.attack, finalStats.attack, string.Empty);
            values[2].text = FormatStatValue(baseStats.defense, finalStats.defense, string.Empty);
            values[3].text = FormatStatValue(baseStats.speed, finalStats.speed, string.Empty);
            values[4].text = FormatStatValue(baseStats.crit, finalStats.crit, "%");
            values[5].text = FormatStatValue(baseStats.evade, finalStats.evade, "%");
            values[6].text = FormatStatValue(baseStats.combo, finalStats.combo, "%");
            values[7].text = FormatStatValue(baseStats.lifesteal, finalStats.lifesteal, "%");
        }

        private static string FormatStatValue(int baseValue, int finalValue, string suffix)
        {
            if (finalValue == baseValue)
            {
                return baseValue + suffix;
            }

            return baseValue + suffix + " <color=#7EE0A3>-> " + finalValue + suffix + "</color>";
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
            return parts.Count == 0 ? "无属性变化" : string.Join("  ", parts);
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
                var category = UnityEngine.Random.value < 0.48f ? focus : RandomEffectCategory();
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
            var roll = UnityEngine.Random.Range(0, 8);
            switch (roll)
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
                    return UnityEngine.Random.Range(1 + tier / 2, 3 + tier);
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

        private static string FormatTalentName(TalentData talent)
        {
            return ColorText(talent.name, TalentColor(talent.rarity));
        }

        private static string TalentColor(TalentRarity rarity)
        {
            switch (rarity)
            {
                case TalentRarity.Rare: return "#52A8FF";
                case TalentRarity.Epic: return "#B87AFF";
                case TalentRarity.Legendary: return "#FFB12E";
                default: return "#F5AD47";
            }
        }

        private static string ColorText(string value, string color)
        {
            return "<color=" + color + ">" + value + "</color>";
        }

        private static void AddBonus(ICollection<string> parts, string label, int value, string suffix)
        {
            if (value == 0)
            {
                return;
            }

            parts.Add(label + " +" + value + suffix);
        }

        private static string Delta(int baseValue, int finalValue)
        {
            var value = finalValue - baseValue;
            return value > 0 ? "  <color=#7EE0A3>(+" + value + ")</color>" : string.Empty;
        }

        private Transform GetScreenParent(out Rect canvasRect)
        {
            var parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                canvasRect = parentCanvas.GetComponent<RectTransform>().rect;
                return transform;
            }

            var canvasObject = new GameObject("CharacterSelectCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = canvasObject.GetComponent<RectTransform>().rect;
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

        private static Button CreateButton(string name, Transform parent, string text, int fontSize, Color color, UnityAction action)
        {
            var image = CreatePanel(name, parent, color);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.16f);
            colors.selectedColor = Color.Lerp(color, SelectedFrameColor, 0.22f);
            colors.disabledColor = new Color(0.24f, 0.29f, 0.33f, 0.55f);
            button.colors = colors;

            var label = CreateText("Label", image.transform, text, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            Stretch(label.rectTransform);
            return button;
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
    }
}
