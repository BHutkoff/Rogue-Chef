using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class FloatingTextManager : MonoBehaviour
{
    public static FloatingTextManager Instance; // Singleton instance
    public GameObject floatingTextPrefab;  // Reference to the prefab
    public Transform canvasTransform;  // Reference to the canvas

    [Header("Canvas previews")]
    public FloatingText recipe, health, satiation, ingredient;

    [SerializeField, HideInInspector] bool healthSizeUpdated;

    private void Awake()
    {
        // Ensure there is only one instance of the FloatingTextManager
        if (Instance == null)
        {
            Instance = this;
            if (!healthSizeUpdated && health && health.textMesh.fontSize == 19)
                ConfigureHealth(health);
            foreach (var sample in new[] { recipe, health, satiation, ingredient })
                if (sample) sample.gameObject.SetActive(false);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Only cookbook cooking groups messages. Gameplay still resolves on each toss.
    readonly Dictionary<CookingKeyword, int> totals = new();
    readonly Dictionary<CookingKeyword, int> reductions = new();
    bool collecting;
    int healed;
    readonly Dictionary<(Vector3 point, bool delayed), int> servings = new();
    Vector3 potPoint, healthPoint;

    public void BeginDish()
    {
        FinishMessages();
        collecting = true;
    }

    void Add(CookingKeyword key, int amount)
    {
        if (key == CookingKeyword.None || amount <= 0) return;
        totals.TryGetValue(key, out int count);
        totals[key] = count + amount;
    }

    public void ShowIngredient(Ingredient item, Vector3 world, int multiplier)
    {
        if (!collecting) { ShowKeywords(item.KeywordText(multiplier), world); return; }
        potPoint = world;
        if (item.Reduces)
        {
            reductions.TryGetValue(item.Keyword, out int count);
            reductions[item.Keyword] = count + item.keywordAmount;
            return;
        }
        if (item.Keyword != CookingKeyword.SPICY) Add(item.Keyword, item.DisplayAmount(multiplier));
        Add(CookingKeyword.SPICY, item.Spicy);
    }

    public void ShowHealth(int amount, Vector3 world)
    {
        if (collecting && amount > 0)
        {
            healed += amount;
            healthPoint = world;
            return;
        }
        Spawn(health, $"{amount:+0;-0} HP", world, amount > 0 ?
            (health ? health.healing : CookingKeyword.HEAL.Tint()) : (health ? health.textMesh.color : Color.red),
            hp: true);
    }

    public void ShowSatiation(int amount, Vector3 world, bool perTurn = false)
    {
        if (collecting)
        {
            var key = (world, perTurn);
            servings.TryGetValue(key, out int total);
            servings[key] = total + amount;
            return;
        }
        Spawn(satiation, $"+{amount}" + (perTurn ? "/turn" : ""), world,
            satiation ? satiation.textMesh.color : new Color(1, .74f, .18f));
    }

    void ShowKeywords(string message, Vector3 world) =>
        Spawn(ingredient, message, world, ingredient ? ingredient.textMesh.color : new Color32(255, 220, 140, 255));

    public void FinishMessages()
    {
        if (!collecting) return;
        collecting = false;
        foreach (var pair in totals)
            ShowKeywords(pair.Key.Colored($" +{pair.Value}"), potPoint);
        totals.Clear();
        foreach (var pair in reductions)
            ShowKeywords(pair.Key.Colored($" -{pair.Value}"), potPoint);
        reductions.Clear();
        if (healed > 0) ShowHealth(healed, healthPoint);
        foreach (var entry in servings)
            ShowSatiation(entry.Value, entry.Key.point, entry.Key.delayed);
        servings.Clear();
        healed = 0;
    }

    public void ShowDish(SpriteRenderer pot, Recipe result, bool discovered)
    {
        var bounds = pot.bounds;
        string message = result ? result.recipeName : "NO RECIPE";
        int percent = recipe ? recipe.discoverySizePercent : 62;
        if (discovered) message = $"<size={percent}%>NEW RECIPE</size>\n" + message;
        Color tint = result ? (recipe ? recipe.textMesh.color : new Color32(255, 209, 92, 255))
            : (recipe ? recipe.unmatched : new Color32(246, 205, 168, 255));
        Spawn(recipe, message, bounds.center + Vector3.up * bounds.extents.y, tint, true);
    }

    void Spawn(FloatingText sample, string message, Vector3 world, Color tint, bool dish = false, bool hp = false)
    {
        if (!canvasTransform || (!sample && !floatingTextPrefab)) return;
        var parent = (RectTransform)canvasTransform;
        var label = sample ? Instantiate(sample, parent, false)
            : Instantiate(floatingTextPrefab, parent, false).GetComponent<FloatingText>();
        var rect = (RectTransform)label.transform;
        label.Prepare(message);
        if (!sample)
        {
            label.UseFallbackFont();
            if (dish) ConfigureDish(label);
            if (hp) ConfigureHealth(label);
        }
        else rect.SetSiblingIndex(sample.transform.GetSiblingIndex() + 1);
        label.textMesh.color = tint;
        Vector2 point = (Vector2)parent.InverseTransformPoint(world) + rect.anchoredPosition;
        rect.anchorMin = rect.anchorMax = parent.pivot;
        label.gameObject.SetActive(true);
        // Measure actual glyphs (including multiline discoveries) in canvas units.
        rect.anchoredPosition = point;
        label.textMesh.ForceMeshUpdate();
        Bounds glyphs = label.textMesh.textBounds;
        Matrix4x4 toCanvas = parent.worldToLocalMatrix * rect.localToWorldMatrix;
        var box = new Rect();
        for (int i = 0; i < 4; i++)
        {
            Vector2 corner = toCanvas.MultiplyPoint3x4(new Vector3(
                (i & 1) == 0 ? glyphs.min.x : glyphs.max.x,
                (i & 2) == 0 ? glyphs.min.y : glyphs.max.y, 0));
            if (i == 0) box = new Rect(corner, Vector2.zero);
            else
            {
                box.min = Vector2.Min(box.min, corner);
                box.max = Vector2.Max(box.max, corner);
            }
        }
        float travel = Mathf.Round(label.moveSpeed * Mathf.Max(0, label.fadeDuration));
        box.yMin += Mathf.Min(0, travel);
        box.yMax += Mathf.Max(0, travel);
        StartCoroutine(PlaceWhenFree(label, parent, box));
    }

    readonly List<(FloatingText label, Rect area)> occupied = new();

    IEnumerator PlaceWhenFree(FloatingText label, RectTransform parent, Rect box)
    {
        // Reserve the full path until the animation ends, including slower dish names.
        // A full screen delays a message without using up its display time.
        while (label)
        {
            occupied.RemoveAll(entry => !entry.label);
            if (FindSpace(parent.rect, box, out var area))
            {
                label.textMesh.rectTransform.anchoredPosition += area.position - box.position;
                occupied.Add((label, area));
                label.gameObject.SetActive(true);
                label.Animate();
                yield break;
            }
            label.gameObject.SetActive(false);
            yield return null;
        }
    }

    bool FindSpace(Rect screen, Rect box, out Rect area)
    {
        const float gap = 6;
        box.x = Mathf.Clamp(box.x, screen.xMin + 3, Mathf.Max(screen.xMin + 3, screen.xMax - box.width - 3));
        float bottom = screen.yMin + 3;
        float top = Mathf.Max(bottom, screen.yMax - box.height - 3);
        box.y = Mathf.Clamp(box.y, bottom, top);
        float above = box.y, below = box.y;
        // Each pass moves past at least one intersecting message in either direction.
        for (int pass = 0; pass <= occupied.Count; pass++)
        {
            float oldAbove = above, oldBelow = below;
            foreach (var entry in occupied)
            {
                Rect other = entry.area;
                if (box.xMax + gap <= other.xMin || box.xMin >= other.xMax + gap) continue;
                float lower = other.yMin - box.height - gap;
                float upper = other.yMax + gap;
                if (above > lower && above < upper) above = upper;
                if (below > lower && below < upper) below = lower;
            }
            if (above == oldAbove && below == oldBelow) break;
        }
        area = box;
        if (above > top && below < bottom) return false;
        area.y = above <= top && (below < bottom || above - box.y <= box.y - below) ? above : below;
        return true;
    }

    static void ConfigureHealth(FloatingText label)
    {
        label.textMesh.fontSize = 56;
        label.textMesh.rectTransform.sizeDelta = new Vector2(240, 56);
        label.fadeDuration = 2.5f;
    }

    static void ConfigureDish(FloatingText label)
    {
        label.textMesh.fontSize = 52;
        label.textMesh.rectTransform.sizeDelta = new Vector2(640, 120);
        label.textMesh.rectTransform.anchoredPosition = Vector2.up * 32;
        label.moveSpeed = 8;
        label.fadeDuration = 4.4f;
    }

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    static void Register()
    {
        UnityEditor.EditorApplication.delayCall += Attach;
        UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (_, __) => Attach();
    }

    [UnityEditor.MenuItem("Tools/Rogue Chef/Attach Combat Text")]
    static void Attach()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var manager in FindObjectsByType<FloatingTextManager>())
        {
            if (!manager.canvasTransform || !manager.floatingTextPrefab ||
                manager.gameObject.scene.name != "SampleScene" ||
                (manager.healthSizeUpdated && manager.recipe && manager.health && manager.satiation && manager.ingredient)) continue;
            foreach (var pot in FindObjectsByType<CookingPot>())
            {
                if (pot.gameObject.scene != manager.gameObject.scene || !pot.player || !pot.enemy ||
                    !pot.player.healthBar || !pot.enemy.satiationMeter) continue;
                manager.CreateSamples(pot);
                break;
            }
        }
    }

    void CreateSamples(CookingPot pot)
    {
        Canvas.ForceUpdateCanvases();
        var parent = (RectTransform)canvasTransform;
        if (parent.rect.width <= 0 || parent.rect.height <= 0) return;
        const string action = "Attach Combat Text";
        var font = PreviewFont(floatingTextPrefab.GetComponent<FloatingText>().pixelFont);
        UnityEditor.Undo.RecordObject(this, action);
        FloatingText Add(string title, string message, Vector3 world, Color color, bool dish = false)
        {
            var found = parent.Find(title);
            if (found && found.TryGetComponent<FloatingText>(out var existing)) return existing;
            var obj = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(floatingTextPrefab, parent);
            UnityEditor.Undo.RegisterCreatedObjectUndo(obj, action);
            obj.name = title;
            var label = obj.GetComponent<FloatingText>();
            label.Prepare(message);
            var tmp = label.textMesh;
            if (font) tmp.font = font;
            tmp.color = color;
            if (dish) ConfigureDish(label);
            // Anchor to the source in canvas coordinates. Pos X/Y is the editable offset.
            Vector2 local = parent.InverseTransformPoint(world);
            Vector2 offset = tmp.rectTransform.anchoredPosition;
            tmp.rectTransform.anchorMin = tmp.rectTransform.anchorMax =
                new Vector2((local.x - parent.rect.xMin) / parent.rect.width,
                    (local.y - parent.rect.yMin) / parent.rect.height);
            tmp.rectTransform.anchoredPosition = offset;
            foreach (var part in new Object[] { obj, tmp.rectTransform, label, tmp })
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(part);
            return label;
        }

        var bounds = pot.GetComponent<SpriteRenderer>().bounds;
        if (!recipe) recipe = Add("Recipe announcement", "Lemon-Limeade",
            bounds.center + Vector3.up * bounds.extents.y, new Color32(255, 209, 92, 255), true);
        if (!health) health = Add("Health text", "-5 HP", pot.player.healthBar.transform.position, Color.red);
        if (!healthSizeUpdated && health.textMesh.fontSize == 19)
        {
            UnityEditor.Undo.RecordObject(health.textMesh, action);
            ConfigureHealth(health);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(health.textMesh);
        }
        healthSizeUpdated = true;
        if (!satiation) satiation = Add("Satiation text", "+4", pot.enemy.satiationMeter.transform.position, new Color(1, .74f, .18f));
        if (!ingredient) ingredient = Add("Ingredient text", CookingKeyword.HEAL.Colored(" +1"), pot.transform.position, new Color32(255, 220, 140, 255));
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    static TMPro.TMP_FontAsset PreviewFont(Font source)
    {
        const string path = "Assets/Prefabs/Combat Pixel.asset";
        var font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(path);
        if (font || !source) return font;
        font = TMPro.TMP_FontAsset.CreateFontAsset(source);
        if (!font) return null;
        font.name = "Combat Pixel";
        font.material.name = "Combat Pixel Material";
        font.material.SetColor("_OutlineColor", new Color32(30, 13, 25, 255));
        font.material.SetFloat("_OutlineWidth", .24f);
        font.atlasTexture.name = "Combat Pixel Atlas";
        font.material.EnableKeyword("OUTLINE_ON");
        UnityEditor.AssetDatabase.CreateAsset(font, path);
        UnityEditor.AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
        UnityEditor.AssetDatabase.AddObjectToAsset(font.material, font);
        UnityEditor.EditorUtility.SetDirty(font);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(font);
        return font;
    }
#endif
}
