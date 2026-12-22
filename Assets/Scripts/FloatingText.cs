using UnityEngine;
using TMPro;
using System.Collections;

public class FloatingText : MonoBehaviour
{
    public TextMeshProUGUI textMesh;
    public Font pixelFont;
    public float moveSpeed = 22f;
    public float fadeDuration = 1.25f;
    public Color healing = new Color32(172, 249, 67, 255);
    public Color unmatched = new Color32(246, 205, 168, 255);
    [Range(10, 150)] public int discoverySizePercent = 62;
    static TMP_FontAsset pixel;

    public void Prepare(string message)
    {
        if (!textMesh) textMesh = GetComponent<TextMeshProUGUI>();
        textMesh.raycastTarget = false;
        textMesh.text = message;
    }

    public void UseFallbackFont()
    {
        if (!pixel && pixelFont) pixel = TMP_FontAsset.CreateFontAsset(pixelFont);
        if (pixel) textMesh.font = pixel;
        textMesh.outlineColor = new Color32(30, 13, 25, 255);
        textMesh.outlineWidth = .24f;
    }

    public void Animate() => StartCoroutine(Float(fadeDuration, moveSpeed));

    IEnumerator Float(float duration, float speed)
    {
        var rect = textMesh.rectTransform;
        var start = rect.anchoredPosition;
        float opacity = textMesh.alpha;
        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            rect.anchoredPosition = start + Vector2.up * Mathf.Round(speed * t);
            textMesh.alpha = opacity * Mathf.Clamp01((duration - t) / .4f);
            yield return null;
        }
        Destroy(gameObject);
    }
}
