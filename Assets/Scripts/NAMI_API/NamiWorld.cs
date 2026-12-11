using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Builds the playable room from the original supplied pixel artwork.</summary>
public class NamiWorld : MonoBehaviour
{
    public Transform DispatchPoint;
    public SpriteRenderer Environment;
    public Sprite DaySprite;
    public Sprite EveningSprite;

    private MachineController spring;
    private MachineController tidal;
    private SpriteRenderer springLight, springLightBackground;
    private SpriteRenderer tidalLight, tidalLightBackground;
    private GameObject springReadyBadge, tidalReadyBadge;
    private TMP_Text springReadyText, tidalReadyText, discardLabel;
    public RoomPathfinder Navigation { get; private set; }
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
    private static Sprite solid;
    private static Font uiFont;
    private static TMP_FontAsset uiTmpFont;
    private static Sprite officeArtwork, officeEveningArtwork;
    private static readonly Sprite[] customerPortraits = new Sprite[2];
    private static readonly Sprite[][][] customerWalkFrames = new Sprite[2][][];
    internal static Sprite namiPortrait;
    internal static Sprite bossPortrait;
    internal static Sprite[][] namiWalkFrames;
    internal static Font PixelFont => uiFont;
    internal static TMP_FontAsset PixelTMPFont => uiTmpFont;

    public static void ConfigureArtwork(Font font, TMP_FontAsset tmpFont, Sprite office, Sprite officeEvening,
        Sprite idle, Sprite[] down, Sprite[] left, Sprite[] right, Sprite[] up,
        Sprite blondeSit, Sprite[][] blondeWalk, Sprite pinkSit, Sprite[][] pinkWalk, Sprite boss)
    {
        uiFont = font;
        uiTmpFont = tmpFont;
        officeArtwork = office;
        officeEveningArtwork = officeEvening;
        namiPortrait = idle;
        bossPortrait = boss;
        namiWalkFrames = new[] { down, left, right, up };
        customerPortraits[0] = blondeSit;
        customerPortraits[1] = pinkSit;
        customerWalkFrames[0] = blondeWalk;
        customerWalkFrames[1] = pinkWalk;
    }

    internal static int CustomerVariantFor(string name)
    {
        if (string.Equals(name, "Raka", System.StringComparison.OrdinalIgnoreCase) ||
            string.Equals(name, "Ari", System.StringComparison.OrdinalIgnoreCase)) return 1;
        return 0;
    }

    internal static Sprite CustomerPortraitFor(string name)
    {
        Sprite portrait = customerPortraits[CustomerVariantFor(name)];
        return portrait != null ? portrait : customerPortraits[0];
    }

    internal static Sprite[][] CustomerWalkFramesFor(int variant) => customerWalkFrames[Mathf.Clamp(variant, 0, 1)];

    public static NamiWorld Build(Transform worldRoot, PlayerMovement player, CustomerSpawner spawner,
        MachineController spring, MachineController tidal)
    {
        var world = worldRoot.gameObject.AddComponent<NamiWorld>();
        world.spring = spring;
        world.tidal = tidal;
        world.DaySprite = officeArtwork != null ? officeArtwork : LoadSprite("NamiArt/background/environment_day", 32f, new Vector2(.5f, .5f));
        world.EveningSprite = officeEveningArtwork != null ? officeEveningArtwork : LoadSprite("NamiArt/background/environment_evening", 32f, new Vector2(.5f, .5f));
        var room = new GameObject("NAMI Core office artwork");
        room.transform.SetParent(worldRoot, false);
        world.Environment = room.AddComponent<SpriteRenderer>();
        world.Environment.sprite = world.DaySprite;
        world.Environment.sortingOrder = -100;

        // The room image spans nine units; collision follows its walls and furniture.
        world.Blocker("West wall", -4.16f, 0f, .22f, 8.4f);
        world.Blocker("East wall", 4.15f, 0f, .22f, 8.4f);
        world.Blocker("North wall and worktop", 0f, 3.7f, 8.4f, .9f);
        world.Blocker("South wall", 0f, -4.15f, 8.4f, .22f);
        world.Blocker("Conveyor", -3.53f, -.04f, .9f, 6.5f);
        // Keep a narrow central passage so auto-walking can reach the lower workstation.
        world.Blocker("Horizontal counter west", -1.65f, .25f, 3.7f, .36f);
        world.Blocker("Horizontal counter east", 2.1f, .25f, 1.4f, .36f);
        world.Blocker("White server rack west and workstation", -1.85f, 1.75f, 1.1f, 1.9f);
        world.Blocker("Upper left workstation desk north", -.55f, 2.55f, .9f, .5f);
        world.Blocker("Upper left workstation desk south", -.55f, 1.35f, .9f, .5f);
        world.Blocker("Lower left desk", -1.9f, -1.62f, 1.05f, .7f);
        world.Blocker("Lower right desk", 2.15f, -1.62f, 1.05f, .7f);
        world.Blocker("Lower left chair", -2.05f, -3.23f, .65f, .8f);
        world.Blocker("Lower right chair", 2.15f, -3.23f, .65f, .8f);
        world.Blocker("Left partition", -.62f, -2.2f, .22f, 1.9f);
        world.Blocker("Right partition", .53f, -2.2f, .22f, 1.9f);

        // A* uses every non-trigger collider above: racks, counters, desks, chairs, walls, and machines.
        world.Navigation = worldRoot.gameObject.AddComponent<RoomPathfinder>();
        var playerInteraction = player.GetComponent<PlayerInteraction>();
        if (playerInteraction != null) playerInteraction.navigation = world.Navigation;
        spawner.navigation = world.Navigation;

        player.transform.position = new Vector3(0f, 1.25f, 0f);
        var playerCollider = player.GetComponent<CircleCollider2D>();
        if (playerCollider == null) playerCollider = player.gameObject.AddComponent<CircleCollider2D>();
        playerCollider.radius = .18f;
        playerCollider.offset = new Vector2(0f, .12f);
        var body = player.GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        player.speed = 2.8f;
        NamiCharacterAnimation.Attach(player.gameObject, "Cute Short Hair User", false);

        world.ConfigureMachine(spring, "SPRING", new Vector2(1.95f, 2.1f));
        world.ConfigureMachine(tidal, "TIDAL", new Vector2(1.95f, 1.12f));
        world.springLightBackground = world.Light("SPRING progress background", new Vector2(1.95f, 2.72f), new Color(.08f, .12f, .1f, .95f));
        world.springLight = world.Light("SPRING progress bar", new Vector2(1.95f, 2.72f), new Color(.3f, .9f, .45f));
        world.tidalLightBackground = world.Light("TIDAL progress background", new Vector2(1.95f, 1.74f), new Color(.08f, .12f, .1f, .95f));
        world.tidalLight = world.Light("TIDAL progress bar", new Vector2(1.95f, 1.74f), new Color(.3f, .9f, .45f));
        world.springReadyBadge = world.StatusBadge("SPRING READY badge", new Vector2(1.95f, 2.72f));
        world.tidalReadyBadge = world.StatusBadge("TIDAL READY badge", new Vector2(1.95f, 1.74f));
        world.springReadyText = world.springReadyBadge.GetComponentInChildren<TMP_Text>();
        world.tidalReadyText = world.tidalReadyBadge.GetComponentInChildren<TMP_Text>();
        world.StationLabel("SPRING -8", new Vector2(1.95f, 3.08f), 130f, new Color(.5f, 1f, .9f));
        world.StationLabel("TIDAL -14", new Vector2(1.95f, .42f), 130f, new Color(.8f, .7f, 1f));

        world.CreateDiscardStation(worldRoot.transform, new Vector2(3.4f, 2.55f));

        spawner.spawnPoint = world.Point("Customer entrance", new Vector2(3.45f, .8f));
        spawner.waitingPoint = world.Point("Customer entrance waiting area", new Vector2(3.45f, .8f));
        spawner.workstationSeats = new[]
        {
            world.Point("Customer workstation seat right", new Vector2(1.55f, -2.65f)),
            world.Point("Customer workstation seat left", new Vector2(-1.55f, -2.65f)),
            world.Point("Customer workstation seat upper left north", new Vector2(-.55f, 1.92f)),
            world.Point("Customer workstation seat upper left south", new Vector2(-.55f, .72f))
        };
        spawner.workstationDropPoints = new[]
        {
            world.Point("Right workstation drop target", new Vector2(2.15f, -2.1f)),
            world.Point("Left workstation drop target", new Vector2(-1.9f, -2.1f)),
            world.Point("Upper left north workstation drop target", new Vector2(-.55f, 2.08f)),
            world.Point("Upper left south workstation drop target", new Vector2(-.55f, .86f))
        };
        // Screen-space outlines are projected from these bounds each frame. The lower zones
        // include both the desk and chair; upper-left zones include each desk and its seat.
        spawner.workstationHighlightCenters = new[]
        {
            new Vector2(2.15f, -2.45f), new Vector2(-1.9f, -2.45f),
            new Vector2(-.55f, 2.16f), new Vector2(-.55f, .96f)
        };
        spawner.workstationHighlightSizes = new[]
        {
            new Vector2(1.05f, 2.36f), new Vector2(1.05f, 2.36f),
            new Vector2(.9f, 1.28f), new Vector2(.9f, 1.28f)
        };
        spawner.workstationHighlights = new LineRenderer[spawner.workstationHighlightCenters.Length];
        world.DispatchPoint = world.Point("Dispatch point", new Vector2(2.15f, -3.0f));
        var template = new GameObject("Customer template (inactive)");
        template.SetActive(false);
        template.transform.SetParent(worldRoot, false);
        var customer = template.AddComponent<CustomerController>();
        var customerCollider = template.AddComponent<CapsuleCollider2D>();
        customerCollider.direction = CapsuleDirection2D.Vertical;
        customerCollider.size = new Vector2(.9f, 1.35f);
        customerCollider.offset = new Vector2(0f, .5f);
        customerCollider.isTrigger = true;
        NamiCharacterAnimation.Attach(template, "Blonde office Worker User", true);
        spawner.customerPrefab = customer;
        spawner.intervalBetweenCustomers = 2f;
        return world;
    }

    private void Update()
    {
        UpdateMachineFeedback(springLight, springLightBackground, springReadyBadge, spring);
        UpdateMachineFeedback(tidalLight, tidalLightBackground, tidalReadyBadge, tidal);
    }

    private static void UpdateMachineFeedback(SpriteRenderer fill, SpriteRenderer background, GameObject readyBadge,
        MachineController machine)
    {
        if (machine == null) return;
        bool processing = machine.State == MachineState.Processing;
        bool ready = machine.State == MachineState.Ready;
        if (fill != null)
        {
            fill.enabled = processing;
            float amount = Mathf.Clamp01(machine.Progress);
            fill.transform.localScale = new Vector3(.76f * amount, .09f, 1f);
            if (background != null)
                fill.transform.position = background.transform.position + Vector3.left * (.38f * (1f - amount));
        }
        if (background != null) background.enabled = processing;
        if (readyBadge != null) readyBadge.SetActive(ready);
    }

    private Transform Point(string label, Vector2 position)
    {
        var point = new GameObject(label).transform;
        point.SetParent(transform, false);
        point.position = position;
        return point;
    }

    private TMP_Text StationLabel(string title, Vector2 position, float width, Color ink)
    {
        var sign = new GameObject(title + " sign", typeof(RectTransform), typeof(Canvas), typeof(Image));
        sign.transform.SetParent(transform, false);
        sign.transform.position = new Vector3(position.x, position.y, -.1f);
        sign.transform.localScale = Vector3.one * .0125f;
        var rect = sign.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, 24f);
        var canvas = sign.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;
        var backing = sign.GetComponent<Image>();
        backing.color = new Color(.035f, .055f, .1f, .94f);
        backing.preserveAspect = true;
        backing.raycastTarget = false;
        var letters = new GameObject("Station name", typeof(RectTransform), typeof(TextMeshProUGUI));
        letters.transform.SetParent(sign.transform, false);
        var textRect = letters.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var text = letters.GetComponent<TextMeshProUGUI>();
        text.font = uiTmpFont;
        text.text = title;
        text.fontSize = 14;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 5f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = ink;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    public void SetLanguage(bool indonesian)
    {
        if (springReadyText != null) springReadyText.text = indonesian ? "SIAP!" : "READY!";
        if (tidalReadyText != null) tidalReadyText.text = indonesian ? "SIAP!" : "READY!";
        if (discardLabel != null) discardLabel.text = indonesian ? "BUANG" : "DISCARD";
    }

    private GameObject StatusBadge(string label, Vector2 position)
    {
        var badge = new GameObject(label, typeof(RectTransform), typeof(Canvas), typeof(Image));
        badge.transform.SetParent(transform, false);
        badge.transform.position = position;
        badge.transform.localScale = Vector3.one * .0125f;
        var rect = badge.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(112f, 25f);
        var canvas = badge.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 110;
        var background = badge.GetComponent<Image>();
        background.color = new Color(.12f, .65f, .28f, .98f);
        background.preserveAspect = true;
        background.raycastTarget = false;
        var textObject = new GameObject("READY label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(badge.transform, false);
        var textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = uiTmpFont;
        text.text = "READY!";
        text.fontSize = 15;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 5f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        badge.SetActive(false);
        return badge;
    }

    private void CreateDiscardStation(Transform parent, Vector2 position)
    {
        var station = new GameObject("DISCARD station");
        station.transform.SetParent(parent, false);
        station.transform.position = position;
        station.AddComponent<DiscardStation>();
        var collider = station.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(1.25f, .9f);
        collider.isTrigger = true;
        discardLabel = StationLabel("DISCARD", position + Vector2.up * .52f, 100f, new Color(1f, .45f, .45f));
    }

    private void ConfigureMachine(MachineController machine, string label, Vector2 position)
    {
        machine.name = label + " machine";
        machine.transform.position = position;
        var collider = machine.GetComponent<BoxCollider2D>();
        if (collider == null) collider = machine.gameObject.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(1.45f, .95f);
        collider.isTrigger = false;
    }

    private LineRenderer WorkstationHighlight(string label, Vector2 center, float width, float height)
    {
        var frame = new GameObject(label);
        frame.transform.SetParent(transform, false);
        var line = frame.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 5;
        line.startWidth = .055f;
        line.endWidth = .055f;
        line.startColor = new Color(.22f, .95f, 1f, .98f);
        line.endColor = new Color(.22f, .95f, 1f, .98f);
        line.numCapVertices = 0;
        line.sortingLayerName = "Default";
        line.sortingOrder = 95;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) line.material = new Material(shader);
        float halfWidth = width * .5f;
        float halfHeight = height * .5f;
        float z = -.15f;
        line.SetPosition(0, new Vector3(center.x - halfWidth, center.y - halfHeight, z));
        line.SetPosition(1, new Vector3(center.x - halfWidth, center.y + halfHeight, z));
        line.SetPosition(2, new Vector3(center.x + halfWidth, center.y + halfHeight, z));
        line.SetPosition(3, new Vector3(center.x + halfWidth, center.y - halfHeight, z));
        line.SetPosition(4, new Vector3(center.x - halfWidth, center.y - halfHeight, z));
        line.enabled = false;
        return line;
    }

    private void Blocker(string label, float x, float y, float width, float height)
    {
        var blocker = new GameObject(label);
        blocker.transform.SetParent(transform, false);
        blocker.transform.localPosition = new Vector3(x, y, 0f);
        blocker.AddComponent<BoxCollider2D>().size = new Vector2(width, height);
    }

    private SpriteRenderer Light(string label, Vector2 position, Color color)
    {
        if (solid == null)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            solid = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
        }
        var indicator = new GameObject(label);
        indicator.transform.SetParent(transform, false);
        indicator.transform.position = position;
        indicator.transform.localScale = new Vector3(.76f, .09f, 1f);
        var renderer = indicator.AddComponent<SpriteRenderer>();
        renderer.sprite = solid;
        renderer.color = color;
        renderer.sortingOrder = 4;
        renderer.enabled = false;
        return renderer;
    }

    public static Sprite LoadSprite(string resource, float pixelsPerUnit, Vector2 pivot)
    {
        if (Sprites.TryGetValue(resource, out var cached) && cached != null) return cached;
        var texture = Resources.Load<Texture2D>(resource);
        if (texture == null)
        {
            Debug.LogError("Missing NAMI artwork: " + resource);
            return null;
        }
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, pixelsPerUnit);
        sprite.name = resource;
        Sprites[resource] = sprite;
        return sprite;
    }
}

/// <summary>Four-direction animation with distinct customer sprites and seated portraits.</summary>
public class NamiCharacterAnimation : MonoBehaviour
{
    public string characterFolder;
    public bool chooseCustomerCharacter;
    private SpriteRenderer visual;
    private Sprite[][] frames;
    private CustomerController customer;
    private Vector3 lastPosition;
    private int facing;
    private int customerVariant;
    private float walkTime;
    private string customerName = "";

    public Sprite Portrait => chooseCustomerCharacter ? NamiWorld.CustomerPortraitFor(customerName) : NamiWorld.namiPortrait;

    public static void Attach(GameObject target, string character, bool customer)
    {
        var animation = target.AddComponent<NamiCharacterAnimation>();
        animation.characterFolder = character;
        animation.chooseCustomerCharacter = customer;
        var visualObject = new GameObject("Character visual", typeof(SpriteRenderer));
        visualObject.transform.SetParent(target.transform, false);
        animation.visual = visualObject.GetComponent<SpriteRenderer>();
        Sprite initial = customer ? NamiWorld.CustomerPortraitFor("") : NamiWorld.namiPortrait;
        if (initial == null)
            initial = NamiWorld.LoadSprite("NamiArt/Character Animation/" + character + "/Down/Walk_Down_1", 224f, new Vector2(.5f, .28f));
        animation.SetVisual(initial, customer ? 1.25f : 1.35f);
        animation.visual.sortingLayerName = "Default";
        animation.visual.sortingOrder = customer ? 70 : 20;
    }

    public void SetCustomerIdentity(string name)
    {
        customerName = name ?? "";
        customerVariant = NamiWorld.CustomerVariantFor(customerName);
        characterFolder = customerVariant == 0 ? "Blonde office Worker User" : "Sporty Ponytail User";
        if (visual != null) SetVisual(NamiWorld.CustomerPortraitFor(customerName), 1.25f);
    }

    private void SetVisual(Sprite sprite, float targetHeight)
    {
        if (visual == null || sprite == null) return;
        visual.sprite = sprite;
        float spriteHeight = Mathf.Max(.01f, sprite.bounds.size.y);
        visual.transform.localScale = Vector3.one * (targetHeight / spriteHeight);
    }

    private void Start()
    {
        visual = GetComponentInChildren<SpriteRenderer>();
        customer = chooseCustomerCharacter ? GetComponent<CustomerController>() : null;
        frames = new Sprite[4][];
        var directions = new[] { "Down", "Left", "Right", "Up" };
        for (int direction = 0; direction < 4; direction++)
        {
            Sprite[] configured = chooseCustomerCharacter
                ? NamiWorld.CustomerWalkFramesFor(customerVariant)?[direction]
                : NamiWorld.namiWalkFrames != null && NamiWorld.namiWalkFrames.Length > direction
                    ? NamiWorld.namiWalkFrames[direction] : null;
            bool hasFrames = configured != null && configured.Length >= 6;
            if (hasFrames)
                for (int frame = 0; frame < 6; frame++) hasFrames &= configured[frame] != null;
            if (hasFrames)
            {
                frames[direction] = configured;
                continue;
            }
            frames[direction] = new Sprite[6];
            for (int frame = 0; frame < 6; frame++)
                frames[direction][frame] = NamiWorld.LoadSprite("NamiArt/Character Animation/" + characterFolder + "/" + directions[direction] + "/Walk_" + directions[direction] + "_" + (frame + 1), 224f, new Vector2(.5f, .28f));
        }
        lastPosition = transform.position;
        if (chooseCustomerCharacter) SetVisual(Portrait, 1.25f);
        else SetVisual(frames[0][0], 1.35f);
    }

    private void LateUpdate()
    {
        if (frames == null || visual == null) return;
        if (chooseCustomerCharacter && customer != null && customer.Status != CustomerStatus.Arriving)
        {
            if (visual.sprite != Portrait) SetVisual(Portrait, 1.25f);
        }
        else
        {
            Vector3 delta = transform.position - lastPosition;
            bool moving = delta.sqrMagnitude > .000001f;
            if (moving)
            {
                facing = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x > 0 ? 2 : 1) : (delta.y > 0 ? 3 : 0);
                walkTime += Time.deltaTime;
            }
            else walkTime = 0f;
            Sprite frame = frames[facing][moving ? (int)(walkTime * 9f) % 6 : 0];
            if (frame != null && visual.sprite != frame) SetVisual(frame, chooseCustomerCharacter ? 1.25f : 1.35f);
        }
        visual.sortingLayerName = "Default";
        int baseSortingOrder = chooseCustomerCharacter ? 80 : 30;
        visual.sortingOrder = baseSortingOrder - Mathf.RoundToInt(transform.position.y * 4f);
        lastPosition = transform.position;
    }
}
