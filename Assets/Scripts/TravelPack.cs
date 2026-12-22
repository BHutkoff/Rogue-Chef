using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class TravelPack : MonoBehaviour
{
    [SerializeField] RectTransform pack;
    [SerializeField] RectTransform canvas;
    [SerializeField] CookingPot pot;
    Inventory bag;
    RectTransform modal, exchange;
    ScrollRect grid;
    TMP_Text capacity, hint, selected;
    TMP_Text relicCount;
    static readonly string[] tabs = { "All", "Fruits", "Vegetables", "Protein", "Dairy", "Grains", "Relics" };
    KeywordHud hud;
    public CombatTooltip Tooltip => hud?.Popup;
    string defaultHint;
    readonly Image[] buttons = new Image[tabs.Length];
    bool ShowingRelics => tab == tabs.Length - 1;
    static readonly Color Violet = new Color32(79, 43, 105, 255);
    static readonly Color Lavender = new Color32(219, 178, 255, 255);
    int tab;
    static readonly Color Ink = new Color32(48, 21, 31, 255);
    static readonly Color Pocket = new Color32(98, 47, 36, 255);
    static readonly Color Gold = new Color32(255, 198, 94, 255);
    static readonly Color Cream = new Color32(255, 235, 191, 255);

    static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);
        return r;
    }

    static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    static TMP_Text Label(Transform parent, string text, float x, float y, float width, float size)
    {
        var label = Box(parent, "Label", x, y, width, size * 1.6f).gameObject.AddComponent<TextMeshProUGUI>();
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.fontSize = size;
        label.color = Cream;
        label.text = text;
        return label;
    }

    static Image ButtonAt(Transform parent, string name, float x, float y, float w, float h, Action action)
    {
        var bg = Panel(parent, name, x, y, w, h, Pocket);
        var button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(() => action());
        Label(bg.transform, name, 0, 0, w, h * .51f);
        return bg;
    }

    static ScrollRect ListAt(Transform parent, float y, float width, float height)
    {
        var area = Panel(parent, "Pockets", 0, y, width, height, Ink).rectTransform;
        return ConfigureScroll(area, width, height);
    }

    static ScrollRect ConfigureScroll(RectTransform area, float width, float height)
    {
        area.gameObject.AddComponent<RectMask2D>();
        var scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = area;
        scroll.horizontal = false;
        scroll.scrollSensitivity = 38;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var content = Box(area, "Contents", 0, 0, width, height);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1);
        scroll.content = content;
        return scroll;
    }

    void Start()
    {
        bag = GetComponent<Inventory>();
        capacity = pack.Find("Capacity").GetComponent<TMP_Text>();
        hint = pack.Find("Hint").GetComponent<TMP_Text>();
        var pockets = (RectTransform)pack.Find("Pockets");
        pockets.Find("Starting inventory preview").gameObject.SetActive(false);
        grid = ConfigureScroll(pockets, pockets.rect.width, pockets.rect.height);
        var tabRow = pack.Find("Tabs");
        relicCount = tabRow.Find("Relics/Badge/Count").GetComponent<TMP_Text>();
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            buttons[i] = tabRow.Find(tabs[i]).GetComponent<Image>();
            var button = buttons[i].gameObject.AddComponent<Button>();
            button.targetGraphic = buttons[i];
            button.onClick.AddListener(() =>
            {
                tab = index;
                grid.StopMovement();
                grid.content.anchoredPosition = Vector2.zero;
                Refresh();
            });
        }
        bag.Changed += Refresh;
        bag.RelicsChanged += Refresh;
        Refresh();
        // Build the playable slots before connecting optional HUD visuals.
        hud = new KeywordHud(pot.turnManager, canvas, hint, pack);
        foreach (var drag in grid.content.GetComponentsInChildren<DraggableIngredient>())
            BindIngredientTip(drag);
    }

    void OnDestroy()
    {
        hud?.Popup.Clear();
        if (bag) bag.Changed -= Refresh;
        if (bag) bag.RelicsChanged -= Refresh;

        if (modal) Destroy(modal.gameObject);
    }

    void Refresh()
    {
        hud?.Popup.Clear();
        capacity.text = $"{bag.Total} / {bag.Capacity}";
        relicCount.text = bag.Relics.Count.ToString();
        for (int i = 0; i < tabs.Length; i++)
        {
            buttons[i].color = i == tabs.Length - 1
                ? (ShowingRelics ? Lavender : Violet)
                : (tab == i ? Gold : Pocket);
            buttons[i].GetComponentInChildren<TMP_Text>().color = tab == i ? Ink : Cream;
        }
        foreach (Transform child in grid.content) Destroy(child.gameObject);
        hud?.Preview(null);
        hint.margin = Vector4.zero;
        if (ShowingRelics) DrawRelics();
        else DrawIngredients();
        if (bag.Choosing && !exchange) ShowExchange();
        else if (!bag.Choosing && exchange) { Destroy(modal.gameObject); modal = exchange = null; }
    }

    void DrawRelics()
    {
        float width = grid.viewport.rect.width;
        float height = grid.viewport.rect.height;
        float offset = 0;
        foreach (var relic in bag.Relics)
        {
            var row = Panel(grid.content, relic.name, 0, -offset, width - 4, 0, Violet).rectTransform;
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(.5f, 1);
            float indent = relic.icon ? 36 : 8;
            if (relic.icon)
            {
                var icon = Panel(row, "Icon", 18 - row.rect.width / 2, -19, 26, 26, Color.white);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f, 1);
                icon.sprite = relic.icon;
                icon.preserveAspect = true;
            }
            var text = Label(row, "", indent, -6, row.rect.width - indent - 6, 10);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = Vector2.up;
            text.alignment = TextAlignmentOptions.TopLeft;
            string title = string.IsNullOrWhiteSpace(relic.relicName) ? relic.name : relic.relicName;
            text.text = $"<color=#FFC65E><size=12>{title}</size></color>\n{relic.description}";
            float lines = text.preferredHeight;
            text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, lines);
            float cardHeight = Mathf.Max(40, lines + 12);
            row.sizeDelta = new Vector2(width - 4, cardHeight);
            offset += cardHeight + 4;
        }
        grid.content.sizeDelta = new Vector2(width, Mathf.Max(height, offset));
        if (bag.Relics.Count == 0)
            Label(grid.content, "No relics collected yet", 0, 0, width - 8, 12).color = Lavender;
        hint.text = offset > height ? "Scroll to see more relics" : "Relics collected this run";
    }

    void DrawIngredients()
    {
        var items = bag.Items.Where(x => tab == 0 || x.category.ToString() == tabs[tab])
            .OrderBy(x => x.ingredientName).ToArray();
        const int columns = 4;
        float cell = grid.viewport.rect.width / columns;
        int visibleRows = Mathf.CeilToInt(grid.viewport.rect.height / cell);
        int rows = Mathf.Max(visibleRows, (items.Length + columns - 1) / columns);
        grid.content.sizeDelta = new Vector2(grid.viewport.rect.width, rows * cell);
        for (int i = 0; i < rows * columns; i++)
        {
            var slot = Panel(grid.content, "Pocket", (i % columns - 1.5f) * cell, -(i / columns + .5f) * cell,
                cell - 3, cell - 3, i < items.Length ? Pocket : new Color32(63, 32, 30, 255));
            slot.rectTransform.anchorMin = slot.rectTransform.anchorMax = new Vector2(.5f, 1);
            if (i >= items.Length) continue;
            var item = items[i];
            slot.name = item.ingredientName;
            var icon = Panel(slot.transform, "Icon", -2, 2, 30, 30, Color.white);
            icon.sprite = item.icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Label(slot.transform, bag.Count(item).ToString(), 10, -10, 19, 11).color = Gold;
            var drag = slot.gameObject.AddComponent<DraggableIngredient>();
            drag.ingredient = item;
            drag.cookingPot = pot;
            drag.pack = this;
            if (hud != null) BindIngredientTip(drag);
        }
        defaultHint = items.Length == 0 ? "No ingredients here" :
            rows > visibleRows ? "Click or drag  •  Scroll for more" : "Click or drag to the pot";
        ShowHint(null);
    }

    void BindIngredientTip(DraggableIngredient drag)
    {
        HoverTip.Bind(drag.GetComponent<Image>(), hud.Popup,
            () => CombatDescriptions.IngredientInfo(drag.ingredient, pot.player.SatiationMultiplier), TooltipKind.Ingredient);
    }

    public void ShowHint(Ingredient item)
    {
        if (ShowingRelics) return;
        hint.margin = item ? new Vector4(20, 0, 0, 0) : Vector4.zero;
        hint.enableAutoSizing = true;
        hint.fontSizeMin = 7;
        hint.fontSizeMax = 10;
        hint.text = item ? $"{item.ingredientName}  {item.KeywordText(pot.player.SatiationMultiplier)}" :
            pot.player.SatiationMultiplier > 1 ? "Mystic Tart  •  2× direct satiation" : defaultHint;
        hud?.Preview(item);
    }

    int lastMultiplier = 1;
    void LateUpdate()
    {
        hud?.Tick();
        if (pot.player.SatiationMultiplier == lastMultiplier) return;
        lastMultiplier = pot.player.SatiationMultiplier;
        ShowHint(null);
    }
    RectTransform Dialog(string title)
    {
        modal = Panel(canvas, title, 0, 0, 0, 0, new Color(0, 0, 0, .78f)).rectTransform;
        modal.anchorMin = Vector2.zero;
        modal.anchorMax = Vector2.one;
        var frame = Panel(modal, "Trim", 0, 0, 420, 300, Gold).rectTransform;
        var body = Panel(frame, "Dialog", 0, 0, 414, 294, Ink).rectTransform;
        Label(body, title, 0, 120, 400, 19).color = Gold;
        return body;
    }

    void ShowExchange()
    {
        exchange = Dialog("Choose what to carry");
        selected = Label(exchange, "", 0, 96, 390, 12);
        Label(exchange, "Ingredient                Packed       Found          Keep", -6, 74, 380, 12);
        var list = ListAt(exchange, -12, 382, 146);
        int i = 0;
        foreach (var item in bag.Options.OrderBy(x => x.ingredientName))
        {
            var row = Panel(list.content, item.name, 0, -18 - 36 * i++, 380, 34, Pocket).rectTransform;
            row.anchorMin = row.anchorMax = new Vector2(.5f, 1);
            Label(row, item.ingredientName, -134, 0, 110, 12);
            Label(row, bag.Count(item).ToString(), -45, 0, 45, 13);
            Label(row, bag.Offered(item).ToString(), 30, 0, 45, 13);
            var count = Label(row, bag.Selected(item).ToString(), 119, 0, 40, 14);
            void Adjust(int delta)
            {
                bag.Adjust(item, delta);
                count.text = bag.Selected(item).ToString();
                selected.text = $"{bag.SelectedTotal} / {bag.Capacity}    •    Unselected ingredients will be left behind";
            }
            ButtonAt(row, "-", 81, 0, 30, 28, () => Adjust(-1)).color = Ink;
            ButtonAt(row, "+", 157, 0, 30, 28, () => Adjust(1)).color = Ink;
            Adjust(0);
        }
        list.content.sizeDelta = new Vector2(382, i * 36);
        ButtonAt(exchange, "Confirm selection", 0, -115, 188, 30, bag.Confirm);
    }

    public void ShowDefeat(bool empty)
    {
        var body = Dialog("Run ended");
        Label(body, empty ? "Your pack is empty. The enemy ate you!" : "The chef ran out of health.", 0, 18, 398, 15);
        ButtonAt(body, "New run", 0, -65, 145, 34,
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
    }
}
