using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableIngredient : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [System.NonSerialized] public TravelPack pack;
    public void OnPointerEnter(PointerEventData e) => pack?.ShowHint(ingredient);
    public void OnPointerExit(PointerEventData e) => pack?.ShowHint(null);
    public Ingredient ingredient;
    public CookingPot cookingPot;
    RectTransform canvas;
    Image ghost;

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || e.dragging || ghost) return;
        var rim = cookingPot.GetComponent<Collider2D>();
        cookingPot.ThrowIngredient(ingredient, rim.bounds.center, ingredient.icon);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        e.eligibleForClick = false;
        if (e.button != PointerEventData.InputButton.Left || cookingPot.turnManager.Reading ||
            !cookingPot.turnManager.CanCook || cookingPot.AutoCooking || cookingPot.Throwing || ghost) return;
        // Draw outside the scroll mask so the ingredient can reach the pot.
        canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        ghost = new GameObject("Held ingredient", typeof(Image)).GetComponent<Image>();
        ghost.transform.SetParent(canvas, false);
        ghost.rectTransform.sizeDelta = new Vector2(36, 36);
        ghost.sprite = ingredient.icon;
        ghost.preserveAspect = true;
        ghost.raycastTarget = false;
        OnDrag(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (ghost && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, e.position,
            e.pressEventCamera, out Vector2 point)) ghost.transform.localPosition = point;
    }

    void OnDisable() { if (ghost) Destroy(ghost.gameObject); }

    public void OnEndDrag(PointerEventData e)
    {
        if (!ghost) return;
        Destroy(ghost.gameObject);
        ghost = null;
        var collider = cookingPot.GetComponent<Collider2D>();
        var ray = Camera.main.ScreenPointToRay(e.position);
        var plane = new Plane(Vector3.forward, collider.bounds.center);
        if (plane.Raycast(ray, out float distance) && collider.OverlapPoint(ray.GetPoint(distance)))
            cookingPot.ThrowIngredient(ingredient, collider.bounds.center, ingredient.icon);
    }
}
