using UnityEngine;
using TMPro;

// Prefabs own all positions, sizes and sibling order. Only update their display data.
public sealed class KeywordHud
{
    sealed class Counter
    {
        readonly GameObject root;
        readonly TMP_Text label;
        int previous = -1;

        public Counter(Transform parent, string name, CombatTooltip popup, bool player)
        {
            root = parent.Find(name).gameObject;
            label = root.GetComponentInChildren<TMP_Text>(true);
            label.outlineWidth = .22f;
            var icon = root.GetComponentInChildren<KeywordIcon>(true);
            label.color = icon.keyword.Tint();
            string Describe() => CombatDescriptions.Stack(icon.keyword, previous, player);
            HoverTip.Bind(icon, popup, Describe, keyword: icon.keyword);
            HoverTip.Bind(label, popup, Describe, keyword: icon.keyword, anchor: icon.rectTransform);
            Show(0);
        }

        public void Show(int count)
        {
            count = Mathf.Max(0, count);
            if (previous == count) return;
            previous = count;
            if (count > 0) label.text = count.ToString();
            root.SetActive(count > 0);
        }
    }

    readonly Counter calcium, hearty, playerSpicy;
    readonly GameObject preview;
    readonly EnemyPanel[] panels;
    readonly KeywordIcon hintIcon;
    readonly TurnManager turns;
    public readonly CombatTooltip Popup;
    public KeywordHud(TurnManager turns, RectTransform canvas, TMP_Text hint, RectTransform pack)
    {
        this.turns = turns;
        Popup = new CombatTooltip(canvas, pack);
        var health = turns.player.healthBar.transform;
        calcium = new Counter(health, "CALCIUM", Popup, true);
        hearty = new Counter(health, "HEARTY", Popup, true);
        playerSpicy = new Counter(health, "SPICY", Popup, true);
        preview = hint.transform.Find("Ingredient keyword").gameObject;
        hintIcon = preview.GetComponentInChildren<KeywordIcon>(true);
        preview.SetActive(false);
        panels = new EnemyPanel[turns.Enemies.Length];
        for (int i = 0; i < panels.Length; i++)
            panels[i] = new EnemyPanel(turns, i, turns.Actions[i], Popup);
    }

    public void Preview(Ingredient item)
    {
        var keyword = item ? item.PreviewKeyword : CookingKeyword.None;
        preview.SetActive(keyword != CookingKeyword.None);
        if (keyword != CookingKeyword.None) hintIcon.SetKeyword(keyword);
    }

    public void Tick()
    {
        var player = turns.player;
        Popup.Tick(turns.Reading != Popup.InCookbook || player.inventory.Choosing || player.health <= 0 ||
            turns.cookingPot.Throwing || turns.cookingPot.AutoCooking || !Application.isFocused);
        calcium.Show(player.Calcium);
        hearty.Show(player.Hearty);
        playerSpicy.Show(player.Spicy);
        int armor = player.Calcium;
        foreach (var panel in panels) armor = panel.Tick(armor);
    }

    sealed class EnemyPanel
    {
        readonly Enemy foe;
        readonly Counter wilt, spicy;
        readonly RectTransform intent, meter;
        readonly TMP_Text action, nameLabel;
        readonly GameObject diamond;
        readonly int slot;
        readonly bool grouped;
        readonly TurnManager turns;
        int armor;
        int lastDamage = -1;
        Attack lastAction;
        bool selected, predictedSleep;

        public EnemyPanel(TurnManager turns, int index, RectTransform root, CombatTooltip popup)
        {
            this.turns = turns;
            slot = index;
            foe = turns.Enemies[index];
            grouped = turns.Enemies.Length > 1;
            meter = (RectTransform)foe.satiationMeter.transform;
            wilt = new Counter(meter, "WILT", popup, false);
            spicy = new Counter(meter, "Enemy SPICY", popup, false);
            intent = root;
            action = intent.Find("Layout/Value").GetComponent<TMP_Text>();
            nameLabel = intent.Find("Layout/Enemy name").GetComponent<TMP_Text>();
            nameLabel.text = foe.enemyData.enemyName;
            nameLabel.outlineWidth = .22f;
            diamond = nameLabel.transform.Find("Target diamond").gameObject;
            diamond.SetActive(false);
            action.outlineWidth = .22f;
            HoverTip.Bind(action, popup, () => CombatDescriptions.NextAction(foe, turns.player, armor), TooltipKind.Action);
            intent.gameObject.SetActive(false);
            if (!grouped) return;

            BindSelection(action);
            BindSelection(nameLabel);
        }

        void BindSelection(TMP_Text label)
        {
            label.raycastTarget = true;
            var button = label.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(() => turns.ChooseTarget(slot));
        }

        public int Tick(int remainingArmor)
        {
            wilt.Show(foe.Wilt);
            spicy.Show(foe.Spicy);
            bool visible = turns.CanCook && !turns.Reading && foe.Hungry;
            if (intent.gameObject.activeSelf != visible) intent.gameObject.SetActive(visible);
            if (!visible) return remainingArmor;
            armor = remainingArmor;
            var attack = foe.NextAction;
            int raw = attack == null || !foe.WillAct ? 0 : foe.TotalAttackDamage(attack);
            int damage = attack == null ? 0 : foe.PerHit(attack);
            bool target = turns.enemy == foe;
            if (lastAction != attack || lastDamage != damage || selected != target || predictedSleep != !foe.WillAct)
            {
                lastAction = attack;
                lastDamage = damage;
                selected = target;
                predictedSleep = !foe.WillAct;
                diamond.SetActive(target);
                action.text = !foe.WillAct ? "Full after digestion" : AttackIndicator.Describe(attack, damage);
            }
            return Mathf.Max(0, armor - raw);
        }
    }
}
