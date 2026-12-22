using System.Collections;
using System.Collections.Generic;  // Add this to use Dictionary
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public EnemyData enemyData;  // Reference to the EnemyData ScriptableObject
    public SatiationWedge satiationMeter;


    [SerializeField, Range(.25f, 1.5f)] float animationSpeed = .6f;
    float AnimationDelta => Time.deltaTime * animationSpeed;
    WaitForSeconds Hold(float seconds) => new WaitForSeconds(seconds / animationSpeed);

    int fullness, capacity, perTurn;
    float turnsLeft;
    [SerializeField] Texture2D actionSheet;
    [SerializeField] Texture2D reactionSheet;
    readonly Sprite[] reactions = new Sprite[4];
    Coroutine recoil;
    Sprite idle;
    Sprite[] blunderbuss;
    enum GunPose { Raise, Aim, Fire, Smoke, Load, Seat }
    readonly Sprite[] poses = new Sprite[4];
    Vector3 restPosition, restScale;
    public bool Hungry => fullness < capacity;
    [Min(0)] public int calcium;
    public void RemoveCalcium(int amount) => calcium = Mathf.Max(0, calcium - Mathf.Max(0, amount));
    public int Wilt { get; private set; }
    public int Spicy { get; private set; }
    public void AddSpicy(int amount) => Spicy += Mathf.Max(0, amount);
    public void ApplyWilt(int amount) => Wilt += Mathf.Max(0, amount);
    public int DamageBonus { get; private set; }
    int cycleIndex;
    int ingredientsUsed;
    public void CountIngredient() => ingredientsUsed++;
    public int IngredientBonus(Attack attack) => ingredientsUsed * attack.damagePerIngredient;
    public int PerHit(Attack attack) => AttackDamage(attack.damage + IngredientBonus(attack));
    public int AttackDamage(int damage) => damage <= 0 ? 0 : Mathf.Max(0, damage + DamageBonus - Wilt);
    public bool WillAct => Hungry && Spicy + (turnsLeft > 0 ? perTurn : 0) < capacity - fullness + calcium;

    public int TotalAttackDamage(Attack attack) => PerHit(attack) * attack.HitCount;

    void OnDestroy()
    {
        if (sleepGlyph) Destroy(sleepGlyph);
        if (sleepTexture) Destroy(sleepTexture);
        foreach (var frame in poses) if (frame) Destroy(frame);
        if (blunderbuss != null)
            foreach (var frame in blunderbuss) if (frame) Destroy(frame);
        foreach (var frame in reactions) if (frame) Destroy(frame);
    }

    private SpriteRenderer spriteRenderer;  // Reference to the enemy's sprite renderer

    private void Start()
    {
        // Initialize the enemy stats from EnemyData
        if (enemyData != null)
        {
            capacity = Mathf.Max(1, enemyData.capacity);
            perTurn = enemyData.satiationPerTurn;
            turnsLeft = enemyData.duration;
            PlanNextAction();
            UpdateMeter();
        }
        else
        {
            Debug.LogError("EnemyData is not assigned!");
        }

        // Get the SpriteRenderer component
        spriteRenderer = GetComponent<SpriteRenderer>();
        restPosition = transform.localPosition;
        restScale = transform.localScale;
        if (spriteRenderer && enemyData && enemyData.portrait)
        {
            idle = spriteRenderer.sprite = enemyData.portrait;
            if (enemyData.blunderbussSheet) PrepareBlunderbuss(enemyData.blunderbussSheet);
            return;
        }
        if (spriteRenderer && actionSheet && spriteRenderer.sprite)
        {
            idle = spriteRenderer.sprite;
            int w = actionSheet.width / 2, h = actionSheet.height / 2;
            for (int i = 0; i < poses.Length; i++)
            {
                Rect cell = new Rect(i % 2 * w, (1 - i / 2) * h, w, h);
                poses[i] = Sprite.Create(actionSheet, cell, Vector2.one * .5f,
                    w / idle.bounds.size.x, 0, SpriteMeshType.FullRect);
            }
        }
        if (idle && reactionSheet)
        {
            // Unequal cells, measured from the bottom left. Align each pose at the paws.
            Rect[] cells = {
                new Rect(40, 638, 540, 590), new Rect(685, 617, 500, 565),
                new Rect(0, 59, 560, 440), new Rect(563, 79, 690, 330)
            };
            for (int i = 0; i < cells.Length; i++)
                reactions[i] = Sprite.Create(reactionSheet, cells[i], new Vector2(.5f, 0),
                    700 / idle.bounds.size.x, 0, SpriteMeshType.FullRect);
        }
        if (spriteRenderer == null)
        {
            Debug.LogError("SpriteRenderer not found on Enemy!");
        }
    }


    void PrepareBlunderbuss(Texture2D sheet)
    {
        // Align each bulb tip to the shaded portrait. The gun shifts the visible bounds.
        float[] tips = { 229.5f, 197.5f, 173.5f, 225.5f, 181, 176 };
        blunderbuss = new Sprite[tips.Length];
        float w = sheet.width / 3f, h = sheet.height / 2f;
        for (int i = 0; i < tips.Length; i++)
        {
            var cell = new Rect(i % 3 * w, (1 - i / 3) * h, w, h);
            float bodyHeight = i < 3 ? 548 : 577;
            float bottom = i < 3 ? 65 : 40;
            var pivot = new Vector2(tips[i] / 418f, (bottom + bodyHeight * .5f) / 627f);
            float ppu = bodyHeight * h / 627f / (idle.bounds.size.y * .93f);
            blunderbuss[i] = Sprite.Create(sheet, cell, pivot, ppu, 0, SpriteMeshType.FullRect);
        }
    }

    IEnumerator GunFrame(GunPose pose, float duration)
    {
        spriteRenderer.sprite = blunderbuss[(int)pose];
        yield return Hold(duration);
    }

    void UpdateMeter()
    {
        satiationMeter.gameObject.SetActive(Hungry);
        if (Hungry) satiationMeter.SetLevel(fullness, capacity);
    }

    public void Feed(int amount)
    {
        if (!Hungry || amount <= 0) return;
        int blocked = Mathf.Min(calcium, amount);
        RemoveCalcium(blocked);
        if (blocked == amount) return;
        int gain = Mathf.Min(amount - blocked, capacity - fullness);
        fullness += gain;
        UpdateMeter();
        if (FloatingTextManager.Instance)
            FloatingTextManager.Instance.ShowSatiation(gain, satiationMeter.transform.position);
        if (recoil != null) StopCoroutine(recoil);
        if (idle) recoil = StartCoroutine(React());
    }
    IEnumerator React()
    {
        Vector3 floor = restPosition - Vector3.up * (idle.bounds.extents.y * restScale.y);
        transform.localScale = restScale;
        spriteRenderer.sprite = idle;
        for (float t = 0; t < .22f; t += AnimationDelta)
        {
            float kick = Mathf.Sin(Mathf.PI * Mathf.Sqrt(t / .22f));
            // A quick gulp, keeping the paws grounded as the hound dips.
            transform.localPosition = restPosition + Vector3.down * (idle.bounds.extents.y * restScale.y * .08f * kick);
            transform.localScale = Vector3.Scale(restScale, new Vector3(1 + .04f * kick, 1 - .08f * kick, 1));
            yield return null;
        }
        transform.localScale = restScale;
        if (Hungry)
        {
            transform.localPosition = restPosition;
            spriteRenderer.sprite = idle;
            recoil = null;
            yield break;
        }

        if (reactions[1])
        {
            transform.localPosition = floor;
            spriteRenderer.sprite = reactions[1];
            yield return Hold(.16f);
            spriteRenderer.sprite = reactions[2];
            yield return Hold(.14f);
            spriteRenderer.sprite = reactions[3];
        }
        else
        {
            transform.localPosition = Vector3.Lerp(restPosition, floor, .28f);
            transform.localRotation = Quaternion.Euler(0, 0, -18);
        }
        if (!reactions[1]) transform.localScale = Vector3.Scale(restScale, new Vector3(1, .72f, 1));
        letters = CreateSleepLetters();
        float asleep = 0;

        while (!Hungry)
        {
            for (int i = 0; i < letters.Length; i++)
            {
                float age = asleep - i * .65f;
                if (age < 0) continue;
                float t = Mathf.Repeat(age, 1.95f) / 1.95f;
                var letter = letters[i];
                letter.enabled = !bookOpen;
                letter.color = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(t * 8, (1 - t) * 4)));
                letter.transform.localPosition = new Vector3(-10 - 4 * t + Mathf.Sin(t * 7) * 1.2f, 11 + 13 * t, 0);
                if (!reactions[1]) letter.transform.localPosition += new Vector3(5, 3, 0);
                letter.transform.localScale = Vector3.one * (.65f + .75f * t);
            }
            asleep += AnimationDelta;
            yield return null;
        }
    }

    Texture2D sleepTexture;
    Sprite sleepGlyph;
    SpriteRenderer[] letters;
    bool bookOpen;

    public void SetBookOpen(bool open)
    {
        bookOpen = open;
        if (open && letters != null)
            foreach (var letter in letters) letter.enabled = false;
    }

    SpriteRenderer[] CreateSleepLetters()
    {
        // One shared pixel glyph with a dark outline for contrast against the scenery.
        sleepTexture = new Texture2D(9, 9, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[81];
        for (int y = 1; y <= 7; y++)
        for (int x = 1; x <= 7; x++)
        {
            if (y > 2 && y < 6 && x != y && x != y + 1) continue;
            for (int j = -1; j <= 1; j++)
            for (int k = -1; k <= 1; k++)
            {
                int index = (y + j) * 9 + x + k;
                if (pixels[index].a == 0) pixels[index] = new Color32(44, 18, 56, 255);
            }
            pixels[y * 9 + x] = new Color32(192, 236, 255, 255);
        }
        sleepTexture.SetPixels32(pixels);
        sleepTexture.Apply(false);
        sleepGlyph = Sprite.Create(sleepTexture, new Rect(0, 0, 9, 9), Vector2.one * .5f, 2, 0, SpriteMeshType.FullRect);
        var letters = new SpriteRenderer[3];
        for (int i = 0; i < letters.Length; i++)
        {
            var letter = new GameObject("Sleep Z").AddComponent<SpriteRenderer>();
            letter.transform.SetParent(transform, false);
            letter.sprite = sleepGlyph;
            letter.sortingLayerID = spriteRenderer.sortingLayerID;
            letter.sortingOrder = spriteRenderer.sortingOrder;
            letter.enabled = false;
            letters[i] = letter;
        }
        return letters;
    }

    public void AddSlowSatiation(int amount, float duration)
    {
        if (!Hungry) return;
        perTurn += amount;
        turnsLeft = Mathf.Max(turnsLeft, duration);
        if (FloatingTextManager.Instance)
            FloatingTextManager.Instance.ShowSatiation(amount, satiationMeter.transform.position, perTurn: true);
    }

    public void Digest()
    {
        if (!Hungry) return;
        int gain = Spicy;
        if (Spicy > 0) Spicy--;
        if (turnsLeft > 0)
        {
            gain += perTurn;
            if (--turnsLeft <= 0) perTurn = 0;
        }
        Feed(gain);
    }
    private Dictionary<Attack, float> attackCooldowns = new Dictionary<Attack, float>();

    public Attack NextAction { get; private set; }

    void PlanNextAction()
    {
        if (enemyData.cycleAttacks && enemyData.attacks.Length > 0)
        {
            NextAction = enemyData.attacks[cycleIndex];
            cycleIndex = (cycleIndex + 1) % enemyData.attacks.Length;
            return;
        }
        // Reduce cooldowns for all attacks
        List<Attack> availableAttacks = new List<Attack>();

        foreach (var attack in enemyData.attacks)
        {
            if (DamageBonus > 0 && attack.nextHitBonus > 0) continue;
            if (!attackCooldowns.ContainsKey(attack))
                attackCooldowns[attack] = 0f;  // Ensure all attacks are tracked

            if (attackCooldowns[attack] <= 0f)
                availableAttacks.Add(attack);
            else
                attackCooldowns[attack] -= 1f; // Decrease cooldown per turn
        }

        NextAction = availableAttacks.Count == 0 ? null :
            availableAttacks[Random.Range(0, availableAttacks.Count)];
    }

    public IEnumerator PerformTurnAction(Player player)
    {
        while (Hungry && recoil != null) yield return null;
        if (!Hungry) yield break;
        var selectedAttack = NextAction;
        if (selectedAttack != null)
        {

            // Perform attack
            Debug.Log($"Enemy performs {selectedAttack.attackName} attack!");
            bool gun = blunderbuss != null;
            bool firing = selectedAttack.damage > 0;
            if (gun)
            {
                if (firing)
                {
                    yield return GunFrame(GunPose.Raise, .13f);
                    yield return GunFrame(GunPose.Aim, .29f);
                    // Resolve the hit on the same frame as the flash.
                    spriteRenderer.sprite = blunderbuss[(int)GunPose.Fire];
                }
                else
                {
                    yield return GunFrame(GunPose.Raise, .11f);
                    yield return GunFrame(GunPose.Load, .30f);
                    yield return GunFrame(GunPose.Seat, .21f);
                    yield return GunFrame(GunPose.Raise, .12f);
                }
            }
            else if (idle && !poses[0])
            {
                if (selectedAttack.damage > 0)
                {
                    yield return Move(idle, Vector3.down * .08f, 1.05f, .16f);
                    yield return Move(idle, new Vector3(.12f, .15f, 0), .94f, .07f);
                }
                else
                {
                    yield return Move(idle, Vector3.down * .22f, .88f, .24f);
                }
            }
            else if (idle)
            {
                bool roar = selectedAttack.attackName == "Howl";
                bool claw = selectedAttack.attackName == "Dual Slash";
                int strike = roar ? 3 : claw ? 2 : 1;
                Vector3 reach = roar ? Vector3.zero :
                    new Vector3(claw ? -.32f : 0, -.72f, 0);
                float peak = roar ? .83f : 1.18f;
                yield return Move(poses[0], Vector3.down * .17f, .87f, .19f);
                if (!Hungry) yield break;
                yield return Move(poses[strike], reach, peak, .13f);
                if (!Hungry) yield break;
            }
            for (int hit = 0; hit < selectedAttack.HitCount && player.health > 0; hit++)
            {
                if (hit > 0)
                {
                    if (poses[0])
                    {
                        yield return Move(poses[0], Vector3.zero, .94f, .10f);
                        yield return Move(poses[2], new Vector3(.32f, -.72f, 0), 1.18f, .13f);
                    }
                    else yield return Hold(.15f);
                }
                player.ReceiveAttack(PerHit(selectedAttack));
            }
            if (selectedAttack.damage > 0) DamageBonus = 0;
            DamageBonus += selectedAttack.nextHitBonus;
            if (player.health > 0) player.AddSpicy(selectedAttack.spicy);
            if (gun)
            {
                if (firing)
                {
                    yield return Hold(.085f);
                    yield return GunFrame(GunPose.Smoke, .25f);
                }
                spriteRenderer.sprite = idle;
            }
            else if (idle)
            {
                yield return Hold(selectedAttack.damage > 0 ? .09f : .32f);
                if (!Hungry) yield break;
                yield return Move(idle, Vector3.zero, 1, .22f);
            }

            // Apply cooldown for this attack
            attackCooldowns[selectedAttack] = selectedAttack.cooldown;

        }
        else
        {
            Debug.Log("All attacks are on cooldown, enemy skips turn.");
        }
        EndTurn();
        if (Hungry && player.health > 0) PlanNextAction();
    }




    IEnumerator Move(Sprite frame, Vector3 offset, float scale, float duration)
    {
        spriteRenderer.sprite = frame;
        Vector3 from = transform.localPosition, size = transform.localScale;
        for (float t = 0; t < duration && Hungry; t += AnimationDelta)
        {
            float f = Mathf.SmoothStep(0, 1, t / duration);
            transform.localPosition = Vector3.Lerp(from, restPosition + offset, f);
            transform.localScale = Vector3.Lerp(size, restScale * scale, f);
            yield return null;
        }
        if (!Hungry) yield break;
        transform.localPosition = restPosition + offset;
        transform.localScale = restScale * scale;
    }

    // Function to end the enemy's turn
    private void EndTurn()
    {
        ingredientsUsed = 0;
        Wilt = 0;
        Debug.Log("Enemy's turn has ended.");
    }
}
