using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Cookbook : MonoBehaviour
{
    [SerializeField] RectTransform canvas;
    [SerializeField] CookingPot pot;
    [SerializeField] RectTransform view;
    Button previous, next, cookButton;
    Vector2 raised;
    Color backdrop;
    RecipeDatabase database;
    Recipe[] pages;
    Recipe current;
    RectTransform book, content, leaf;
    Image shade;
    Button opener;
    [SerializeField, Min(0)] float hoverDistance = 74f;
    [SerializeField, Min(.01f)] float hoverDuration = .2f;
    RectTransform cover;
    Vector2 tucked;
    float reveal;
    const int EntriesPerSide = 6;
    const int EntriesPerSpread = EntriesPerSide * 2;
    int page, indexSpreads;
    RectTransform index;
    TMP_Text indexHeading, pageNumber;
    Button returnToIndex;
    readonly List<Button> entries = new();

    static Recipe[] SortedRecipes(IEnumerable<Recipe> discovered) => discovered
        .Where(r => r && r.requiredIngredients != null && r.requiredIngredients.Length > 0 &&
            r.requiredIngredients.All(item => item))
        .OrderBy(r => r.requiredIngredients.Length)
        .ThenBy(r => r.recipeName, System.StringComparer.OrdinalIgnoreCase).ToArray();

    static int IndexSize(int count) => System.Math.Max(1, (count + EntriesPerSpread - 1) / EntriesPerSpread);
    int RecipePage => page - indexSpreads;
    int PageCount => indexSpreads + pages.Length;
    bool busy;
    TMP_Text effectsLabel, specialLabel;
    Image photo;
    readonly List<Image> fallbackIcons = new();
    readonly Ingredient[] rowItems = new Ingredient[5];
    CombatTooltip tooltip;
    CanvasGroup pageInput;
    TurnManager Turns => pot.turnManager;
    static readonly Color Wine = new Color32(133, 32, 51, 255);
    static readonly Color Paper = new Color32(252, 231, 190, 255);

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    static void OnScriptsLoaded()
    {
        UnityEditor.EditorApplication.delayCall += AttachViews;
        UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (_, __) => AttachViews();
    }

    [UnityEditor.MenuItem("Tools/Rogue Chef/Attach Cookbook")]
    static void AttachViews()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var controller in FindObjectsByType<Cookbook>())
        {
            if (controller.view || !controller.canvas || controller.gameObject.scene.name != "SampleScene") continue;
            var prefab = Resources.Load<GameObject>("Cookbook");
            if (!prefab) continue;
            const string action = "Attach Cookbook";
            var instance = controller.canvas.Find("Cookbook");
            if (!instance)
            {
                var obj = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, controller.canvas);
                UnityEditor.Undo.RegisterCreatedObjectUndo(obj, action);
                instance = obj.transform;
                var reading = instance.Find("Reading").gameObject;
                UnityEditor.Undo.RecordObject(reading, action);
                reading.SetActive(false);
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(reading);
            }
            if (!instance.Find("Closed/Rim")) continue;
            UnityEditor.Undo.RecordObject(controller, action);
            controller.view = (RectTransform)instance;
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        }
    }
#endif

    static Button Control(Transform face, UnityEngine.Events.UnityAction action)
    {
        var button = face.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.targetGraphic = face.GetComponent<Graphic>();
        button.onClick.AddListener(action);
        return button;
    }

    void Start()
    {
        database = GetComponent<RecipeDatabase>();
        if (!view) view = Instantiate(Resources.Load<GameObject>("Cookbook"), canvas, false).GetComponent<RectTransform>();
        opener = Control(view.Find("Closed/Rim"), Toggle);
        cover = (RectTransform)opener.transform;
        tucked = cover.anchoredPosition;
        var tint = opener.colors;
        tint.normalColor = new Color(.83f, .78f, .74f);
        tint.highlightedColor = Color.white;
        tint.fadeDuration = .1f;
        opener.colors = tint;
        shade = view.Find("Reading").GetComponent<Image>();
        backdrop = shade.color;
        book = (RectTransform)shade.transform.Find("Open Book");
        raised = book.anchoredPosition;
        var layout = book.Find("Layout");
        content = (RectTransform)layout.Find("Spread");
        effectsLabel = content.Find("Effects").GetComponent<TMP_Text>();
        photo = content.Find("Dish photo").GetComponent<Image>();
        specialLabel = content.Find("Note").GetComponent<TMP_Text>();
        pageInput = content.gameObject.AddComponent<CanvasGroup>();
        // Give bright keywords the same contrast they have against the travel pack.
        foreach (var label in new[] { effectsLabel, specialLabel })
        {
            var backing = new GameObject(label.name + " ink", typeof(Image)).GetComponent<Image>();
            var rect = backing.rectTransform;
            rect.SetParent(content, false);
            rect.SetSiblingIndex(label.transform.GetSiblingIndex());
            rect.anchoredPosition = label.rectTransform.anchoredPosition;
            rect.sizeDelta = label.rectTransform.sizeDelta + new Vector2(8, 2);
            backing.color = new Color32(42, 27, 34, 255);
            backing.raycastTarget = false;
            label.color = Paper;
            label.fontStyle = FontStyles.Normal;
        }
        leaf = (RectTransform)layout.Find("Turning page");
        leaf.gameObject.SetActive(false);
        Control(layout.Find("Close"), Toggle);
        previous = Control(content.Find("Previous"), () => Flip(-1));
        next = Control(content.Find("Next"), () => Flip(1));
        cookButton = Control(content.Find("Cook dish"), () =>
        {
            if (!busy && current && pot.PlanDish(current, out _) == null) StartCoroutine(Raise(false, current));
        });
        BuildIndex(layout);
        shade.gameObject.SetActive(false);
    }

    void BindRows()
    {
        if (tooltip != null) return;
        tooltip = Turns.player.GetComponent<TravelPack>().Tooltip;
        if (tooltip == null) return;
        for (int i = 0; i < rowItems.Length; i++)
        {
            int slot = i;
            var row = content.Find("Row " + i);
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            HoverTip.Bind(hit, tooltip, () => CombatDescriptions.IngredientInfo(rowItems[slot], Turns.player.SatiationMultiplier),
                TooltipKind.BookIngredient);
        }
    }

    void ShowPhoto(Ingredient[] items)
    {
        photo.sprite = current.recipeIcon;
        photo.enabled = current.recipeIcon;
        foreach (var image in fallbackIcons) image.gameObject.SetActive(false);
        if (photo.enabled) return;

        var distinct = items.Distinct().ToArray();
        float size = Mathf.Min(36, 158f / distinct.Length);
        for (int i = 0; i < distinct.Length; i++)
        {
            if (fallbackIcons.Count <= i)
            {
                var icon = new GameObject("Dish ingredient", typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(photo.transform, false);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                fallbackIcons.Add(icon);
            }
            var image = fallbackIcons[i];
            image.gameObject.SetActive(true);
            image.sprite = distinct[i].icon;
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.rectTransform.anchoredPosition = Vector2.right * (i - (distinct.Length - 1) * .5f) * (size + 2);
        }
    }

    void SetBusy(bool value)
    {
        busy = value;
        pageInput.blocksRaycasts = !value;
        if (value) tooltip?.Clear();
    }

    TMP_Text Text(Transform parent, string title, float x, float y, float width, float height, int size)
    {
        var label = new GameObject(title, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.rectTransform.anchoredPosition = new Vector2(x, y);
        label.rectTransform.sizeDelta = new Vector2(width, height);
        label.font = effectsLabel.font;
        label.color = Wine;
        label.fontSize = label.fontSizeMax = size;
        label.fontSizeMin = 9;
        label.enableAutoSizing = true;
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.raycastTarget = false;
        label.text = title;
        return label;
    }

    void BuildIndex(Transform layout)
    {
        index = new GameObject("Recipe index", typeof(RectTransform)).GetComponent<RectTransform>();
        index.SetParent(layout, false);
        index.SetSiblingIndex(leaf.GetSiblingIndex());
        index.sizeDelta = content.sizeDelta;
        Text(index, "Recipe index", -112, 132, 180, 28, 19);
        indexHeading = Text(index, "Discovered", 112, 132, 180, 28, 15);
        for (int i = 0; i < EntriesPerSpread; i++)
        {
            int slot = i;
            float x = i < EntriesPerSide ? -112 : 112;
            float y = 99 - 25 * (i % EntriesPerSide);
            var face = new GameObject("Entry " + (i + 1), typeof(Image)).GetComponent<Image>();
            face.transform.SetParent(index, false);
            face.rectTransform.anchoredPosition = new Vector2(x, y);
            face.rectTransform.sizeDelta = new Vector2(182, 23);
            face.color = new Color32(255, 238, 190, 165);
            var label = Text(face.transform, "Dish", 0, 0, 172, 22, 12);
            label.alignment = TextAlignmentOptions.Left;
            var button = Control(face.transform, () => GoTo(indexSpreads + page * EntriesPerSpread + slot));
            var colors = button.colors;
            colors.highlightedColor = new Color32(255, 194, 116, 255);
            button.colors = colors;
            entries.Add(button);
        }
        pageNumber = content.Find("Page").GetComponent<TMP_Text>();
        foreach (Transform control in new[] { previous.transform, next.transform, pageNumber.transform })
        {
            control.SetParent(layout, false);
            control.SetSiblingIndex(leaf.GetSiblingIndex());
        }
        var back = Text(layout, "Index", 56, -65, 68, 24, 13);
        back.raycastTarget = true;
        returnToIndex = Control(back.transform, () => GoTo(RecipePage / EntriesPerSpread));
    }

    void RenderIndex()
    {
        indexHeading.text = pages.Length == 1 ? "1 recipe learned" : $"{pages.Length} recipes learned";
        for (int i = 0; i < entries.Count; i++)
        {
            int offset = page * EntriesPerSpread + i;
            var entry = entries[i];
            entry.gameObject.SetActive(offset < pages.Length);
            if (offset >= pages.Length) continue;
            var recipe = pages[offset];
            int count = recipe.requiredIngredients.Length;
            entry.GetComponentInChildren<TMP_Text>().text =
                $"<color=#8A391F>{count}×</color>  {recipe.recipeName}";
        }
    }

    bool CanRead => Turns.player.health > 0 && !Turns.player.inventory.Choosing &&
        !pot.Throwing && !pot.AutoCooking && !Turns.Stirring &&
        (Turns.CanCook || (Turns.enemy && !Turns.enemy.Hungry));

    void Update()
    {
        opener.interactable = !Turns.Reading && !busy && CanRead;
        var ui = opener.targetGraphic.canvas.rootCanvas;
        var camera = ui.renderMode == RenderMode.ScreenSpaceOverlay ? null : ui.worldCamera;
        bool hovering = opener.interactable &&
            RectTransformUtility.RectangleContainsScreenPoint(cover, Input.mousePosition, camera);
        reveal = Mathf.MoveTowards(reveal, hovering ? 1f : 0f,
            Time.unscaledDeltaTime / Mathf.Max(.01f, hoverDuration));
        // Keep the original rim under the pointer even at full extension.
        float travel = Mathf.Min(hoverDistance, Mathf.Max(0, cover.rect.width - ((RectTransform)cover.parent).rect.width));
        cover.anchoredPosition = tucked + Vector2.left * Mathf.SmoothStep(0, travel, reveal);
        if (busy) return;
        if (Input.GetKeyDown(KeyCode.C) || (Turns.Reading && Input.GetKeyDown(KeyCode.Escape)))
            Toggle();
        else if (Turns.Reading)
        {
            float wheel = Input.mouseScrollDelta.y;
            if (wheel < 0 || Input.GetKeyDown(KeyCode.RightArrow)) Flip(1);
            else if (wheel > 0 || Input.GetKeyDown(KeyCode.LeftArrow)) Flip(-1);
        }
    }

    void Toggle()
    {
        if (busy || (!Turns.Reading && (!CanRead || Input.GetMouseButton(0)))) return;
        StartCoroutine(Raise(!Turns.Reading, null));
    }

    IEnumerator Raise(bool opening, Recipe cook)
    {
        SetBusy(true);
        if (opening)
        {
            BindRows();
            tooltip?.Clear();
            Turns.Reading = true;
            view.SetAsLastSibling();
            shade.gameObject.SetActive(true);
            pages = SortedRecipes(database.DiscoveredRecipes);
            indexSpreads = IndexSize(pages.Length);
            page = 0;
            Render();
        }
        for (float time = 0; ; time += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, time / .32f);
            float amount = opening ? t : 1 - t;
            book.anchoredPosition = raised - Vector2.up * ((1 - amount) * (canvas.rect.height + book.rect.height));
            shade.color = Color.Lerp(Color.clear, backdrop, amount);
            if (time >= .32f) break;
            yield return null;
        }
        SetBusy(false);
        if (!opening)
        {
            shade.gameObject.SetActive(false);
            Turns.Reading = false;
            if (cook) pot.CookRecipe(cook);
        }
    }

    void Flip(int direction) => GoTo(page + direction);

    void GoTo(int destination)
    {
        if (busy || !Turns.Reading || destination < 0 || destination >= PageCount || destination == page) return;
        StartCoroutine(TurnPage(destination - page));
    }

    IEnumerator TurnPage(int direction)
    {
        SetBusy(true);
        leaf.gameObject.SetActive(true);
        leaf.pivot = new Vector2(direction > 0 ? 0 : 1, .5f);
        bool swapped = false;
        for (float time = 0; time < .32f; time += Time.unscaledDeltaTime)
        {
            float width = Mathf.Cos(Mathf.PI * time / .32f);
            if (!swapped && width <= 0)
            {
                page += direction;
                Render();
                swapped = true;
            }
            leaf.localScale = new Vector3(Mathf.Abs(width), 1, 1);
            leaf.pivot = new Vector2((width > 0) == (direction > 0) ? 0 : 1, .5f);
            leaf.GetComponent<Image>().color = Color.Lerp(new Color32(193, 142, 96, 255), Paper, Mathf.Abs(width));
            yield return null;
        }
        if (!swapped) { page += direction; Render(); }
        leaf.gameObject.SetActive(false);
        SetBusy(false);
    }

    void Render()
    {
        bool browsing = RecipePage < 0;
        content.gameObject.SetActive(!browsing);
        index.gameObject.SetActive(browsing && pages.Length > 0);
        book.Find("Layout/Empty").gameObject.SetActive(pages.Length == 0);
        returnToIndex.gameObject.SetActive(!browsing);
        previous.interactable = page > 0;
        next.interactable = page + 1 < PageCount;
        pageNumber.text = browsing ? $"{page + 1} / {indexSpreads}" : $"{RecipePage + 1} / {pages.Length}";
        if (browsing)
        {
            current = null;
            RenderIndex();
            return;
        }
        current = pages[RecipePage];
        var items = current.requiredIngredients;
        ShowPhoto(items);
        var bag = Turns.player.inventory;
        string reason = pot.PlanDish(current, out _);
        content.Find("Title").GetComponent<TMP_Text>().text = current.recipeName;
        var pending = new List<Ingredient>(items);
        foreach (var added in pot.currentIngredients) pending.Remove(added);
        int row = 0;
        foreach (var group in items.GroupBy(i => i))
        {
            var item = group.Key;
            int inPot = pot.currentIngredients.Count(i => i == item);
            int need = Mathf.Max(0, group.Count() - inPot);
            rowItems[row] = item;
            var line = content.Find("Row " + row++);
            line.gameObject.SetActive(true);
            line.Find("Icon").GetComponent<Image>().sprite = item.icon;
            line.Find("Item").GetComponent<TMP_Text>().text = item.ingredientName + " x" + group.Count();
            var count = line.Find("Count").GetComponent<TMP_Text>();
            count.text = need == 0 ? "In pot" : $"{bag.Count(item)} / {need}";
            count.color = bag.Count(item) < need ? Wine : new Color32(42, 99, 66, 255);
        }
        while (row < 5) content.Find("Row " + row++).gameObject.SetActive(false);

        var effects = new List<string>();
        int Total(CookingKeyword keyword) => pending.Where(i => !i.Reduces && i.Keyword == keyword).Sum(i => i.keywordAmount);
        void Add(CookingKeyword keyword, int value)
        {
            if (value > 0) effects.Add(CombatDescriptions.Describe(keyword, value));
        }
        Add(CookingKeyword.HEAL, current.healing + Total(CookingKeyword.HEAL));
        Add(CookingKeyword.CALCIUM, current.calcium + Total(CookingKeyword.CALCIUM));
        Add(CookingKeyword.WILT, current.wilt + Total(CookingKeyword.WILT));
        Add(CookingKeyword.SPICY, current.spicy + pending.Sum(i => i.Spicy));
        foreach (var group in pending.Where(i => i.Reduces).GroupBy(i => i.Keyword))
            effects.Add(CombatDescriptions.Reduction(group.Key, group.Sum(i => i.keywordAmount)));
        int bonus = Turns.player.Hearty + Total(CookingKeyword.HEARTY);
        int satiation = (current.DishSatiation + Total(CookingKeyword.SATIATION) + bonus) * Turns.player.SatiationMultiplier;
        effects.Add($"<b>{CookingKeyword.SATIATION.Colored($" +{satiation}")}</b>  ({current.BaseSatiation} base)");
        if (bonus > 0) effects.Add($"Includes {CookingKeyword.HEARTY.Colored($" +{bonus}")} spent on this dish.");
        Add(CookingKeyword.HEARTY, current.hearty);
        var slow = pending.Where(i => i.satiationPerTurn > 0).ToList();
        if (slow.Count > 0 || current.appliesSlowSatiation)
        {
            int amount = slow.Sum(i => i.satiationPerTurn) + (current.appliesSlowSatiation ? 5 : 0);
            float duration = slow.Select(i => i.duration).Append(current.appliesSlowSatiation ? 3f : 0f).Max();
            effects.Add(CombatDescriptions.TimedSatiation(amount, duration));
        }
        if (effects.Count > 3)
        {
            // Preserve the target and timing when the compact layout is needed.
            for (int i = 0; i < effects.Count; i++)
            {
                var line = effects[i];
                int end = line.IndexOf("</b>", System.StringComparison.Ordinal);
                if (end < 0 || line.Contains("each turn") || line.Contains(" base)")) continue;
                string suffix = line.Contains("from yourself") ? " on you" :
                    line.Contains("armor from each") ? " on enemies" :
                    line.Contains("next successful") ? " next recipe" : "";
                effects[i] = line.Substring(0, end + 4) + suffix;
            }
        }
        string special = current.SpecialDescription;
        specialLabel.text = string.IsNullOrWhiteSpace(special) ? "" : "<b>SPECIAL</b>  " + special;
        bool hasSpecial = specialLabel.text.Length > 0;
        specialLabel.gameObject.SetActive(hasSpecial);
        content.Find("Note ink").gameObject.SetActive(hasSpecial);
        effectsLabel.text =
            effects.Count == 0 ? "No additional effects" : string.Join(effects.Count > 3 ? "   " : "\n", effects);
        content.Find("Status").GetComponent<TMP_Text>().text = reason ?? "";
        cookButton.interactable = reason == null;

    }
}
