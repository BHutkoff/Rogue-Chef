using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// All popup windows are click-through. Only the source controls receive pointer events.
public sealed class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    CombatTooltip popup;
    Func<string> describe;
    TooltipKind kind;
    CookingKeyword keyword;
    RectTransform anchor;

    public static void Bind(Graphic target, CombatTooltip popup, Func<string> describe,
        TooltipKind kind = TooltipKind.Keyword, CookingKeyword keyword = CookingKeyword.None, RectTransform anchor = null)
    {
        target.raycastTarget = true;
        var tip = target.gameObject.AddComponent<HoverTip>();
        tip.popup = popup;
        tip.describe = describe;
        tip.kind = kind;
        tip.keyword = keyword;
        tip.anchor = anchor ? anchor : target.rectTransform;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (!e.dragging && !Input.GetMouseButton(0))
            popup.Show(anchor, describe(), kind, keyword);
    }

    public void OnPointerExit(PointerEventData e) => Dismiss();
    void OnDisable() => Dismiss();
    public void Dismiss() => popup?.Hide(anchor);
}

public enum TooltipKind { Keyword, Action, Ingredient, BookIngredient }

public sealed class CombatTooltip
{
    sealed class View
    {
        public readonly RectTransform window, card;
        public readonly TMP_Text text;
        public readonly CanvasGroup group;
        public readonly Vector2 offset, size, rest;
        public readonly float padding, inset;
        public readonly Image trim, body;
        public readonly Color background;

        public static View FindOrCreate(RectTransform canvas, string name)
        {
            var window = canvas.Find(name) as RectTransform;
            if (!window)
            {
                // An already-open scene can predate the tooltip prefab instances.
                var prefab = Resources.Load<GameObject>(name);
                if (prefab)
                {
                    var instance = UnityEngine.Object.Instantiate(prefab, canvas, false);
                    instance.name = name;
                    window = instance.GetComponent<RectTransform>();
                }
            }
            // Hide the editor sample before configuring any runtime components.
            if (window) window.gameObject.SetActive(false);
            var card = window ? window.Find("Gold trim") as RectTransform : null;
            var text = card ? card.GetComponentInChildren<TMP_Text>(true) : null;
            if (!text)
            {
                Debug.LogWarning($"Skipping missing or incomplete tooltip: {name}", canvas);
                return null;
            }
            return new View(window, card, text);
        }

        View(RectTransform window, RectTransform card, TMP_Text text)
        {
            this.window = window;
            this.card = card;
            this.text = text;
            trim = card.GetComponent<Image>();
            body = text.transform.parent.GetComponent<Image>();
            if (body) background = body.color;
            size = window.rect.size;
            offset = window.anchoredPosition;
            rest = card.anchoredPosition;
            inset = size.x - text.rectTransform.rect.width;
            padding = size.y - text.rectTransform.rect.height;
            if (!window.TryGetComponent<RectMask2D>(out var mask))
                mask = window.gameObject.AddComponent<RectMask2D>();
            mask.enabled = false;
            // Unity's missing-component sentinel can pass a C# null-coalescing check.
            if (!window.TryGetComponent<CanvasGroup>(out var canvasGroup))
                canvasGroup = window.gameObject.AddComponent<CanvasGroup>();
            group = canvasGroup;
            group.blocksRaycasts = false;
            group.interactable = false;
        }
    }

    readonly RectTransform canvas, pack;
    readonly Canvas ui;
    readonly View[] views;
    readonly Vector3[] corners = new Vector3[4];
    View active;
    RectTransform owner;
    float progress;
    bool sliding;
    public bool InCookbook { get; private set; }
    View Keyword => views[(int)TooltipKind.Keyword];

    public CombatTooltip(RectTransform canvas, RectTransform pack)
    {
        this.canvas = canvas;
        this.pack = pack;
        ui = canvas.GetComponent<Canvas>();
        views = new[] { View.FindOrCreate(canvas, "Keyword tooltip"), View.FindOrCreate(canvas, "Action tooltip"),
            View.FindOrCreate(canvas, "Ingredient explanation") };
        foreach (var view in views)
        {
            if (view == null) continue;
            if (!view.window.TryGetComponent<Canvas>(out var layer))
                layer = view.window.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingLayerID = ui.sortingLayerID;
            layer.sortingOrder = view == Keyword ? 32767 : 32766;
        }
    }

    float PackEdge()
    {
        pack.GetWorldCorners(corners);
        float right = float.MinValue;
        foreach (var corner in corners)
            right = Mathf.Max(right, canvas.InverseTransformPoint(corner).x);
        return right;
    }

    void Prepare(View view, string description, CookingKeyword keyword)
    {
        var window = view.window;
        window.gameObject.SetActive(true);
        if (view == Keyword)
        {
            var accent = keyword.Tint();
            if (view.trim) view.trim.color = accent;
            if (view.body) view.body.color = Color.Lerp(view.background, accent, .15f);
        }
        // Wrap icon explanations in the space to the right, even near the screen edge.
        float available = sliding && !InCookbook
            ? canvas.rect.xMax - PackEdge() - Mathf.Max(0, view.offset.x) - 5
            : canvas.rect.width - 12;
        if (InCookbook || view == Keyword || view == views[(int)TooltipKind.Action])
        {
            owner.GetWorldCorners(corners);
            float right = canvas.InverseTransformPoint(corners[2]).x;
            float room = canvas.rect.xMax - right - Mathf.Max(0, view.offset.x) - 5;
            if (room >= 72) available = room;
        }
        var label = view.text;
        if (view == Keyword && available < 110)
            description = description.Replace("<size=14>", "<size=10>");
        label.textWrappingMode = TMPro.TextWrappingModes.Normal;
        label.text = description;
        float natural = Mathf.Ceil(label.GetPreferredValues(description).x) + view.inset + 6;
        float requested = sliding ? Mathf.Min(view.size.x, natural) : view.size.x;
        float width = Mathf.Max(1, Mathf.Min(available, requested));
        window.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        label.rectTransform.ForceUpdateRectTransforms();
        float inner = Mathf.Max(1, label.rectTransform.rect.width - label.margin.x - label.margin.z - 2);
        float height = Mathf.Ceil(label.GetPreferredValues(description, inner, 32767).y) + view.padding + 4;
        window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            sliding ? height : Mathf.Max(view.size.y, height));
        label.ForceMeshUpdate();
        // Check the final mesh too, including rich-text size changes and descenders.
        float rendered = Mathf.Ceil(label.textBounds.size.y + view.padding + label.margin.y + label.margin.w + 4);
        if (rendered > window.rect.height)
        {
            window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rendered);
            label.ForceMeshUpdate();
        }
    }

    public void Show(RectTransform target, string description, TooltipKind kind, CookingKeyword keyword)
    {
        Clear();
        InCookbook = kind == TooltipKind.BookIngredient;
        active = views[(int)(InCookbook ? TooltipKind.Ingredient : kind)];
        if (active == null) return;
        owner = target;
        sliding = InCookbook || kind == TooltipKind.Ingredient;
        progress = sliding ? 0 : 1;
        Prepare(active, description, keyword);
        Place(active, target);
        Animate();
    }

    public void Hide(RectTransform target)
    {
        if (owner != target) return;
        owner = null;
    }

    public void Clear()
    {
        owner = null;
        progress = 0;
        if (active != null && active.window) active.window.gameObject.SetActive(false);
        active = null;
    }

    void Place(View view, RectTransform target)
    {
        target.GetWorldCorners(corners);
        Vector2 min = canvas.InverseTransformPoint(corners[0]);
        Vector2 max = canvas.InverseTransformPoint(corners[2]);
        Rect bounds = canvas.rect;
        float x = max.x + Mathf.Max(0, view.offset.x);
        float w = view.window.rect.width, half = view.window.rect.height / 2;
        if (sliding && !InCookbook) x = PackEdge() + Mathf.Max(0, view.offset.x);
        else if (x + w > bounds.xMax - 4.99f) x = min.x - w - view.offset.x;
        view.window.localPosition = new Vector3(
            sliding && !InCookbook ? x : Mathf.Clamp(x, bounds.xMin + 5, bounds.xMax - w - 5),
            Mathf.Clamp((min.y + max.y) / 2 + view.offset.y, bounds.yMin + half + 5, bounds.yMax - half - 5),
            view.window.localPosition.z);
    }

    public void Tick(bool blocked)
    {
        if (active == null) return;
        if (blocked || Input.GetMouseButton(0)) { Clear(); return; }
        if (owner && owner.gameObject.activeInHierarchy) Place(active, owner);
        else owner = null;
        Animate();
    }

    void Animate()
    {
        bool closing = !owner;
        progress = Mathf.MoveTowards(progress, closing ? 0 : 1, Time.unscaledDeltaTime / (sliding ? .15f : .07f));
        if (closing && progress == 0) { Clear(); return; }
        float t = Mathf.SmoothStep(0, 1, progress);
        if (sliding) active.window.GetComponent<RectMask2D>().enabled = progress < 1;
        active.group.alpha = t;
        active.card.anchoredPosition = active.rest + (sliding ? Vector2.left * ((1 - t) * active.window.rect.width) : Vector2.zero);
    }
}
