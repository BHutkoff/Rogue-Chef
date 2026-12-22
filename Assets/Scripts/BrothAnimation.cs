using UnityEngine;

// A small transparent pixel layer over the soup, independent of the pot's silhouette.
public sealed class BrothAnimation
{
    const int Width = 32, Height = 20;
    readonly Color32[] pixels = new Color32[Width * Height];
    readonly Texture2D surface;
    readonly Sprite sprite;
    readonly GameObject layer;
    static readonly Color32 Gold = new Color32(255, 202, 55, 255);
    static readonly Color32 Light = new Color32(255, 243, 175, 255);
    static readonly Color32 Red = new Color32(180, 45, 41, 255);
    float splashStart = -10, boilStart = -10;
    int lastFrame = -1;
    Vector2Int? stirPoint;

    public void SetStirPoint(Vector2? local)
    {
        Vector2Int? next = local.HasValue
            ? Vector2Int.RoundToInt(local.Value - (Vector2)layer.transform.localPosition + new Vector2(16, 4))
            : (Vector2Int?)null;
        if (next != stirPoint) lastFrame = -1;
        stirPoint = next;
    }

    public BrothAnimation(SpriteRenderer pot)
    {
        surface = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        sprite = Sprite.Create(surface, new Rect(0, 0, Width, Height),
            new Vector2(.5f, .2f), 1, 0, SpriteMeshType.FullRect);
        layer = new GameObject("Broth");
        layer.transform.SetParent(pot.transform, false);
        layer.transform.localPosition = new Vector3(-3, 8, 0);
        var renderer = layer.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = pot.sortingLayerID;
        renderer.sortingOrder = pot.sortingOrder + 1;
    }

    public void Splash() => splashStart = Time.time;
    public void Boil() => boilStart = Time.time;

    public void Tick(int ingredients)
    {
        int frame = Mathf.FloorToInt(Time.time * 12);
        if (lastFrame == frame) return;
        lastFrame = frame;
        System.Array.Clear(pixels, 0, pixels.Length);
        bool boiling = Time.time - boilStart < .85f;
        int count = boiling ? 7 : Mathf.Min(5, 2 + ingredients);
        for (int i = 0; i < count; i++)
        {
            int phase = (frame + i * 7) % (boiling ? 9 : 16);
            int x = 10 + i * 5 % 13;
            int y = 3 + i % 3;
            if (phase > 7) continue;
            if (phase < 5)
            {
                int radius = phase < 2 ? 0 : 1;
                for (int dx = -radius; dx <= radius; dx++)
                {
                    Dot(x + dx, y - 1, Red);
                    Dot(x + dx, y, Gold);
                }
                Dot(x, y + radius, Light);
            }
            else
            {
                Dot(x - 2, y, Gold);
                Dot(x + 2, y, Gold);
                Dot(x, y + phase - 3, Light);
            }
        }

        float t = (Time.time - splashStart) / .42f;
        if (t < 1)
        {
            for (int i = -2; i <= 2; i++)
            {
                int x = 16 + Mathf.RoundToInt(i * (1 + 3 * t));
                int y = 4 + Mathf.RoundToInt((12 - 3 * Mathf.Abs(i)) * 4 * t * (1 - t));
                Dot(x, y, Light);
                Dot(x, y - 1, Gold);
                Dot(x, y - 2, Red);
            }
        }
        if (stirPoint is Vector2Int p)
        {
            int r = 2 + frame % 2;
            Dot(p.x - r, p.y, Light);
            Dot(p.x + r, p.y, Gold);
            for (int dx = -1; dx <= 1; dx++) Dot(p.x + dx, p.y - 1, Gold);
        }
        surface.SetPixels32(pixels);
        surface.Apply(false);
    }

    void Dot(int x, int y, Color32 color) => pixels[y * Width + x] = color;

    public void Dispose()
    {
        Object.Destroy(layer);
        Object.Destroy(sprite);
        Object.Destroy(surface);
    }
}
