using TMPro;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>Creates the fully wired single-scene game. Campaign assets remain editable in the Inspector.</summary>
[DefaultExecutionOrder(-1000)]
public class NamiBootstrap : MonoBehaviour
{
    public DaySchedule[] schedules;
    public Font pixelFont;
    public TMP_FontAsset pixelTMPFont;
    public Sprite officePreview;
    public Sprite officeEvening;
    public Sprite riverHealthy;
    public Sprite riverDrying;
    public Sprite riverDrought;
    public Sprite namiIdle;
    public Sprite bossPortrait;
    public Sprite waterIcon;
    public Sprite happinessIcon;
    public Sprite socialIcon;
    public Sprite logo;
    public Sprite languageEnglish;
    public Sprite languageIndonesian;
    public Sprite[] namiWalkDown;
    public Sprite[] namiWalkLeft;
    public Sprite[] namiWalkRight;
    public Sprite[] namiWalkUp;
    public Sprite npcBlondeSit;
    public Sprite npcPinkSit;
    public Sprite[] npcBlondeWalkDown, npcBlondeWalkLeft, npcBlondeWalkRight, npcBlondeWalkUp;
    public Sprite[] npcPinkWalkDown, npcPinkWalkLeft, npcPinkWalkRight, npcPinkWalkUp;
    public GameManager Game { get; private set; }
    public PlayerMovement Player { get; private set; }
    public MachineController Spring { get; private set; }
    public MachineController Tidal { get; private set; }
    private Vector3 playerStart;
    private Camera worldCamera;
    private int cameraWidth, cameraHeight;

    private void Awake()
    {
#if UNITY_EDITOR
        LoadEditorArtwork();
#endif
        var systems = new GameObject("Systems");
        systems.SetActive(false);
        Game = systems.AddComponent<GameManager>();
        Game.resources = systems.AddComponent<ResourceManager>();
        Game.days = systems.AddComponent<DayManager>();
        Game.spawner = systems.AddComponent<CustomerSpawner>();
        Game.prompts = systems.AddComponent<PromptManager>();
        Game.endings = systems.AddComponent<EndingManager>();
        Game.saves = systems.AddComponent<SaveManager>();
        Game.environment = systems.AddComponent<EnvironmentManager>();
        Game.ui = systems.AddComponent<UIManager>();

        Game.resources.startingWater = 100;
        Game.resources.startingHappiness = 80;
        Game.resources.startingSocial = 60;
        if (schedules != null && schedules.Length == 7)
        {
            Game.days.maxDays = 7;
            Game.days.schedules = schedules;
            Game.days.fallbackPrompts = schedules[0].prompts;
            NamiCampaign.ApplyNarrative(Game.days);
        }
        else NamiCampaign.Configure(Game.days);
        Game.shiftDurationSeconds = 90f;
        Game.spawner.game = Game;
        Game.spawner.maxConcurrentCustomers = 2;
        Game.spawner.intervalBetweenCustomers = 2f;
        Game.prompts.game = Game;
        Game.prompts.resources = Game.resources;
        Game.prompts.ui = Game.ui;
        Game.environment.resources = Game.resources;

        var worldRoot = new GameObject("NAMI Facility");
        worldRoot.SetActive(false);
        var playerObject = new GameObject("Player");
        playerObject.transform.SetParent(worldRoot.transform, false);
        Player = playerObject.AddComponent<PlayerMovement>();
        Player.game = Game;
        Player.speed = 3.5f;
        var rb = playerObject.GetComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var interaction = playerObject.AddComponent<PlayerInteraction>();
        interaction.game = Game;
        interaction.prompts = Game.prompts;
        interaction.ui = Game.ui;
        interaction.interactRadius = 1.15f;
        Spring = CreateMachine(worldRoot.transform, MachineType.Spring, 8, 1.5f, 65);
        Tidal = CreateMachine(worldRoot.transform, MachineType.Tidal, 14, 1.5f, 95);

        NamiWorld.ConfigureArtwork(pixelFont, pixelTMPFont, officePreview, officeEvening,
            namiIdle, namiWalkDown, namiWalkLeft, namiWalkRight, namiWalkUp,
            npcBlondeSit,
            new[] { npcBlondeWalkDown, npcBlondeWalkLeft, npcBlondeWalkRight, npcBlondeWalkUp },
            npcPinkSit,
            new[] { npcPinkWalkDown, npcPinkWalkLeft, npcPinkWalkRight, npcPinkWalkUp }, bossPortrait);
        Game.ui.ConfigureArtwork(pixelFont, pixelTMPFont, officePreview, riverHealthy, riverDrying, riverDrought,
            waterIcon, happinessIcon, socialIcon, logo, languageEnglish, languageIndonesian);
        NamiWorld world = NamiWorld.Build(worldRoot.transform, Player, Game.spawner, Spring, Tidal);
        playerStart = Player.transform.position;
        Game.prompts.player = Player.transform;
        Game.prompts.dispatchPoint = world.DispatchPoint;
        Game.prompts.deliveryRadius = 1.3f;
        Game.environment.environmentRenderer = world.Environment;
        Game.environment.healthySprite = world.DaySprite;
        Game.environment.drySprite = world.EveningSprite;
        Game.environment.droughtSprite = world.EveningSprite;

        Camera camera = Camera.main;
        if (camera == null)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }
        camera.transform.position = new Vector3(0, 0, -10);
        camera.orthographic = true;
        camera.orthographicSize = 4.5f;
        // Align the widened room viewport between the conveyor and river panels.
        camera.rect = new Rect(.134375f, 0f, .534375f, 1f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(24, 22, 27, 255);
        camera.allowHDR = false;
        worldCamera = camera;
        FitWorldCamera();
        Game.ui.Build(Game);
        Game.PhaseChanged += HandlePhase;
        systems.SetActive(true);
        worldRoot.SetActive(true);
        world.SetLanguage(Game.ui.UseIndonesian);
    }

#if UNITY_EDITOR
    public void LoadEditorArtwork()
    {
        pixelFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Font/PixelifySans-VariableFont_wght.ttf");
        pixelTMPFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/PixelifySans-VariableFont_wght SDF.asset");
        officePreview = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Environment/Office/bg_office_day.png", 32f, new Vector2(.5f, .5f));
        officeEvening = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Environment/Office/bg_office_evening.png", 32f, new Vector2(.5f, .5f));
        riverHealthy = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Environment/River/env_river_01_healthy.png", 32f, new Vector2(.5f, .5f));
        riverDrying = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Environment/River/env_river_02_drying.png", 32f, new Vector2(.5f, .5f));
        riverDrought = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Environment/River/env_river_03_drought.png", 32f, new Vector2(.5f, .5f));
        waterIcon = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/UI/Icons/icon_stat_water.png", 100f, new Vector2(.5f, .5f));
        happinessIcon = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/UI/Icons/icon_stat_happiness_smile.png", 100f, new Vector2(.5f, .5f));
        socialIcon = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/UI/Icons/icon_stat_social_1.png", 100f, new Vector2(.5f, .5f));
        logo = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/UI/Logo/ui_logo_nami_api.png", 100f, new Vector2(.5f, .5f));
        languageEnglish = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/UI/Toggles/ui_language_switch_en_selected.png", 100f, new Vector2(.5f, .5f));
        languageIndonesian = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/UI/Toggles/ui_language_switch_id_selected.png", 100f, new Vector2(.5f, .5f));
        namiIdle = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Characters/Nami/nami_idle_down_00.png", 224f, new Vector2(.5f, .28f));
        bossPortrait = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Characters/Boss User/Boss_User_Sprite.png", 224f, new Vector2(.5f, .28f));
        namiWalkDown = LoadNamiFrames("down");
        namiWalkLeft = LoadNamiFrames("left");
        namiWalkRight = LoadNamiFrames("right");
        namiWalkUp = LoadNamiFrames("up");
        npcBlondeSit = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Characters/NPC_Blonde/npc_blonde_sit_down.png", 224f, new Vector2(.5f, .28f));
        npcPinkSit = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Characters/NPC_PinkShortHair/npc_pinkshorthair_sit_down.png", 224f, new Vector2(.5f, .28f));
        npcBlondeWalkDown = LoadNpcFrames("NPC_Blonde", "npc_blonde", "down");
        npcBlondeWalkLeft = LoadNpcFrames("NPC_Blonde", "npc_blonde", "left");
        npcBlondeWalkRight = LoadNpcFrames("NPC_Blonde", "npc_blonde", "right");
        npcBlondeWalkUp = LoadNpcFrames("NPC_Blonde", "npc_blonde", "up");
        npcPinkWalkDown = LoadNpcFrames("NPC_PinkShortHair", "npc_pinkshorthair", "down");
        npcPinkWalkLeft = LoadNpcFrames("NPC_PinkShortHair", "npc_pinkshorthair", "left");
        npcPinkWalkRight = LoadNpcFrames("NPC_PinkShortHair", "npc_pinkshorthair", "right");
        npcPinkWalkUp = LoadNpcFrames("NPC_PinkShortHair", "npc_pinkshorthair", "up");
    }

    static Sprite[] LoadNamiFrames(string direction)
    {
        var frames = new Sprite[6];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Characters/Nami/nami_walk_" + direction + "_0" + i + ".png", 224f, new Vector2(.5f, .28f));
        return frames;
    }

    static Sprite[] LoadNpcFrames(string folder, string prefix, string direction)
    {
        var frames = new Sprite[6];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Characters/" + folder + "/" + prefix + "_walk_" + direction + "_0" + i + ".png", 224f, new Vector2(.5f, .28f));
        return frames;
    }

    static Sprite LoadEditorSprite(string path, float pixelsPerUnit, Vector2 pivot)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.filterMode != FilterMode.Point || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.spritePixelsPerUnit != pixelsPerUnit || importer.spritePivot != pivot))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.spritePivot = pivot;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
#endif

    private void LateUpdate() { FitWorldCamera(); }

    private void FitWorldCamera()
    {
        if (worldCamera == null || worldCamera.pixelWidth <= 0 || worldCamera.pixelHeight <= 0) return;
        int width = worldCamera.pixelWidth, height = worldCamera.pixelHeight;
        if (width == cameraWidth && height == cameraHeight) return;
        cameraWidth = width; cameraHeight = height;
        // Keep the complete room width visible while using the center column's taller frame.
        float aspect = (float)width / height;
        worldCamera.orthographicSize = Mathf.Max(4.5f, 4.5f / aspect);
    }

    private MachineController CreateMachine(Transform parent, MachineType type, int cost, float duration, int quality)
    {
        var obj = new GameObject("Machine_" + type.ToString().ToUpperInvariant());
        obj.transform.SetParent(parent, false);
        var machine = obj.AddComponent<MachineController>();
        machine.machineType = type;
        machine.waterCost = cost;
        machine.processSeconds = duration;
        machine.outputQuality = quality;
        machine.game = Game;
        machine.resources = Game.resources;
        machine.prompts = Game.prompts;
        machine.ui = Game.ui;
        return machine;
    }

    private void HandlePhase(GamePhase phase)
    {
        bool resetForTutorial = phase == GamePhase.Playing && Game != null && Game.IsTutorialRun;
        if ((phase != GamePhase.VisualNovel && phase != GamePhase.Briefing && !resetForTutorial) || Player == null) return;
        Player.transform.position = playerStart;
        Player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (Game != null) Game.PhaseChanged -= HandlePhase;
    }
}
