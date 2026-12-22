using UnityEngine;

public class TurnManager : MonoBehaviour
{
    public ChefHands hands = new ChefHands();
    public Player player;
    public Enemy enemy;
    [Range(1, 4)] public int enemyCount = 1;
    [Tooltip("Optional data for slots 2–4. Empty slots use the scene enemy.")]
    public EnemyData[] additionalEnemies = new EnemyData[3];
    [SerializeField, HideInInspector] bool scoutSlotInitialized;
    public Enemy[] Enemies { get; private set; }
    SpriteRenderer[] sprites;
    [System.Serializable]
    public sealed class Formation
    {
        public Enemy[] enemies;
        public RectTransform[] actions;
        public bool Ready(int count) =>
            enemies != null && actions != null && enemies.Length == count && actions.Length == count &&
            System.Array.TrueForAll(enemies, e => e && e.satiationMeter) &&
            System.Array.TrueForAll(actions, a => a);
    }

    [SerializeField, HideInInspector] Formation[] formations = new Formation[4];
    public RectTransform[] Actions { get; private set; }

    void Awake()
    {
        var formation = ShowFormation();
        Enemies = formation.enemies;
        Actions = formation.actions;
        cookingPot.enemy = enemy = Enemies[0];
        sprites = new SpriteRenderer[Enemies.Length];
        for (int i = 0; i < Enemies.Length; i++)
            sprites[i] = Enemies[i].GetComponent<SpriteRenderer>();
    }

    // Each party size owns its scene transforms. Only seed positions on first creation.
    Formation ShowFormation()
    {
        int count = Mathf.Clamp(enemyCount, 1, 4);
        var meter = enemy.satiationMeter;
        var template = (RectTransform)meter.transform.parent.Find("Next action");
        if (formations == null || formations.Length != 4) System.Array.Resize(ref formations, 4);
        if (formations[0] == null || !formations[0].Ready(1))
            formations[0] = new Formation { enemies = new[] { enemy }, actions = new[] { template } };
        var current = formations[count - 1] ??= new Formation();
        if (!current.Ready(count))
        {
            System.Array.Resize(ref current.enemies, count);
            System.Array.Resize(ref current.actions, count);
            for (int i = 0; i < count; i++)
            {
                string id = $" [{count} enemies - slot {i + 1}]";
                float step = .64f / count;
                float center = .27f + (i + .57f) * step;
                var foe = current.enemies[i];
                if (!foe)
                {
                    foe = current.enemies[i] = Instantiate(enemy, enemy.transform.parent);
                    foe.name = "Enemy" + id;
                    foe.satiationMeter = null;
                    var cam = Camera.main;
                    float width = Mathf.Min(2 * cam.orthographicSize * cam.aspect * step * .73f, 3.7f);
                    float scale = width / foe.GetComponent<SpriteRenderer>().sprite.bounds.size.x;
                    foe.transform.position = cam.ViewportToWorldPoint(new Vector3(center, .66f,
                        enemy.transform.position.z - cam.transform.position.z));
                    foe.transform.localScale = new Vector3(scale, scale, enemy.transform.localScale.z);
                }
                if (!foe.satiationMeter)
                {
                    var bar = CopyPanel((RectTransform)meter.transform, id);
                    foe.satiationMeter = bar.GetComponent<SatiationWedge>();
                    bar.anchorMin = bar.anchorMax = new Vector2(center - step * .39f, .66f);
                    bar.anchoredPosition = Vector2.zero;
                    bar.localScale *= count == 4 ? .76f : count == 3 ? .88f : 1;
                    ((RectTransform)bar.Find("WILT")).anchoredPosition = new Vector2(17, 14);
                    ((RectTransform)bar.Find("Enemy SPICY")).anchoredPosition = new Vector2(69, 14);
                    ((RectTransform)bar.Find("Fullness")).anchoredPosition = new Vector2(29, -10);
                }
                if (!current.actions[i])
                {
                    var intent = current.actions[i] = CopyPanel(template, id);
                    intent.anchorMin = intent.anchorMax = new Vector2(center - .07f * step, .66f);
                    intent.anchoredPosition = Vector2.down * (count == 2 ? 108 : count == 3 ? 90 : 75);
                }
            }
        }
        foreach (var layout in formations)
        {
            if (layout?.enemies == null) continue;
            bool visible = layout == current;
            foreach (var unit in layout.enemies)
            {
                if (!unit) continue;
                unit.gameObject.SetActive(visible);
                if (unit.satiationMeter) unit.satiationMeter.gameObject.SetActive(visible);
            }
            foreach (var panel in layout.actions)
                if (panel) panel.gameObject.SetActive(visible);
        }
        for (int i = 0; i < count; i++)
        {
            var data = i > 0 && additionalEnemies != null && i <= additionalEnemies.Length
                ? additionalEnemies[i - 1] : null;
            var unit = current.enemies[i];
            unit.enemyData = data ? data : enemy.enemyData;
            if (i > 0)
            {
                var renderer = unit.GetComponent<SpriteRenderer>();
                renderer.sprite = unit.enemyData && unit.enemyData.portrait
                    ? unit.enemyData.portrait : enemy.GetComponent<SpriteRenderer>().sprite;
            }
            var layout = current.actions[i].Find("Layout");
            var title = layout.Find("Enemy name");
            // Previously saved formations are scene copies and may predate the name row.
            if (!title)
            {
                title = Instantiate(template.Find("Layout/Enemy name"), layout, false);
                title.name = "Enemy name";
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    UnityEditor.Undo.RegisterCreatedObjectUndo(title.gameObject, "Add enemy name");
#endif
            }
            if (unit.enemyData) title.GetComponent<TMPro.TMP_Text>().text = unit.enemyData.enemyName;
            if (unit.enemyData && unit.enemyData.attacks.Length > 0)
            {
                var preview = unit.enemyData.attacks[0];
                layout.Find("Value").GetComponent<TMPro.TMP_Text>().text = AttackIndicator.Describe(preview, preview.damage);
            }
            title.Find("Target diamond").gameObject.SetActive(i == 0);
        }
        return current;
    }

    static RectTransform CopyPanel(RectTransform source, string id)
    {
        var copy = Instantiate(source, source.parent, false);
        copy.name = source.name + id;
        copy.SetSiblingIndex(source.GetSiblingIndex() + 1);
        return copy;
    }

#if UNITY_EDITOR
    public Formation VisibleLayout => formations?[Mathf.Clamp(enemyCount, 1, 4) - 1];

    [UnityEditor.InitializeOnLoadMethod]
    static void InstallPreview()
    {
        UnityEditor.EditorApplication.delayCall += RefreshScenes;
        UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (_, __) =>
            UnityEditor.EditorApplication.delayCall += RefreshScenes;
        UnityEditor.EditorApplication.playModeStateChanged += state =>
        {
            if (state == UnityEditor.PlayModeStateChange.EnteredEditMode) RefreshScenes();
        };
    }

    static void RefreshScenes()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var manager in FindObjectsByType<TurnManager>()) manager.RefreshPreview();
    }

    public void RefreshPreview()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ||
            !gameObject.scene.isLoaded || !enemy || !enemy.satiationMeter || !Camera.main ||
            !enemy.satiationMeter.transform.parent.Find("Next action")) return;
        // A scene open during the roster update can still have the old empty slot.
        if (!scoutSlotInitialized && gameObject.scene.path == "Assets/Scenes/SampleScene.unity")
        {
            var scout = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/EnemyScriptableObjects/Shallot Scout.asset");
            if (scout && scout.portrait)
            {
                UnityEditor.Undo.RecordObject(this, "Initialize Scout slot");
                if (additionalEnemies == null || additionalEnemies.Length == 0)
                    System.Array.Resize(ref additionalEnemies, 3);
                if (!additionalEnemies[0]) additionalEnemies[0] = scout;
                scoutSlotInitialized = true;
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
        }
        int count = Mathf.Clamp(enemyCount, 1, 4);
        if (VisibleLayout != null && VisibleLayout.Ready(count) &&
            VisibleLayout.enemies[0].gameObject.activeSelf)
        {
            bool same = true;
            for (int i = 0; i < count; i++)
            {
                var data = i > 0 && additionalEnemies != null && i <= additionalEnemies.Length
                    ? additionalEnemies[i - 1] : null;
                var title = VisibleLayout.actions[i].Find("Layout/Enemy name");
                if (!title || (VisibleLayout.enemies[i].enemyData &&
                    title.GetComponent<TMPro.TMP_Text>().text != VisibleLayout.enemies[i].enemyData.enemyName)) same = false;
                var expected = data ? data : enemy.enemyData;
                if (VisibleLayout.enemies[i].enemyData != expected) same = false;
                if (i > 0)
                {
                    var sprite = expected && expected.portrait ? expected.portrait : enemy.GetComponent<SpriteRenderer>().sprite;
                    if (VisibleLayout.enemies[i].GetComponent<SpriteRenderer>().sprite != sprite) same = false;
                }
            }
            if (same) return;
        }
        const string operation = "Change enemy formation";
        UnityEditor.Undo.RegisterCompleteObjectUndo(this, operation);
        var known = new System.Collections.Generic.HashSet<GameObject>();
        void Track(GameObject obj)
        {
            if (!obj || !known.Add(obj)) return;
            UnityEditor.Undo.RecordObject(obj, operation);
        }
        Track(enemy.gameObject);
        Track(enemy.satiationMeter.gameObject);
        Track(enemy.satiationMeter.transform.parent.Find("Next action").gameObject);
        foreach (var layout in formations)
        {
            if (layout?.enemies == null) continue;
            foreach (var unit in layout.enemies)
                if (unit)
                {
                    UnityEditor.Undo.RecordObject(unit, operation);
                    UnityEditor.Undo.RecordObject(unit.GetComponent<SpriteRenderer>(), operation);
                    Track(unit.gameObject);
                    if (unit.satiationMeter) Track(unit.satiationMeter.gameObject);
                }
            foreach (var action in layout.actions) if (action) Track(action.gameObject);
        }
        var current = ShowFormation();
        void Created(GameObject obj)
        {
            if (!known.Contains(obj)) UnityEditor.Undo.RegisterCreatedObjectUndo(obj, operation);
        }
        for (int i = 0; i < count; i++)
        {
            var unit = current.enemies[i];
            Created(unit.gameObject);
            Created(unit.satiationMeter.gameObject);
            Created(current.actions[i].gameObject);
        }
        foreach (var obj in known)
            if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(obj))
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif

    public void ChooseTarget(int index)
    {
        if (Reading || !CanCook || cookingPot.AutoCooking || cookingPot.Throwing) return;
        if (index >= 0 && index < Enemies.Length) SelectTarget(Enemies[index]);
    }

    void SelectTarget(Enemy target)
    {
        if (target && target.Hungry) cookingPot.enemy = enemy = target;
    }

    public bool Retarget()
    {
        if (enemy && enemy.Hungry) return true;
        foreach (var other in Enemies)
            if (other && other.Hungry) { SelectTarget(other); return true; }
        return false;
    }

    void HandleTargeting()
    {
        if (Enemies.Length < 2 || Reading || !CanCook || cookingPot.AutoCooking || cookingPot.Throwing) return;
        bool click = Input.GetMouseButtonDown(0) &&
            !(UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject() ?? false);
        for (int i = 0; i < Enemies.Length; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) SelectTarget(Enemies[i]);
            if (!click) continue;
            var bounds = sprites[i].bounds;
            var point = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            point.z = bounds.center.z;
            if (bounds.Contains(point)) SelectTarget(Enemies[i]);
        }
    }

    private bool isPlayerTurn = true;

    public CookingPot cookingPot;  // Reference to the CookingPot script

    bool runEnded;
    bool reading;
    public bool Reading
    {
        get => reading;
        set
        {
            reading = value;
            foreach (var foe in Enemies) foe.SetBookOpen(value);
        }
    }
    private void Start()
    {
        hands.BeginFight(cookingPot.GetComponent<SpriteRenderer>());
        player.Hit += hands.Recoil;
        StartPlayerTurn();
    }

    private void Update()
    {
        HandleTargeting();
        hands.Tick(!Reading && !runEnded && enemy != null && player != null && player.health > 0);
    }

    private void OnDestroy()
    {
        if (player) player.Hit -= hands.Recoil;
        hands.Dispose();
    }

    // Called when it's the player's turn
    private void StartPlayerTurn()
    {
        if (player.inventory.Choosing)
        {
            player.inventory.Changed += ResumeAfterExchange;
            return;
        }
        if (player.inventory.Total == 0)
        {
            EndRun(true);
            return;
        }
        player.BeginCookingTurn();
        player.TickSpicy();
        player.ApplyBurnDamage();
        if (player.health <= 0) EndRun(false);
        
        // Any other player actions here (add ingredients, attack, etc.)
        Debug.Log("Player's Turn: Start.");
    }

    void ResumeAfterExchange()
    {
        player.inventory.Changed -= ResumeAfterExchange;
        StartPlayerTurn();
    }

    void EndRun(bool empty)
    {
        if (runEnded) return;
        runEnded = true;
        player.GetComponent<TravelPack>().ShowDefeat(empty);
    }

    public bool CanCook => !runEnded && !player.inventory.Choosing && isPlayerTurn && enemy && enemy.Hungry && player.health > 0;

    [SerializeField] bool playStirAnimation = false;
    [SerializeField, Min(0)] float enemyTurnDelay = .65f;
    public bool Stirring { get; private set; }

    public void EndPlayerTurn()
    {
        if (Reading || !CanCook || !cookingPot || cookingPot.Throwing || cookingPot.AutoCooking) return;
        isPlayerTurn = false;
        StartCoroutine(FinishDish());
    }

    private System.Collections.IEnumerator FinishDish()
    {
        if (playStirAnimation)
        {
            Stirring = true;
            yield return hands.Stir(cookingPot);
            Stirring = false;
        }
        if (!enemy || player.health <= 0)
        {
            cookingPot.FinishCookbookMessages();
            yield break;
        }
        cookingPot.OnEndTurn();
        player.EndCookingTurn();
        if (player.health <= 0) { EndRun(false); yield break; }
        if (!Retarget()) yield break;
        yield return new WaitForSeconds(enemyTurnDelay);
        foreach (var foe in Enemies)
            if (foe.Hungry) foe.Digest();
        if (!Retarget()) yield break;
        foreach (var foe in Enemies)
        {
            if (!foe.Hungry) continue;
            yield return foe.PerformTurnAction(player);
            if (player.health <= 0) { EndRun(false); yield break; }
        }
        if (Retarget()) EndEnemyTurn();
    }
    // Called when the enemy ends their turn, this method ends the enemy's turn
    // and transitions back to the player's turn.
    public void EndEnemyTurn()
    {
        player.ExpireCalcium();
        // End the enemy's turn and switch to player's turn
        isPlayerTurn = true;
        cookingPot.ResetCookingState();  // Reset cooking state at the end of the turn

        Debug.Log("Enemy's turn is over.");
        StartPlayerTurn();  // Transition back to player's turn
    }

    public void EndTurn() => EndPlayerTurn();
}
#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(TurnManager))]
public sealed class TurnManagerInspector : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        var manager = (TurnManager)target;
        bool changed = DrawDefaultInspector();
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
        bool refresh = GUILayout.Button("Refresh enemy preview");
        if (changed || refresh || manager.VisibleLayout == null || !manager.VisibleLayout.Ready(manager.enemyCount) ||
            !manager.VisibleLayout.enemies[0].gameObject.activeSelf)
            manager.RefreshPreview();
        var layout = manager.VisibleLayout;
        if (layout == null || !layout.Ready(manager.enemyCount)) return;
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField("Edit this formation", UnityEditor.EditorStyles.boldLabel);
        for (int i = 0; i < layout.enemies.Length; i++)
        {
            var unit = layout.enemies[i];
            using (new UnityEditor.EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"Slot {i + 1}", GUILayout.Width(46));
                if (GUILayout.Button("Enemy")) UnityEditor.Selection.activeGameObject = unit.gameObject;
                if (GUILayout.Button("Hunger")) UnityEditor.Selection.activeGameObject = unit.satiationMeter.gameObject;
                if (GUILayout.Button("Name")) UnityEditor.Selection.activeGameObject = layout.actions[i].Find("Layout/Enemy name").gameObject;
                if (GUILayout.Button("Action")) UnityEditor.Selection.activeGameObject = layout.actions[i].gameObject;
            }
        }
    }
}
#endif
