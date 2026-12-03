using UnityEngine;

/// <summary>Creates the fully wired single-scene game. Campaign assets remain editable in the Inspector.</summary>
[DefaultExecutionOrder(-1000)]
public class NamiBootstrap : MonoBehaviour
{
    public DaySchedule[] schedules;
    public GameManager Game { get; private set; }
    public PlayerMovement Player { get; private set; }
    public MachineController Spring { get; private set; }
    public MachineController Tidal { get; private set; }
    private Vector3 playerStart;
    private Camera worldCamera;
    private int cameraWidth, cameraHeight;

    private void Awake()
    {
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
        }
        else NamiCampaign.Configure(Game.days);
        Game.spawner.game = Game;
        Game.spawner.maxConcurrentCustomers = 1;
        Game.spawner.intervalBetweenCustomers = 1.5f;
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
        Spring = CreateMachine(worldRoot.transform, MachineType.Spring, 8, 4, 65);
        Tidal = CreateMachine(worldRoot.transform, MachineType.Tidal, 14, 7, 95);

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
        camera.orthographicSize = 5.2f;
        camera.rect = new Rect(0, 0, .68f, 1);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(14, 19, 30, 255);
        camera.allowHDR = false;
        worldCamera = camera;
        FitWorldCamera();
        Game.ui.Build(Game);
        Game.PhaseChanged += HandlePhase;
        systems.SetActive(true);
        worldRoot.SetActive(true);
    }

    private void LateUpdate() { FitWorldCamera(); }

    private void FitWorldCamera()
    {
        if (worldCamera == null || worldCamera.pixelWidth <= 0 || worldCamera.pixelHeight <= 0) return;
        int width = worldCamera.pixelWidth, height = worldCamera.pixelHeight;
        if (width == cameraWidth && height == cameraHeight) return;
        cameraWidth = width; cameraHeight = height;
        // Preserve the complete nine-unit room when the resizable window becomes narrow.
        float aspect = (float)width / height;
        worldCamera.orthographicSize = Mathf.Max(5.2f, 4.7f / aspect);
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
        if (phase != GamePhase.Briefing || Player == null) return;
        Player.transform.position = playerStart;
        Player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (Game != null) Game.PhaseChanged -= HandlePhase;
    }
}
