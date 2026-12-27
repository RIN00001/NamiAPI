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
    public NamiAnimationArt animationArt = new NamiAnimationArt();
    public GameManager Game { get; private set; }
    public PlayerMovement Player { get; private set; }
    public MachineController Spring { get; private set; }
    public MachineController Tidal { get; private set; }
    private Vector3 playerStart;
    private Camera worldCamera;
    private SpriteRenderer riverBank;
    private Vector2 cameraVelocity;
    private float zoomVelocity;
    private bool snapCamera = true;
    public bool Overview { get; set; }
    internal bool ShowingDesks { get; set; }

    private void Awake()
    {
#if UNITY_EDITOR
        LoadEditorArtwork();
#endif
        NamiArt.Frames = animationArt ?? new NamiAnimationArt();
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
        Game.spawner.maxConcurrentCustomers = 3;
        Game.spawner.intervalBetweenCustomers = 5f;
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
        interaction.bootstrap = this;
        interaction.prompts = Game.prompts;
        interaction.ui = Game.ui;
        interaction.interactRadius = 1.15f;
        Spring = CreateMachine(worldRoot.transform, MachineType.Spring, 8, 4f, 65);
        Tidal = CreateMachine(worldRoot.transform, MachineType.Tidal, 14, 6f, 95);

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
        camera.rect = new Rect(0f, 0f, 1f, 1f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(23, 33, 56, 255);
        camera.allowHDR = false;
        interaction.worldCamera = camera;
        worldCamera = camera;
        riverBank = new GameObject("Veridian shoreline", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        riverBank.transform.SetParent(worldRoot.transform, false);
        riverBank.sortingOrder = NamiWorld.SortRoom - 2;
        riverBank.color = new Color(.55f, .66f, .79f, 1f);
        FitWorldCamera();
        Game.Sound = systems.AddComponent<NamiAudio>();
        Game.Sound.Initialize(Game, Spring, Tidal, Player);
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
        namiIdle = LoadEditorSprite(ArtRoot + "Characters/Nami/nami_idle_down_00.png", NamiArt.PixelsPerUnit, CharacterPivot);
        bossPortrait = LoadEditorSprite("Assets/NewAssets/NAMI_API_Unity_Assets/Art/Characters/Boss User/Boss_User_Sprite.png", 224f, new Vector2(.5f, .28f));
        namiWalkDown = LoadNamiFrames("down");
        namiWalkLeft = LoadNamiFrames("left");
        namiWalkRight = LoadNamiFrames("right");
        namiWalkUp = LoadNamiFrames("up");
        npcBlondeSit = LoadEditorSprite(ArtRoot + "Characters/NPC_Blonde/npc_blonde_sit_down.png", NamiArt.PixelsPerUnit, CharacterPivot);
        npcPinkSit = LoadEditorSprite(ArtRoot + "Characters/NPC_PinkShortHair/npc_pinkshorthair_sit_down.png", NamiArt.PixelsPerUnit, CharacterPivot);
        npcBlondeWalkDown = LoadNpcFrames("NPC_Blonde", "npc_blonde", "down");
        npcBlondeWalkLeft = LoadNpcFrames("NPC_Blonde", "npc_blonde", "left");
        npcBlondeWalkRight = LoadNpcFrames("NPC_Blonde", "npc_blonde", "right");
        npcBlondeWalkUp = LoadNpcFrames("NPC_Blonde", "npc_blonde", "up");
        npcPinkWalkDown = LoadNpcFrames("NPC_PinkShortHair", "npc_pinkshorthair", "down");
        npcPinkWalkLeft = LoadNpcFrames("NPC_PinkShortHair", "npc_pinkshorthair", "left");
        npcPinkWalkRight = LoadNpcFrames("NPC_PinkShortHair", "npc_pinkshorthair", "right");
        npcPinkWalkUp = LoadNpcFrames("NPC_PinkShortHair", "npc_pinkshorthair", "up");
        LoadAnimationArt();
    }

    const string ArtRoot = "Assets/NewAssets/NAMI_API_Unity_Assets/Art/";
    static readonly Vector2 CharacterPivot = new Vector2(.5f, .266f);
    static readonly Vector2 TopLeft = new Vector2(0f, 1f);

    void LoadAnimationArt()
    {
        if (animationArt == null) animationArt = new NamiAnimationArt();
        var a = animationArt;
        float ppu = NamiArt.PixelsPerUnit;
        a.namiIdleDown = Frames("Characters/Nami/nami_idle_down_", 2, ppu, CharacterPivot);
        a.namiIdleRight = Frames("Characters/Nami/nami_idle_right_", 2, ppu, CharacterPivot);
        a.namiCarryPrompt = Frames("Characters/Nami/nami_idle_carry_right_prompt_", 2, ppu, CharacterPivot);
        a.namiCarryResult = Frames("Characters/Nami/nami_idle_carry_left_result_", 2, ppu, CharacterPivot);
        a.blondeSitIdle = Frames("Characters/NPC_Blonde/npc_blonde_sit_idle_left_", 2, ppu, CharacterPivot);
        a.pinkSitIdle = Frames("Characters/NPC_PinkShortHair/npc_pinkshorthair_sit_idle_left_", 2, ppu, CharacterPivot);
        a.springIdleDay = Frames("Machines/Spring/machine_spring_idle_day_", 4, ppu, TopLeft);
        a.springIdleEvening = Frames("Machines/Spring/machine_spring_idle_evening_", 4, ppu, TopLeft);
        a.springProcessingDay = Frames("Machines/Spring/machine_spring_processing_day_", 6, ppu, TopLeft);
        a.springProcessingEvening = Frames("Machines/Spring/machine_spring_processing_evening_", 6, ppu, TopLeft);
        a.springReadyDay = LoadEditorSprite(ArtRoot + "Machines/Spring/machine_spring_ready_day.png", ppu, TopLeft);
        a.springReadyEvening = LoadEditorSprite(ArtRoot + "Machines/Spring/machine_spring_ready_evening.png", ppu, TopLeft);
        a.tidalIdleDay = Frames("Machines/Tidal/machine_tidal_idle_panel_day_", 9, ppu, TopLeft);
        a.tidalIdleEvening = Frames("Machines/Tidal/machine_tidal_idle_panel_evening_", 9, ppu, TopLeft);
        a.tidalProcessingDay = Frames("Machines/Tidal/machine_tidal_processing_day_", 9, ppu, TopLeft);
        a.tidalProcessingEvening = Frames("Machines/Tidal/machine_tidal_processing_evening_", 9, ppu, TopLeft);
        a.tidalReadyDay = LoadEditorSprite(ArtRoot + "Machines/Tidal/machine_tidal_ready_day.png", ppu, TopLeft);
        a.tidalReadyEvening = LoadEditorSprite(ArtRoot + "Machines/Tidal/machine_tidal_ready_evening.png", ppu, TopLeft);
        a.beltDay = Frames("Machines/ConveyorBelt/conveyor_belt_loop_day_", 4, ppu, TopLeft);
        a.beltEvening = Frames("Machines/ConveyorBelt/conveyor_belt_loop_evening_", 4, ppu, TopLeft);
        a.fabricatorDay = Frames("Machines/ConveyorMachine/machine_conveyor_fabricating_day_", 15, ppu, TopLeft);
        a.fabricatorEvening = Frames("Machines/ConveyorMachine/machine_conveyor_fabricating_evening_", 15, ppu, TopLeft);
        a.ambienceDay = Frames("Environment/Office/bg_office_ambience_day_", 8, ppu, TopLeft);
        a.ambienceEvening = Frames("Environment/Office/bg_office_ambience_evening_", 8, ppu, TopLeft);
        a.promptTicket = LoadEditorSprite(ArtRoot + "Props/prop_prompt_ticket_on_belt.png", ppu, new Vector2(.5f, .5f));
        a.riverShimmer = Frames("Environment/River/env_river_fx_shimmer_healthy_", 8, ppu, new Vector2(.5f, .5f));
        a.riverDust = Frames("Environment/River/env_river_fx_dust_drying_", 8, ppu, new Vector2(.5f, .5f));
        a.emoteHappy = Frames("VFX/vfx_emote_spring_reaction_", 8, ppu, new Vector2(.5f, 0f));
        a.emoteDelighted = Frames("VFX/vfx_emote_tidal_reaction_", 8, ppu, new Vector2(.5f, 0f));
    }

    static Sprite[] Frames(string prefix, int count, float pixelsPerUnit, Vector2 pivot)
    {
        var frames = new Sprite[count];
        for (int i = 0; i < count; i++)
            frames[i] = LoadEditorSprite(ArtRoot + prefix + i.ToString("00") + ".png", pixelsPerUnit, pivot);
        return frames;
    }

    static Sprite[] LoadNamiFrames(string direction)
    {
        var frames = new Sprite[6];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = LoadEditorSprite(ArtRoot + "Characters/Nami/nami_walk_" + direction + "_0" + i + ".png", NamiArt.PixelsPerUnit, CharacterPivot);
        return frames;
    }

    static Sprite[] LoadNpcFrames(string folder, string prefix, string direction)
    {
        var frames = new Sprite[6];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = LoadEditorSprite(ArtRoot + "Characters/" + folder + "/" + prefix + "_walk_" + direction + "_0" + i + ".png", NamiArt.PixelsPerUnit, CharacterPivot);
        return frames;
    }

    static Sprite LoadEditorSprite(string path, float pixelsPerUnit, Vector2 pivot)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        var current = new TextureImporterSettings();
        if (importer != null) importer.ReadTextureSettings(current);
        // A custom pivot is only honoured when the sprite alignment is Custom.
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.filterMode != FilterMode.Point || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.spritePixelsPerUnit != pixelsPerUnit || importer.spritePivot != pivot || current.spriteAlignment != (int)SpriteAlignment.Custom))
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
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
#endif

    private void LateUpdate() { FitWorldCamera(); }

    private void FitWorldCamera()
    {
        if (worldCamera == null || worldCamera.pixelWidth <= 0 || worldCamera.pixelHeight <= 0) return;
        if (Player == null) return;
        float aspect = (float)worldCamera.pixelWidth / worldCamera.pixelHeight;
        const float halfWidth = NamiOffice.HalfWidth, halfHeight = NamiOffice.HalfHeight;
        bool wide = Overview || ShowingDesks;
        // Keep the bank visible past the office walls. In overview reserve space for the shortcuts.
        float targetSize = wide ? Mathf.Max(halfHeight * 1.34f, halfWidth * 1.08f / aspect) : 2.45f;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        float size = snapCamera ? targetSize : Mathf.SmoothDamp(worldCamera.orthographicSize, targetSize,
            ref zoomVelocity, .14f, Mathf.Infinity, dt);
        worldCamera.orthographicSize = size;
        Vector2 target = wide ? Vector2.zero : (Vector2)Player.transform.position + Vector2.up * .43f;
        Vector2 position = snapCamera ? target : Vector2.SmoothDamp(worldCamera.transform.position, target,
            ref cameraVelocity, .11f, Mathf.Infinity, dt);
        if (riverBank != null)
        {
            Sprite bank = Game.ui.CurrentRiverSnapshot();
            if (bank != null)
            {
                riverBank.sprite = bank;
                // Cover the most distant map corner and the widest possible following view.
                float width = Mathf.Max(2f*(halfWidth+2.6f*aspect), Mathf.Max(2.8f*halfHeight*aspect, 21f));
                riverBank.transform.localScale = Vector3.one * (width / bank.bounds.size.x);
            }
        }
        worldCamera.transform.position = new Vector3(position.x, position.y, -10f);
        snapCamera = false;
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
        Overview = ShowingDesks = false;
        snapCamera = true;
        zoomVelocity = 0f;
        cameraVelocity = Vector2.zero;
        if (Player == null) return;
        Player.CancelAutoWalk();
        Player.GetComponent<PlayerInteraction>().ResetPlan();
        if (phase != GamePhase.Playing && phase != GamePhase.VisualNovel && phase != GamePhase.Briefing) return;
        Player.transform.position = playerStart;
        Player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (Game != null) Game.PhaseChanged -= HandlePhase;
    }
}
