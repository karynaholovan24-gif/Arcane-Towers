
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;

public class ArcaneTowersGame : MonoBehaviour
{
    [Header("Game Result Images")]
    public Sprite victoryImage;
    public Sprite defeatImage;
    public Sprite drawImage;
    public Sprite resultRestartButtonSprite;

    [Header("Result Image Layout")]
    public Vector2 victoryImageOffset = new Vector2(0f, -32.5f);
    public Vector2 defeatImageOffset = new Vector2(0f, -32.5f);
    public Vector2 drawImageOffset = new Vector2(0f, -32.5f);

    public Vector2 victoryImageSize = new Vector2(280f, 45f);
    public Vector2 defeatImageSize = new Vector2(280f, 45f);
    public Vector2 drawImageSize = new Vector2(280f, 45f);

    [Header("Healing Effects")]
    public Sprite healingHeartSprite;

    [Header("Fireball Animation")]
    public Sprite[] fireballFrames;

    [Header("Structure Explosion")]
    public RuntimeAnimatorController structureExplosionController;

    [Header("Arrow")]
    public Sprite arrowSprite;

    [Header("Attack Sounds")]
    public AudioClip warriorAttackSound;
    public AudioClip archerAttackSound;
    public AudioClip golemAttackSound;
    public AudioClip dragonAttackSound;
    public AudioClip druidAttackSound;
    public AudioClip priestAttackSound;
    public AudioClip towerDestroyedSound;

    [Header("Battle Music")]
    public AudioClip battleMusic;

    [Range(0f, 1f)]
    public float musicVolume = 0.35f;

    private AudioSource battleMusicSource;

    [Header("Game Result Sounds")]
    public AudioClip victorySound;
    public AudioClip defeatSound;

    [Range(0f, 1f)]
    public float attackVolume = 0.7f;
    public AudioClip towerAttackSound;
    private AudioSource gameAudioSource;
    public AudioClip buttonHoverSound;

    private readonly Dictionary<string, bool> buttonWasHovered =
        new Dictionary<string, bool>();

    [Header("Character Cards")]
    public Sprite[] characterCardSprites;

    [Header("Blue Character Prefabs")]
    public GameObject warriorBluePrefab;
    public GameObject archerBluePrefab;
    public GameObject golemBluePrefab;
    public GameObject dragonBluePrefab;
    public GameObject druidBluePrefab;
    public GameObject priestBluePrefab;

    [Header("Red Character Prefabs")]
    public GameObject warriorRedPrefab;
    public GameObject archerRedPrefab;
    public GameObject golemRedPrefab;
    public GameObject dragonRedPrefab;
    public GameObject druidRedPrefab;
    public GameObject priestRedPrefab;

    [Header("Blue Buildings")]
    public GameObject blueCastle;
    public GameObject blueLeftTower;
    public GameObject blueRightTower;

    [Header("Red Buildings")]
    public GameObject redCastle;
    public GameObject redLeftTower;
    public GameObject redRightTower;
    class Structure
    {
        public GameObject obj;
        public int team;
        public int hp, maxHp;
        public bool castle;
        public float range, cooldown;
        public Transform hpFill;
        public float hpBarWidth;
    }

    class Soldier
    {
        public GameObject obj;
        public int team;
        public string type;
        public int hp, maxHp, damage;
        public float speed, range, cooldown;
        public float attackAnimationTimer;
        public bool flying;
        public bool buildingsOnly;
        public bool crossingBridge;
        public Vector2 bridgeExit;
    }

    readonly List<Structure> structures = new List<Structure>();
    readonly List<Soldier> soldiers = new List<Soldier>();

    Sprite squareSprite, circleSprite;
    Camera cam;

    [Header("Bridge Positions")]
    public Transform leftBridge;
    public Transform rightBridge;

    int energy = 5;
    const int MaxEnergy = 10;
    float energyProgress;
    float matchTime = 240f;
    float aiTimer = 2f;
    float aiSpellTimer = 5f;

    int selectedCard = 0;
    readonly List<int> hand = new List<int>();
    readonly Queue<int> cardQueue = new Queue<int>();
    int aiEnergy = 5;
    float aiEnergyProgress;
    readonly List<int> aiHand = new List<int>();
    readonly Queue<int> aiCardQueue = new Queue<int>();
    bool gameOver = false;
    bool isPaused = false;

    [Header("Pause Menu Buttons")]
    public Sprite continueButtonSprite;
    public Sprite restartButtonSprite;
    public Sprite exitToMenuButtonSprite;
    public Sprite pauseButtonSprite;
    private readonly Dictionary<string, float> pauseButtonScales =
    new Dictionary<string, float>();
    string result = "";
    string message = "Choose a card, then click your side of the arena.";

    readonly string[] cardNames =
 {
    "Warrior", "Archer", "Golem", "Dragon",
    "Druid", "Priest", "Fireball", "Healing"
};

    readonly int[] costs = { 3, 3, 5, 4, 4, 3, 4, 3 };

    void Start()
    {
        gameAudioSource = GetComponent<AudioSource>();

        if (gameAudioSource == null)
            gameAudioSource = gameObject.AddComponent<AudioSource>();

        gameAudioSource.playOnAwake = false;
        gameAudioSource.spatialBlend = 0f;

        battleMusicSource = gameObject.AddComponent<AudioSource>();
        battleMusicSource.clip = battleMusic;
        battleMusicSource.loop = true;
        battleMusicSource.playOnAwake = false;
        battleMusicSource.volume = musicVolume;
        battleMusicSource.spatialBlend = 0f;

        if (battleMusic != null)
            battleMusicSource.Play();

        CreateSprites();

        cam = Camera.main;
        if (cam == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cam = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
        }

        RegisterSceneBuildings();
        InitDeck();
    }

    void InitDeck()
    {
        hand.Clear();
        cardQueue.Clear();
        aiHand.Clear();
        aiCardQueue.Clear();

        for (int i = 0; i < cardNames.Length; i++)
        {
            if (i < 4)
            {
                hand.Add(i);
                aiHand.Add(i);
            }
            else
            {
                cardQueue.Enqueue(i);
                aiCardQueue.Enqueue(i);
            }
        }

        selectedCard = hand[0];
    }

    void CycleCard(int cardId)
    {
        int handIndex = hand.IndexOf(cardId);
        if (handIndex == -1) return;

        cardQueue.Enqueue(cardId);
        int nextCard = cardQueue.Dequeue();
        hand[handIndex] = nextCard;
        selectedCard = hand[handIndex];
    }

    void CycleAICard(int cardId)
    {
        int handIndex = aiHand.IndexOf(cardId);
        if (handIndex == -1) return;

        aiCardQueue.Enqueue(cardId);
        int nextCard = aiCardQueue.Dequeue();
        aiHand[handIndex] = nextCard;
    }

    void CreateSprites()
    {
        squareSprite = MakeSprite(false);
        circleSprite = MakeSprite(true);
    }

    Sprite MakeSprite(bool circle)
    {
        int size = 32;
        Texture2D tex = new Texture2D(size, size);
        tex.filterMode = FilterMode.Point;

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                bool inside = !circle || dx * dx + dy * dy <= 1f;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), 32f);
    }

    GameObject MakeShape(string name, Vector2 pos, Vector2 size,
        Color color, bool circle = false, int order = 0)
    {
        GameObject obj = new GameObject(name);
        obj.transform.position = pos;
        obj.transform.localScale = size;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = circle ? circleSprite : squareSprite;
        sr.color = color;
        sr.sortingOrder = order;
        return obj;
    }

    void BuildArena()
    {
        MakeShape("Arena", Vector2.zero, new Vector2(10, 16),
            new Color(0.25f, 0.42f, 0.29f), false, -10);

        for (int lane = -1; lane <= 1; lane += 2)
        {
            MakeShape("Road", new Vector2(lane * 2.5f, 0),
                new Vector2(1.5f, 16),
                new Color(0.52f, 0.43f, 0.32f), false, -9);

            for (int y = -7; y <= 7; y += 2)
                MakeShape("RoadMark",
                    new Vector2(lane * 2.5f, y),
                    new Vector2(0.08f, 0.6f),
                    new Color(0.68f, 0.58f, 0.43f), false, -8);
        }

        MakeShape("River", new Vector2(0, 0),
            new Vector2(10, 0.22f),
            new Color(0.18f, 0.57f, 0.78f), false, -7);

        MakeShape("BridgeLeft", new Vector2(-2.5f, 0),
            new Vector2(1.8f, 0.55f),
            new Color(0.68f, 0.56f, 0.39f), false, -6);

        MakeShape("BridgeRight", new Vector2(2.5f, 0),
            new Vector2(1.8f, 0.55f),
            new Color(0.68f, 0.56f, 0.39f), false, -6);
    }

    void RegisterSceneBuildings()
    {
        AddSceneBuilding(blueCastle, 0, true);
        AddSceneBuilding(blueLeftTower, 0, false);
        AddSceneBuilding(blueRightTower, 0, false);

        AddSceneBuilding(redCastle, 1, true);
        AddSceneBuilding(redLeftTower, 1, false);
        AddSceneBuilding(redRightTower, 1, false);
    }

    void AddSceneBuilding(GameObject obj, int team, bool castle)
    {
        if (obj == null)
        {
            Debug.LogError("Arcane Towers: не підключено одну з будівель!");
            return;
        }

        SortingGroup sortingGroup = obj.GetComponent<SortingGroup>();

        if (sortingGroup == null)
            sortingGroup = obj.AddComponent<SortingGroup>();

        sortingGroup.sortingOrder =
            100 + Mathf.RoundToInt(-obj.transform.position.y * 10f) + (castle && team == 0 ? 50 : 0);

        int hp = castle ? 3000 : 1500;

        structures.Add(new Structure
        {
            obj = obj,
            team = team,
            hp = hp,
            maxHp = hp,
            castle = castle,
            range = castle ? 3.4f : 3f,
            cooldown = 0.5f
        });
        CreateStructureHealthBar(structures[structures.Count - 1]);
    }
    void BuildStructures()
    {
        AddStructure(0, -6.4f, 0, true);
        AddStructure(0, 6.4f, 1, true);

        AddStructure(-2.5f, -2.4f, 0, false);
        AddStructure(2.5f, -2.4f, 0, false);
        AddStructure(-2.5f, 2.4f, 1, false);
        AddStructure(2.5f, 2.4f, 1, false);
    }

    void AddStructure(float x, float y, int team, bool castle)
    {
        int hp = castle ? 3000 : 1500;
        Color color = team == 0
            ? new Color(0.2f, 0.55f, 1f)
            : new Color(1f, 0.28f, 0.25f);

        GameObject obj = MakeShape(
            castle ? "Main Fortress" : "Defense Tower",
            new Vector2(x, y),
            castle ? new Vector2(1.25f, 1.1f) : new Vector2(0.85f, 0.85f),
            color, false, 2);

        structures.Add(new Structure
        {
            obj = obj,
            team = team,
            hp = hp,
            maxHp = hp,
            castle = castle,
            range = castle ? 3.4f : 3f,
            cooldown = 0.5f
        });
    }

    void Update()
    {
        if (gameOver || isPaused) return;

        matchTime -= Time.deltaTime;
        if (matchTime <= 0)
        {
            matchTime = 0;
            FinishByTime();
            return;
        }

        float regen = matchTime <= 60f ? 1f : 0.5f;
        energyProgress += Time.deltaTime * regen;

        while (energyProgress >= 1f && energy < MaxEnergy)
        {
            energy++;
            energyProgress -= 1f;
        }

        if (energy == MaxEnergy) energyProgress = 0;
        aiEnergyProgress += Time.deltaTime * regen;

        while (aiEnergyProgress >= 1f && aiEnergy < MaxEnergy)
        {
            aiEnergy++;
            aiEnergyProgress -= 1f;
        }

        if (aiEnergy == MaxEnergy) aiEnergyProgress = 0;

        UpdateSoldiers();
        UpdateStructures();
        UpdateStructureHealthBars();
        UpdateAI();

        if (Input.GetMouseButtonDown(0))
            HandleArenaClick();
    }

    void UpdateStructureHealthBars()
    {
        foreach (Structure structure in structures)
        {
            if (structure == null || structure.hpFill == null)
                continue;

            float hpRatio = structure.maxHp > 0
                ? Mathf.Clamp01((float)structure.hp / structure.maxHp)
                : 0f;

            Vector3 scale = structure.hpFill.localScale;
            scale.x = structure.hpBarWidth * hpRatio;
            structure.hpFill.localScale = scale;

            Vector3 position = structure.hpFill.localPosition;
            position.x = -(structure.hpBarWidth - scale.x) / 2f;
            structure.hpFill.localPosition = position;
        }
    }

    void HandleArenaClick()
    {
        if (Input.mousePosition.y <= 120f)
            return;

        Vector3 mouse = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 pos = new Vector2(mouse.x, mouse.y);

        if (energy < costs[selectedCard])
        {
            message = "Not enough energy!";
            return;
        }

        if (selectedCard == 6)
        {
            energy -= costs[6];
            CastSpell(pos, false);
            message = "Fireball cast!";
            CycleCard(selectedCard);
        }
        else if (selectedCard == 7)
        {
            energy -= costs[7];
            CastSpell(pos, true);
            message = "Healing cast!";
            CycleCard(selectedCard);
        }
        else
        {
            if (pos.y >= 0)
            {
                message = "Deploy troops on your side of the arena!";
                return;
            }

            float laneX = Mathf.Abs(pos.x - (-2.5f)) <
                          Mathf.Abs(pos.x - 2.5f) ? -2.5f : 2.5f;

            SpawnSoldier(selectedCard, 0,
                new Vector2(laneX, Mathf.Clamp(pos.y, -7f, -0.7f)));

            energy -= costs[selectedCard];
            message = cardNames[selectedCard] + " deployed!";
            CycleCard(selectedCard);
        }
    }

    GameObject GetSoldierPrefab(int type, int team)
    {
        if (team == 0)
        {
            switch (type)
            {
                case 0: return warriorBluePrefab;
                case 1: return archerBluePrefab;
                case 2: return golemBluePrefab;
                case 3: return dragonBluePrefab;
                case 4: return druidBluePrefab;
                case 5: return priestBluePrefab;
            }
        }
        else
        {
            switch (type)
            {
                case 0: return warriorRedPrefab;
                case 1: return archerRedPrefab;
                case 2: return golemRedPrefab;
                case 3: return dragonRedPrefab;
                case 4: return druidRedPrefab;
                case 5: return priestRedPrefab;
            }
        }

        return null;
    }

    void CreateHealthBar(GameObject soldier)
    {
        GameObject background = new GameObject("HP_Background");
        background.transform.SetParent(soldier.transform, false);
        background.transform.localPosition = new Vector3(0f, 0.8f, 0f);

        SpriteRenderer bg = background.AddComponent<SpriteRenderer>();
        bg.sprite = squareSprite;
        bg.color = Color.black;
        bg.sortingOrder = 100;

        background.transform.localScale = new Vector3(1.1f, 0.15f, 1f);

        GameObject fill = new GameObject("HP_Fill");
        fill.transform.SetParent(soldier.transform, false);
        fill.transform.localPosition = new Vector3(0f, 0.8f, 0f);

        SpriteRenderer fg = fill.AddComponent<SpriteRenderer>();
        fg.sprite = squareSprite;
        fg.color = Color.green;
        fg.sortingOrder = 101;

        fill.transform.localScale = new Vector3(1f, 0.1f, 1f);
    }

    void CreateStructureHealthBar(Structure structure)
    {
        if (structure == null || structure.obj == null)
            return;

        float width = structure.castle ? 2.2f : 1.2f;
        float yOffset = structure.castle ? 0.1f : 1.5f;

        GameObject background = new GameObject("Structure_HP_Background");
        background.transform.SetParent(structure.obj.transform, false);
        background.transform.localPosition = new Vector3(0f, yOffset, 0f);
        background.transform.localScale = new Vector3(width, 0.14f, 1f);

        SpriteRenderer backgroundRenderer =
            background.AddComponent<SpriteRenderer>();
        backgroundRenderer.sprite = squareSprite;
        backgroundRenderer.color = Color.black;
        backgroundRenderer.sortingOrder = 1000;

        GameObject fill = new GameObject("Structure_HP_Fill");
        fill.transform.SetParent(structure.obj.transform, false);
        fill.transform.localPosition = new Vector3(0f, yOffset, -0.01f);
        fill.transform.localScale = new Vector3(width, 0.1f, 1f);

        SpriteRenderer fillRenderer = fill.AddComponent<SpriteRenderer>();
        fillRenderer.sprite = squareSprite;
        fillRenderer.color = Color.green;
        fillRenderer.sortingOrder = 1001;

        structure.hpFill = fill.transform;
        structure.hpBarWidth = width;
    }

    void SetAttackAnimation(Soldier soldier, bool attacking)
    {
        if (soldier == null || soldier.obj == null)
            return;

        Animator animator = soldier.obj.GetComponentInChildren<Animator>();
        if (animator == null)
            return;

        int attackingHash = Animator.StringToHash("IsAttacking");
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == attackingHash &&
                parameter.type == AnimatorControllerParameterType.Bool)
            {
                animator.SetBool(attackingHash, attacking);
                return;
            }
        }
    }
    void SpawnSoldier(int type, int team, Vector2 pos)
    {
        string name;
        int hp, damage;
        float speed, range;
        bool flying = false, buildingsOnly = false;

        switch (type)
        {
            case 0: 
                name = "Warrior";
                hp = 260;
                damage = 35;
                speed = 1.5f;
                range = 0.65f;
                break;

            case 1: 
                name = "Archer";
                hp = 150;
                damage = 25;
                speed = 1.25f;
                range = 2.5f;
                break;

            case 2: 
                name = "Golem";
                hp = 650;
                damage = 70;
                speed = 0.7f;
                range = 0.8f;
                break;

            case 3: 
                name = "Dragon";
                hp = 110;
                damage = 30;
                speed = 1.8f;
                range = 1.8f;
                flying = true;
                break;

            case 4: 
                name = "Druid";
                hp = 180;
                damage = 22;
                speed = 1.1f;
                range = 2.2f;
                break;

            case 5: 
                name = "Priest";
                hp = 160;
                damage = 15;
                speed = 1.15f;
                range = 2.2f;
                break;

            default:
                return;
        }
        Color color = team == 0
            ? new Color(0.25f, 0.8f, 1f)
            : new Color(1f, 0.45f, 0.35f);

        float scale = type == 2 ? 0.8f : 0.48f;

        GameObject prefab = GetSoldierPrefab(type, team);
        GameObject obj;

        if (prefab != null)
        {
            obj = Instantiate(
                prefab,
                new Vector3(pos.x, pos.y, 0f),
                Quaternion.identity
            );
        }
        else
        {
            obj = MakeShape(name, pos,
                new Vector2(scale, scale), color, true, 5);
        }

        if (prefab == null)
        {
            MakeShape("UnitMark", pos, new Vector2(0.13f, 0.13f),
                Color.white, true, 6).transform.SetParent(obj.transform);
        }

        CreateHealthBar(obj);
        UpdateCharacterSorting(obj);

        soldiers.Add(new Soldier
        {
            obj = obj,
            team = team,
            type = name,
            hp = hp,
            maxHp = hp,
            damage = damage,
            speed = speed,
            range = range,
            flying = flying,
            buildingsOnly = buildingsOnly,
            cooldown = Random.Range(0.1f, 0.5f)
        });
    }

    void ShowHealingEffect(Vector2 position)
    {
        if (healingHeartSprite == null)
            return;

        GameObject heart = new GameObject("Healing Heart");

        heart.transform.position = new Vector3(
            position.x,
            position.y + 0.7f,
            0f
        );

        SpriteRenderer sr = heart.AddComponent<SpriteRenderer>();
        sr.sprite = healingHeartSprite;
        sr.sortingOrder = 500;

        heart.transform.localScale = new Vector3(0.8f, 0.8f, 1f);

        Destroy(heart, 0.7f);
    }
    bool TryHealAlly(Soldier priest)
    {
        if (priest.type != "Priest")
            return false;

        Soldier allyToHeal = null;
        float bestDistance = 2.5f;

        foreach (Soldier ally in soldiers)
        {
            if (ally == priest) continue;
            if (ally.team != priest.team) continue;
            if (ally.obj == null) continue;
            if (ally.hp <= 0 || ally.hp >= ally.maxHp) continue;

            float distance = Vector2.Distance(
                priest.obj.transform.position,
                ally.obj.transform.position
            );

            if (distance < bestDistance)
            {
                bestDistance = distance;
                allyToHeal = ally;
            }
        }

        if (allyToHeal == null)
            return false;

        if (priest.cooldown <= 0f)
        {
            allyToHeal.hp = Mathf.Min(
     allyToHeal.maxHp,
     allyToHeal.hp + 45
 );

            ShowHealingEffect(allyToHeal.obj.transform.position);

            priest.cooldown = 1.5f;


        }

        return true;
    }

    void UpdateHealthBar(Soldier s)
    {
        if (s.obj == null) return;

        Transform fill = s.obj.transform.Find("HP_Fill");
        if (fill == null) return;

        float healthPercent = Mathf.Clamp01((float)s.hp / s.maxHp);

        fill.localScale = new Vector3(healthPercent, 0.1f, 1f);

        SpriteRenderer sr = fill.GetComponent<SpriteRenderer>();

        if (healthPercent > 0.5f)
            sr.color = Color.green;
        else if (healthPercent > 0.25f)
            sr.color = Color.yellow;
        else
            sr.color = Color.red;
    }

    void UpdateCharacterSorting(GameObject character)
    {
        SortingGroup sortingGroup = character.GetComponent<SortingGroup>();

        if (sortingGroup == null)
            sortingGroup = character.AddComponent<SortingGroup>();

        sortingGroup.sortingOrder =
            100 + Mathf.RoundToInt(-character.transform.position.y * 10f);
    }
    void UpdateSoldiers()
    {
        for (int i = soldiers.Count - 1; i >= 0; i--)
        {
            Soldier s = soldiers[i];

            if (s.obj == null)
            {
                soldiers.RemoveAt(i);
                continue;
            }

            s.cooldown -= Time.deltaTime;

            UpdateHealthBar(s);
            UpdateCharacterSorting(s.obj);
            s.attackAnimationTimer = Mathf.Max(0f, s.attackAnimationTimer - Time.deltaTime);
            SetAttackAnimation(s, s.attackAnimationTimer > 0f);

            if (TryHealAlly(s))
                continue;

            Soldier targetUnit = null;
            float bestDist = 2.5f;

            if (!s.buildingsOnly)
            {
                foreach (Soldier other in soldiers)
                {
                    if (other.team == s.team || other.obj == null) continue;
                    if (other.flying && s.type == "Warrior") continue;
                    if (other.flying && s.type == "Golem") continue;

                    float forwardDirection = s.team == 0 ? 1f : -1f;
                    float forwardDistance =
                        (other.obj.transform.position.y - s.obj.transform.position.y)
                        * forwardDirection;

                    float d = Vector2.Distance(
                        s.obj.transform.position, other.obj.transform.position);

                    if (forwardDistance < -0.1f)
                        continue;

                    if (d < bestDist)
                    {
                        bestDist = d;
                        targetUnit = other;
                    }
                }
            }

            Structure targetStructure = null;

            if (targetUnit == null)
            {
                float structureDist = float.MaxValue;

                foreach (Structure st in structures)
                {
                    if (st.team == s.team || st.hp <= 0 || st.obj == null)
                        continue;

                    float d = Vector2.Distance(
                        s.obj.transform.position, st.obj.transform.position);

                    if (d < structureDist)
                    {
                        structureDist = d;
                        targetStructure = st;
                    }
                }
            }

            if (targetUnit != null)
            {
                Vector2 targetPos = targetUnit.obj.transform.position;
                float d = Vector2.Distance(s.obj.transform.position, targetPos);

                if (d <= s.range)
                {
                    if (s.type == "Golem")
                        SetAttackAnimation(s, true);
                    if (s.cooldown <= 0)
                    {
                        if (s.type == "Archer")
                        {
                            StartCoroutine(AnimateArrow(
                                s.obj.transform.position,
                                targetPos
                            ));
                        }
                        else if (s.type == "Dragon")
                        {
                            StartCoroutine(AnimateDragonFireball(
                                s.obj.transform.position,
                                targetPos
                            ));
                        }

                        targetUnit.hp -= s.damage;
                        PlayAttackSound(s);
                        s.cooldown = 0.8f;
                        if (s.type != "Golem")
                            s.attackAnimationTimer = 0.4f;
                    }
                }
                else
                {
                    MoveSoldier(s, targetPos);
                }
            }
            else if (targetStructure != null)
            {
                Vector2 targetPos = targetStructure.obj.transform.position;
                if (targetStructure.castle)
                    targetPos += Vector2.down * 0.7f;
                float d = Vector2.Distance(s.obj.transform.position, targetPos);

                if (d <= s.range + 0.3f)
                {
                    if (s.type == "Golem")
                        SetAttackAnimation(s, true);
                    if (s.cooldown <= 0)
                    {
                        if (s.type == "Archer")
                        {
                            StartCoroutine(AnimateArrow(
                                s.obj.transform.position,
                                targetPos
                            ));
                        }
                        else if (s.type == "Dragon")
                        {
                            StartCoroutine(AnimateDragonFireball(
                                s.obj.transform.position,
                                targetPos
                            ));
                        }

                        targetStructure.hp -= s.damage;
                        PlayAttackSound(s);
                        s.cooldown = 0.8f;
                        if (s.type != "Golem")
                            s.attackAnimationTimer = 0.4f;
                        if (targetStructure.hp <= 0)
                            DestroyStructure(targetStructure);
                    }
                }
                else
                {
                    MoveSoldier(s, targetPos);
                }
            }

            if (s.hp <= 0)
            {
                Destroy(s.obj);
                soldiers.RemoveAt(i);
            }
        }
    }

    void MoveSoldier(Soldier s, Vector2 target)
    {
        Vector2 current = s.obj.transform.position;

        if (s.flying || leftBridge == null || rightBridge == null)
        {
            MoveTowards(s.obj, target, s.speed);
            return;
        }

        if (s.crossingBridge)
        {
            MoveTowards(s.obj, s.bridgeExit, s.speed);

            if (Vector2.Distance(s.obj.transform.position,
                                 s.bridgeExit) < 0.05f)
            {
                s.crossingBridge = false;
            }

            return;
        }

        bool currentOnBlueSide = current.y < 0f;
        bool targetOnBlueSide = target.y < 0f;
        bool oppositeBanks = currentOnBlueSide != targetOnBlueSide;

        if (oppositeBanks)
        {
            Vector2 left = leftBridge.position;
            Vector2 right = rightBridge.position;

            Vector2 bridge = Mathf.Abs(current.x - left.x) <
                             Mathf.Abs(current.x - right.x)
                             ? left : right;

            float entryY = current.y < 0f ? -1.0f : 1.0f;
            float exitY = -entryY;

            Vector2 entry = new Vector2(bridge.x, entryY);

            if (Vector2.Distance(current, entry) > 0.05f)
            {
                MoveTowards(s.obj, entry, s.speed);
            }
            else
            {
                s.crossingBridge = true;
                s.bridgeExit = new Vector2(bridge.x, exitY);
            }

            return;
        }

        MoveTowards(s.obj, target, s.speed);
    }
    void MoveTowards(GameObject obj, Vector2 target, float speed)
    {
        obj.transform.position = Vector2.MoveTowards(
            obj.transform.position, target, speed * Time.deltaTime);
    }

    void ResolveUnitOverlaps()
    {
        for (int i = 0; i < soldiers.Count; i++)
        {
            Soldier first = soldiers[i];

            if (first.obj == null)
                continue;

            for (int j = i + 1; j < soldiers.Count; j++)
            {
                Soldier second = soldiers[j];

                if (second.obj == null)
                    continue;

                Vector2 firstPos = first.obj.transform.position;
                Vector2 secondPos = second.obj.transform.position;

                float firstRadius = first.type == "Golem" ? 0.38f : 0.24f;
                float secondRadius = second.type == "Golem" ? 0.38f : 0.24f;
                float minimumDistance = firstRadius + secondRadius;

                float yDistance = Mathf.Abs(firstPos.y - secondPos.y);

                if (yDistance >= minimumDistance)
                    continue;

                float allowedXDistance = Mathf.Sqrt(
                    minimumDistance * minimumDistance - yDistance * yDistance
                );

                float currentXDistance = Mathf.Abs(firstPos.x - secondPos.x);

                if (currentXDistance >= allowedXDistance)
                    continue;

                float direction = firstPos.x >= secondPos.x ? 1f : -1f;

                if (Mathf.Abs(firstPos.x - secondPos.x) < 0.001f)
                    direction = i % 2 == 0 ? 1f : -1f;

                float pushDistance =
                    (allowedXDistance - currentXDistance) * 0.5f;

                firstPos.x += direction * pushDistance;
                secondPos.x -= direction * pushDistance;

                first.obj.transform.position = firstPos;
                second.obj.transform.position = secondPos;

                UpdateCharacterSorting(first.obj);
                UpdateCharacterSorting(second.obj);
            }
        }
    }
    void UpdateStructures()
    {
        foreach (Structure st in structures)
        {
            if (st.hp <= 0 || st.obj == null) continue;

            st.cooldown -= Time.deltaTime;
            Soldier target = null;
            float bestDist = st.range;

            foreach (Soldier s in soldiers)
            {
                if (s.team == st.team || s.obj == null) continue;

                float d = Vector2.Distance(
                    st.obj.transform.position, s.obj.transform.position);

                if (d < bestDist)
                {
                    bestDist = d;
                    target = s;
                }
            }

            if (target != null && st.cooldown <= 0)
            {
                StartCoroutine(AnimateDragonFireball(
                    st.obj.transform.position,
                    target.obj.transform.position,
                    0.8f,
                    180f
                ));

                target.hp -= 30;
                PlayTowerAttackSound();
                st.cooldown = 0.7f;
            }
        }
    }

    void ShowStructureExplosion(Vector3 position)
    {
        if (structureExplosionController == null)
        {
            Debug.LogWarning("Assign the Structure Explosion Controller in GameManager.");
            return;
        }

        GameObject explosion = new GameObject("Structure Explosion");
        explosion.transform.position = position;
        explosion.transform.localScale = new Vector3(3f, 3f, 1f);

        SpriteRenderer renderer = explosion.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = 100;

        Animator animator = explosion.AddComponent<Animator>();
        animator.runtimeAnimatorController = structureExplosionController;
        animator.Play("Вибухи", 0, 0f);

        Destroy(explosion, 2f);
    }
    void DestroyStructure(Structure st)
    {
        if (st.hp <= 0 && st.obj == null) return;

        st.hp = 0;

        if (st.obj != null)
        {
            if (towerDestroyedSound != null &&
                gameAudioSource != null)
            {
                gameAudioSource.PlayOneShot(towerDestroyedSound, attackVolume);
            }

            ShowStructureExplosion(st.obj.transform.position);
            st.obj.SetActive(false);
        }

        if (st.castle)
            EndGame(st.team == 1 ? "VICTORY!" : "DEFEAT!");
    }

    void CastSpell(Vector2 pos, bool heal, int casterTeam = 0)
    {
        if (heal)
        {
            StartCoroutine(PlayHealingAnimation(pos));
        }
        else
        {
            StartCoroutine(PlayFireballAnimation(pos));
        }

        int enemyTeam = casterTeam == 0 ? 1 : 0;

        foreach (Soldier s in soldiers)
        {
            if (s.obj == null) continue;

            float d = Vector2.Distance(pos, s.obj.transform.position);
            if (d > 1.1f) continue;

            if (heal && s.team == casterTeam)
                s.hp = Mathf.Min(s.maxHp, s.hp + 100);
            else if (!heal && s.team == enemyTeam)
                s.hp -= 150;
        }

        if (!heal)
        {
            foreach (Structure st in structures)
            {
                if (st.team == enemyTeam && st.hp > 0 && st.obj != null &&
                    Vector2.Distance(pos, st.obj.transform.position) < 1.1f)
                {
                    st.hp -= 150;
                    if (st.hp <= 0) DestroyStructure(st);
                }
            }
        }
    }

    IEnumerator AnimateArrow(Vector2 start, Vector2 end)
    {
        if (arrowSprite == null)
            yield break;

        GameObject arrow = new GameObject("Arrow Projectile");
        SpriteRenderer renderer = arrow.AddComponent<SpriteRenderer>();
        renderer.sprite = arrowSprite;
        renderer.sortingOrder = 60;
        arrow.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

        Vector2 direction = end - start;
        arrow.transform.rotation = Quaternion.Euler(
            0f,
            0f,
            Vector2.SignedAngle(Vector2.up, direction)
        );

        float duration = 0.18f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            arrow.transform.position = Vector2.Lerp(start, end, progress);
            yield return null;
        }

        Destroy(arrow);
    }
    void UpdateAI()
    {
        aiTimer -= Time.deltaTime;
        if (aiTimer > 0) return;

        aiTimer = Random.Range(2f, 4f);

        List<int> affordable = new List<int>();
        foreach (int cardId in aiHand)
        {
            if (aiEnergy >= costs[cardId])
                affordable.Add(cardId);
        }

        if (affordable.Count == 0)
            return;

        int chosenCard = affordable[Random.Range(0, affordable.Count)];

        if (chosenCard == 6)
        {
            Soldier target = null;
            foreach (Soldier s in soldiers)
            {
                if (s.team == 0 && s.obj != null)
                {
                    target = s;
                    break;
                }
            }

            if (target != null)
            {
                aiEnergy -= costs[6];
                CastSpell(target.obj.transform.position, false, 1);
                CycleAICard(6);
            }
            return;
        }

        if (chosenCard == 7)
        {
            Soldier allyToHeal = null;
            foreach (Soldier s in soldiers)
            {
                if (s.team == 1 && s.obj != null && s.hp < s.maxHp)
                {
                    allyToHeal = s;
                    break;
                }
            }

            if (allyToHeal != null)
            {
                aiEnergy -= costs[7];
                CastSpell(allyToHeal.obj.transform.position, true, 1);
                CycleAICard(7);
            }
            return;
        }

        float lane = Random.value < 0.5f ? -2.5f : 2.5f;
        SpawnSoldier(chosenCard, 1, new Vector2(lane, 3f));
        aiEnergy -= costs[chosenCard];
        CycleAICard(chosenCard);
    }

    void FinishByTime()
    {
        int playerTowers = 0, enemyTowers = 0;
        int playerHP = 0, enemyHP = 0;

        foreach (Structure st in structures)
        {
            if (st.team == 0)
            {
                playerHP += Mathf.Max(0, st.hp);
                if (!st.castle && st.hp > 0) playerTowers++;
            }
            else
            {
                enemyHP += Mathf.Max(0, st.hp);
                if (!st.castle && st.hp > 0) enemyTowers++;
            }
        }

        if (playerTowers > enemyTowers ||
            (playerTowers == enemyTowers && playerHP > enemyHP))
            EndGame("VICTORY!");
        else if (playerTowers < enemyTowers || playerHP < enemyHP)
            EndGame("DEFEAT!");
        else
            EndGame("DRAW!");
    }

    void EndGame(string text)
    {
        gameOver = true;
        result = text;

        if (gameAudioSource == null)
            return;

        if (text == "VICTORY!" && victorySound != null)
            gameAudioSource.PlayOneShot(victorySound, attackVolume);
        else if (text == "DEFEAT!" && defeatSound != null)
            gameAudioSource.PlayOneShot(defeatSound, attackVolume);
    }

    IEnumerator AnimateDragonFireball(
    Vector2 start,
    Vector2 end,
    float projectileScale = 0.65f,
    float rotationOffset = 0f)
    {
        if (fireballFrames == null || fireballFrames.Length == 0)
            yield break;

        GameObject projectile = new GameObject("Dragon Fireball");
        SpriteRenderer renderer = projectile.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = 60;
        projectile.transform.localScale =
        new Vector3(projectileScale, projectileScale, 1f);

        Vector2 direction = end - start;
        projectile.transform.rotation = Quaternion.Euler(
            0f,
            0f,
            Vector2.SignedAngle(Vector2.up, direction) + rotationOffset
        );

        float duration = Mathf.Clamp(
            Vector2.Distance(start, end) / 7f,
            0.15f,
            0.4f
        );

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);

            projectile.transform.position = Vector2.Lerp(start, end, progress);

            int frameIndex =
                Mathf.FloorToInt(elapsed * 18f) % fireballFrames.Length;

            renderer.sprite = fireballFrames[frameIndex];

            yield return null;
        }

        Destroy(projectile);
    }
    IEnumerator PlayFireballAnimation(Vector2 position)
    {
        if (fireballFrames == null || fireballFrames.Length == 0)
            yield break;

        GameObject effect = new GameObject("Fireball Animation");
        effect.transform.position = new Vector3(position.x, position.y, 0f);
        effect.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

        SpriteRenderer renderer = effect.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = 500;

        foreach (Sprite frame in fireballFrames)
        {
            if (frame == null)
                continue;

            renderer.sprite = frame;
            yield return new WaitForSeconds(0.07f);
        }

        Destroy(effect);
    }

    IEnumerator PlayHealingAnimation(Vector2 position)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 offset = new Vector2(
                Random.Range(-0.8f, 0.8f),
                Random.Range(0f, 1.2f)
            );

            ShowHealingEffect(position + offset);
            yield return new WaitForSeconds(0.25f);
        }
    }
    void OnGUI()
    {
        if (!gameOver && !isPaused)
        {
            if (DrawSpriteButton(
                new Rect(Screen.width - 170, 10, 220, 100),
                pauseButtonSprite, "pause"))
            {
                isPaused = true;
                Time.timeScale = 0f;
                if (battleMusicSource != null)
                    battleMusicSource.Pause();
            }
        }

        if (isPaused)
        {
            GUI.Box(new Rect(
                Screen.width / 2 - 220,
                Screen.height / 2 - 170,
                440,
                340), "");

            GUIStyle pauseTitle = new GUIStyle(GUI.skin.label);
            pauseTitle.fontSize = 28;
            pauseTitle.alignment = TextAnchor.MiddleCenter;
            pauseTitle.normal.textColor = Color.white;


            float buttonX = Screen.width / 2 - 200;
            float pauseButtonWidth = 400;
            float pauseButtonHeight = 150;
            float firstButtonY = Screen.height / 2 - 160;
            float gap = 100;

            if (DrawSpriteButton(
                new Rect(buttonX, firstButtonY, pauseButtonWidth, pauseButtonHeight),
                continueButtonSprite, "continue"))
            {
                isPaused = false;
                Time.timeScale = 1f;
                if (battleMusicSource != null)
                    battleMusicSource.UnPause();
            }

            if (DrawSpriteButton(
                new Rect(buttonX, firstButtonY + gap, pauseButtonWidth, pauseButtonHeight),
                restartButtonSprite, "restart"))
            {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager
                        .GetActiveScene().buildIndex);
            }

            if (DrawSpriteButton(
                new Rect(buttonX, firstButtonY + gap * 2, pauseButtonWidth, pauseButtonHeight),
                exitToMenuButtonSprite, "exit"))
            {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            }

            return;
        }
        GUIStyle label = new GUIStyle(GUI.skin.label);
        label.fontSize = 18;
        label.normal.textColor = Color.white;

        GUI.Box(new Rect(10, 10, 250, 95), "");
        GUI.Label(new Rect(20, 15, 230, 28),
            "Time: " + Mathf.CeilToInt(matchTime) + "s", label);
        GUI.Label(new Rect(20, 43, 230, 28),
            "Energy: " + energy + " / " + MaxEnergy, label);
        GUI.Label(new Rect(20, 70, 230, 28),
            "Card: " + cardNames[selectedCard], label);

        int playerHP = 0, enemyHP = 0;
        foreach (Structure st in structures)
        {
            if (st.team == 0) playerHP += Mathf.Max(0, st.hp);
            else enemyHP += Mathf.Max(0, st.hp);
        }

        GUI.Label(new Rect(10, 110, 300, 25),
            "Your structures HP: " + playerHP, label);
        GUI.Label(new Rect(10, 135, 300, 25),
            "Enemy structures HP: " + enemyHP, label);

        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 13;

        GUIStyle costBadgeStyle = new GUIStyle(GUI.skin.box);
        costBadgeStyle.fontSize = 16;
        costBadgeStyle.fontStyle = FontStyle.Bold;
        costBadgeStyle.alignment = TextAnchor.MiddleCenter;
        costBadgeStyle.normal.textColor = Color.white;

        float buttonWidth = 105;
        float buttonHeight = 105;
        float buttonY = Screen.height - buttonHeight - 8;

        float spacing = 5f;
        float totalWidth = hand.Count * buttonWidth + (hand.Count - 1) * spacing;
        float startX = (Screen.width - totalWidth) / 2f;

        for (int slot = 0; slot < hand.Count; slot++)
        {
            int cardId = hand[slot];
            float x = startX + slot * (buttonWidth + spacing);
            Rect buttonRect = new Rect(x, buttonY, buttonWidth, buttonHeight);
            PlayButtonHoverSound(buttonRect, "card_" + slot);

            if (characterCardSprites != null &&
                cardId < characterCardSprites.Length && characterCardSprites[cardId] != null)
            {
                if (GUI.Button(buttonRect, GUIContent.none, buttonStyle))
                    selectedCard = cardId;

                Rect imageRect = new Rect(x + 10, buttonY + 2, 85, 85);
                GUI.DrawTexture(imageRect, characterCardSprites[cardId].texture,
                    ScaleMode.ScaleToFit, true);

                if (selectedCard == cardId)
                {
                    GUI.color = Color.yellow;
                    GUI.Box(buttonRect, GUIContent.none);
                    GUI.color = Color.white;
                }

                GUI.Box(
                    new Rect(x + 78, buttonY + 3, 22, 22),
                    costs[cardId].ToString(),
                    costBadgeStyle
                );
            }
            else if (GUI.Button(buttonRect,
                (slot + 1) + ". " + cardNames[cardId] + "\nCost: " + costs[cardId], buttonStyle))
            {
                selectedCard = cardId;
            }
        }

        if (cardQueue.Count > 0)
        {
            int nextId = cardQueue.Peek();
            float nextX = startX + totalWidth + 20f;
            float nextSize = 65f;
            float nextY = buttonY + (buttonHeight - nextSize);

            GUI.Label(new Rect(nextX, nextY - 22, 80, 20), "Next:", label);

            Rect nextRect = new Rect(nextX, nextY, nextSize, nextSize);
            GUI.Box(nextRect, GUIContent.none);

            if (characterCardSprites != null &&
                nextId < characterCardSprites.Length && characterCardSprites[nextId] != null)
            {
                GUI.DrawTexture(new Rect(nextX + 5, nextY + 5, nextSize - 10, nextSize - 10),
                    characterCardSprites[nextId].texture, ScaleMode.ScaleToFit, true);
            }
            else
            {
                GUI.Label(nextRect, cardNames[nextId], buttonStyle);
            }
        }


        if (gameOver)
        {
            GUI.Box(new Rect(Screen.width / 2 - 150,
                Screen.height / 2 - 65, 300, 130), "");

            GUIStyle resultStyle = new GUIStyle(GUI.skin.label);
            resultStyle.alignment = TextAnchor.MiddleCenter;
            resultStyle.fontSize = 30;
            resultStyle.normal.textColor = Color.white;

            Sprite resultImage = null;
            Vector2 resultOffset = Vector2.zero;
            Vector2 resultSize = new Vector2(280f, 45f);

            if (result == "VICTORY!")
            {
                resultImage = victoryImage;
                resultOffset = victoryImageOffset;
                resultSize = victoryImageSize;
            }
            else if (result == "DEFEAT!")
            {
                resultImage = defeatImage;
                resultOffset = defeatImageOffset;
                resultSize = defeatImageSize;
            }
            else if (result == "DRAW!")
            {
                resultImage = drawImage;
                resultOffset = drawImageOffset;
                resultSize = drawImageSize;
            }

            if (resultImage != null)
            {
                Rect resultRect = new Rect(
                    Screen.width / 2f + resultOffset.x - resultSize.x / 2f,
                    Screen.height / 2f + resultOffset.y - resultSize.y / 2f,
                    resultSize.x,
                    resultSize.y
                );

                GUI.DrawTexture(
                    resultRect,
                    resultImage.texture,
                    ScaleMode.ScaleToFit,
                    true
                );
            }

            if (DrawSpriteButton(
            new Rect(Screen.width / 2 - 140, Screen.height / 2 + (-10), 280, 80),
            resultRestartButtonSprite,
            "result_restart"))
                {
                    Time.timeScale = 1f;

                    UnityEngine.SceneManagement.SceneManager.LoadScene(
                        UnityEngine.SceneManagement.SceneManager
                            .GetActiveScene().buildIndex);
                }
        }
    }

    bool DrawSpriteButton(Rect rect, Sprite sprite, string buttonId)
    {
        if (sprite == null)
            return false;

        if (!pauseButtonScales.ContainsKey(buttonId))
            pauseButtonScales[buttonId] = 1f;

        bool hovered = rect.Contains(Event.current.mousePosition);
        bool wasHovered =
        buttonWasHovered.ContainsKey(buttonId) &&
        buttonWasHovered[buttonId];

        if (hovered && !wasHovered &&
            buttonHoverSound != null && gameAudioSource != null)
        {
            gameAudioSource.PlayOneShot(buttonHoverSound, attackVolume);
        }

        buttonWasHovered[buttonId] = hovered;
        float targetScale = hovered ? 1.15f : 1f;

        pauseButtonScales[buttonId] = Mathf.MoveTowards(
            pauseButtonScales[buttonId],
            targetScale,
            Time.unscaledDeltaTime * 4f
        );

        float scale = pauseButtonScales[buttonId];

        Rect imageRect = new Rect(
            rect.x - (rect.width * (scale - 1f) / 2f),
            rect.y - (rect.height * (scale - 1f) / 2f),
            rect.width * scale,
            rect.height * scale
        );

        bool clicked = GUI.Button(imageRect, GUIContent.none, GUIStyle.none);
        GUI.DrawTexture(imageRect, sprite.texture, ScaleMode.ScaleToFit, true);

        return clicked;
    }

    void PlayAttackSound(Soldier attacker)
    {
        if (attacker == null || gameAudioSource == null)
            return;

        AudioClip sound = null;

        switch (attacker.type)
        {
            case "Warrior":
                sound = warriorAttackSound;
                break;
            case "Archer":
                sound = archerAttackSound;
                break;
            case "Golem":
                sound = golemAttackSound;
                break;
            case "Dragon":
                sound = dragonAttackSound;
                break;
            case "Druid":
                sound = druidAttackSound;
                break;
            case "Priest":
                sound = priestAttackSound;
                break;
        }

        if (sound != null)
            gameAudioSource.PlayOneShot(sound, attackVolume);
    }

    void PlayTowerAttackSound()
    {
        if (towerAttackSound != null && gameAudioSource != null)
            gameAudioSource.PlayOneShot(towerAttackSound, attackVolume);
    }

    void PlayButtonHoverSound(Rect rect, string buttonId)
    {
        bool hovered = rect.Contains(Event.current.mousePosition);

        bool wasHovered =
            buttonWasHovered.ContainsKey(buttonId) &&
            buttonWasHovered[buttonId];

        if (hovered && !wasHovered &&
            buttonHoverSound != null && gameAudioSource != null)
        {
            gameAudioSource.PlayOneShot(buttonHoverSound, attackVolume);
        }

        buttonWasHovered[buttonId] = hovered;
    }
}
