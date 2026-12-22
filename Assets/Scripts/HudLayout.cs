using UnityEngine;

// Fit only the internal artwork. The parent RectTransform belongs to the scene designer.
[ExecuteAlways, RequireComponent(typeof(RectTransform))]
public class HudLayout : MonoBehaviour
{
    [SerializeField] Vector2 designSize;
    void OnEnable() => Fit();
    void OnRectTransformDimensionsChange() => Fit();

    void Fit()
    {
        if (!(transform.parent is RectTransform frame) || designSize.x <= 0 || designSize.y <= 0) return;
        Vector2 size = frame.rect.size;
        var scale = new Vector3(size.x / designSize.x, size.y / designSize.y, 1);
        if (transform.localScale != scale) transform.localScale = scale;
    }
}
