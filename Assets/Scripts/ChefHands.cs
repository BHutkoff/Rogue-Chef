using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class ChefHands
{
    [SerializeField] RectTransform canvas;
    [SerializeField] Texture2D sheet;
    [SerializeField] Texture2D ladle;
    bool stirring;
    static readonly Rect Left = new Rect(0, .5f, .5f, .5f);
    static readonly Rect Right = new Rect(.5f, .5f, .5f, .5f);
    static readonly Rect Grip = new Rect(0, 0, .486f, .46f);
    static readonly Rect Clasp = new Rect(.49f, 0, .51f, .46f);
    const float Stance = .71f;
    Image food;
    bool throwing;
    [SerializeField] RectTransform root;
    RawImage left, right, pose;
    Canvas gestureCanvas;
    AudioSource sound;
    AudioClip pop;
    float elapsed;
    bool opening, acting;

    public void BeginFight(SpriteRenderer pot = null)
    {
        if (!canvas || !sheet || !root) return;
        if (!sound)
        {
            left = root.Find("Left").GetComponent<RawImage>();
            right = root.Find("Right").GetComponent<RawImage>();
            pose = root.Find("Gesture").GetComponent<RawImage>();
            gestureCanvas = pose.gameObject.AddComponent<Canvas>();
            sound = root.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            pop = MakePop();
        }
        var hud = canvas.GetComponent<Canvas>();
        gestureCanvas.overrideSorting = true;
        gestureCanvas.sortingLayerID = hud.sortingLayerID;
        // Broth is one order above the pot. Only the clasp needs to clear both.
        gestureCanvas.sortingOrder = Mathf.Max(hud.sortingOrder + 1, pot ? pot.sortingOrder + 2 : 3);
        pose.texture = sheet;
        pose.uvRect = Clasp;
        elapsed = 0;
        acting = false;
        opening = true;
        Draw();
    }

    const float HandHeight = 176f;

    Material stirMaterial;

    public System.Collections.IEnumerator Stir(CookingPot pot)
    {
        if (!root || !ladle) yield break;
        opening = acting = false;
        elapsed = .36f;
        Draw();
        stirring = true;
        left.enabled = right.enabled = false;
        pose.enabled = true;
        pose.texture = ladle;
        if (!stirMaterial) stirMaterial = new Material(Resources.Load<Shader>("ChefStir"));
        pose.material = stirMaterial;
        pose.uvRect = new Rect(0, 0, 1, 1);
        var rect = pose.rectTransform;
        rect.pivot = new Vector2(.5f, 0);
        rect.localRotation = Quaternion.identity;
        var camera = Camera.main;
        var uiCamera = canvas.GetComponent<Canvas>().worldCamera;
        const float duration = 2.32f;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float dip = Mathf.SmoothStep(0, 1, Mathf.Min(t, duration - t) / .30f);
            float phase = Mathf.Clamp01((t - .30f) / (duration - .60f)) * 4 * Mathf.PI;
            Vector3 local = new Vector3(-3 + 3.5f * Mathf.Cos(phase), 8 + 1.1f * Mathf.Sin(phase), 0);
            Vector2 screen = camera.WorldToScreenPoint(pot.transform.TransformPoint(local));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, uiCamera, out Vector2 center);
            // Keep the extra handle length above the grip and the sleeve hems below screen.
            float size = HandHeight * (.67f / .39f);
            float water = Mathf.Lerp(.18f, .255f, dip);
            rect.sizeDelta = new Vector2(size, size * 1.45f);
            rect.anchoredPosition = new Vector2(center.x, center.y - size * (water + .45f));
            stirMaterial.SetFloat("_Water", water);
            pot.StirSurface(dip > .65f ? (Vector2?)local : null);
            yield return null;
        }
        pot.StirSurface(null);
        pose.material = null;
        rect.pivot = new Vector2(.5f, .5f);
        pose.texture = sheet;
        pose.uvRect = Clasp;
        stirring = false;
        Draw();
    }

    public System.Collections.IEnumerator Throw(Sprite icon, Vector3 target)
    {
        if (!root) BeginFight();
        if (!root)
        {
            Debug.LogError("Chef hands need the canvas and 8-bit sheet assigned on TurnManager.");
            yield break;
        }
        root.gameObject.SetActive(true);
        if (!food)
        {
            food = new GameObject("Thrown ingredient", typeof(Image)).GetComponent<Image>();
            food.rectTransform.SetParent(root, false);
            food.raycastTarget = false;
            food.preserveAspect = true;
        }
        opening = acting = false;
        throwing = true;
        elapsed = .36f;
        Draw();
        food.sprite = icon;
        food.enabled = icon != null;
        float h = HandHeight;
        Vector2 screen = Camera.main.WorldToScreenPoint(target);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen,
            canvas.GetComponent<Canvas>().worldCamera, out Vector2 landing);
        // Grip fingertips in frame coordinates, relative to the center.
        Vector2 pinch = new Vector2(-.205f, .36f);
        Vector2 release = new Vector2(.20f, .77f) * h;
        const float windup = .46f, flight = .34f;
        for (float t = 0; t < windup + flight; t += Time.deltaTime)
        {
            float reach = Mathf.SmoothStep(0, 1, t / .17f);
            float flick = Mathf.SmoothStep(0, 1, (t - .30f) / .16f);
            float u = Mathf.Clamp01((t - windup) / flight);
            Vector2 point = Vector2.Lerp(new Vector2(.49f,.69f), new Vector2(.58f,.54f), reach) * h;
            point = Vector2.Lerp(point, release, flick);
            if (t < windup)
            {
                right.uvRect = Grip;
                Place(right, h, point.x / h - pinch.x, point.y / h - pinch.y - .5f, 0);
            }
            else
            {
                right.uvRect = Right;
                float recover = Mathf.SmoothStep(0, 1, u);
                Place(right, h, Mathf.Lerp(.43f, Stance, recover), -.18f, 13 - 9 * recover);
                point = Vector2.Lerp(release, landing, u) + Vector2.up * (h * 1.12f * u * (1 - u));
            }
            food.rectTransform.anchoredPosition = point;
            food.rectTransform.sizeDelta = Vector2.one * (h * Mathf.Lerp(.23f, .12f, u));
            food.rectTransform.localRotation = Quaternion.Euler(0, 0, 210 * u);
            yield return null;
        }
        right.uvRect = Right;
        food.enabled = throwing = false;
        Draw();
    }

    public void ShowAction(Texture frame)
    {
        if (!root || !frame) return;
        opening = false;
        acting = true;
        pose.texture = frame;
        pose.uvRect = new Rect(0, 0, 1, 1);
        Draw();
    }

    public void ResumeIdle()
    {
        opening = acting = false;
        elapsed = 0;
    }

    RawImage flash;
    Texture2D vignette;
    Transform view;
    Vector3 shake;
    float hitTime = -1;

    public void Recoil()
    {
        if (!canvas) return;
        if (!flash)
        {
            vignette = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            vignette.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float edge = Mathf.Max(Mathf.Abs(x - 63.5f), Mathf.Abs(y - 63.5f)) / 63.5f;
                vignette.SetPixel(x, y, new Color(1, .025f, .05f, Mathf.Pow(edge, 6)));
            }
            vignette.Apply(false, true);
            flash = new GameObject("Hit flash", typeof(RawImage)).GetComponent<RawImage>();
            flash.rectTransform.SetParent(canvas, false);
            flash.rectTransform.anchorMin = Vector2.zero;
            flash.rectTransform.anchorMax = Vector2.one;
            flash.rectTransform.sizeDelta = Vector2.zero;
            flash.texture = vignette;
            flash.raycastTarget = false;
            view = Camera.main.transform;
        }
        hitTime = Time.time;
        UpdateHit();
    }

    void UpdateHit()
    {
        if (!flash || !flash.enabled && hitTime < 0) return;
        float t = (Time.time - hitTime) / .28f;
        float fade = Mathf.Clamp01(1 - t);
        if (view)
        {
            Vector3 offset = new Vector3(Mathf.Sin(29 * t), Mathf.Cos(41 * t), 0) * (.065f * fade * fade);
            view.position += offset - shake;
            shake = offset;
        }
        if (root)
        {
            float kick = Mathf.Sin(Mathf.PI * Mathf.Sqrt(Mathf.Clamp01(t)));
            root.anchoredPosition = new Vector2(-.013f, -.075f) * (HandHeight / .39f * kick);
        }
        flash.color = new Color(1, 1, 1, .68f * fade * fade);
        flash.enabled = fade > 0;
        if (t >= 1) hitTime = -1;
    }

    public void Tick(bool fighting)
    {
        UpdateHit();
        if (!root) return;
        root.gameObject.SetActive(fighting);
        if (!fighting || throwing || stirring) return;
        float previous = elapsed;
        elapsed += Time.deltaTime;
        if (opening)
        {
            if (previous < .43f && elapsed >= .43f) Crack(1f);
            if (previous < .64f && elapsed >= .64f) Crack(1.24f);
            if (elapsed >= 1.04f) ResumeIdle();
        }
        Draw();
    }

    void Draw()
    {
        float h = HandHeight;
        if (gestureCanvas.overrideSorting != opening) gestureCanvas.overrideSorting = opening;
        pose.enabled = opening || acting;
        left.enabled = right.enabled = !pose.enabled;
        if (acting)
        {
            Place(pose, h, 0, 0, 0);
            return;
        }
        if (opening)
        {
            float rise = Mathf.SmoothStep(0, 1, elapsed / .32f);
            float drop = Mathf.SmoothStep(0, 1, (elapsed - .8f) / .24f);
            float kick = Snap(elapsed - .43f) + Snap(elapsed - .64f);
            Place(pose, h, .025f * kick, rise - drop - 1.14f - .09f * kick, 4 * kick - 2);
            return;
        }
        float lift = Mathf.SmoothStep(0, 1, elapsed / .36f);
        float breath = elapsed * 1.8f;
        float spread = Stance + .018f * Mathf.Cos(breath);
        float y = lift - 1.18f;
        Place(left, h, -spread, y + .032f * Mathf.Sin(breath), -4 + Mathf.Cos(breath));
        Place(right, h, spread, y + .038f * Mathf.Sin(breath + .6f), 4 - Mathf.Cos(breath + .6f));
    }

    static float Snap(float t) => t < 0 ? 0 : Mathf.Exp(-18 * t) * Mathf.Cos(32 * t);

    // Positions are relative to frame height, measured from the bottom center.
    static void Place(RawImage image, float h, float x, float y, float angle)
    {
        var rect = image.rectTransform;
        rect.sizeDelta = new Vector2(h * image.uvRect.width / image.uvRect.height * image.texture.width / image.texture.height, h);
        rect.anchoredPosition = new Vector2(x, y + .5f) * h;
        rect.localRotation = Quaternion.Euler(0, 0, angle);
    }

    void Crack(float pitch)
    {
        sound.pitch = pitch;
        sound.PlayOneShot(pop, .55f);
    }

    static AudioClip MakePop()
    {
        const int rate = 44100;
        var samples = new float[rate / 10];
        var noise = new System.Random(42);
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            samples[i] = ((float)noise.NextDouble() - .5f) * Mathf.Exp(-490 * t)
                + .6f * Mathf.Sin(2400 * t + 9 * (1 - Mathf.Exp(-600 * t))) * Mathf.Exp(-100 * t);
        }
        var clip = AudioClip.Create("Knuckle pop", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public void Dispose()
    {
        if (view) view.position -= shake;
        if (flash) Object.Destroy(flash.gameObject);
        if (vignette) Object.Destroy(vignette);
        if (stirMaterial) Object.Destroy(stirMaterial);

        if (pop) Object.Destroy(pop);
    }
}
