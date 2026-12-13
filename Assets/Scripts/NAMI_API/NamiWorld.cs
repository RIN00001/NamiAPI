using System.Collections;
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
    public static NamiWorld Instance { get; private set; }

    // Sorting bands: room art < shadows < characters (y-sorted) < world labels < emotes.
    public const int SortRoom = -100, SortRoomOverlay = -95, SortShadow = -60, SortCharacterBase = 150,
        SortLabels = 300, SortBadges = 310, SortEmotes = 400;

    private MachineController spring;
    private MachineController tidal;
    private SpriteRenderer springLight, springLightBackground;
    private SpriteRenderer tidalLight, tidalLightBackground;
    private GameObject springReadyBadge, tidalReadyBadge;
    private TMP_Text springReadyText, tidalReadyText, discardLabel;
    private SpriteAnimator springVisual, tidalVisual, beltVisual, ambienceVisual, fabricatorVisual;
    private MachineState springShown = (MachineState)(-1), tidalShown = (MachineState)(-1);
    private bool eveningShown;
    private Transform discardStation;
    public RoomPathfinder Navigation { get; private set; }
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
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

    // Painted machine and station positions (art pixels, top-left origin of each sprite).
    static readonly Vector2 SpringIdleAt = new Vector2(187, 53), SpringProcessingAt = new Vector2(181, 50), SpringReadyAt = new Vector2(187, 57);
    static readonly Vector2 TidalIdleAt = new Vector2(193, 98), TidalProcessingAt = new Vector2(187, 82), TidalReadyAt = new Vector2(187, 87);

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

    internal static Sprite[] CustomerSitFramesFor(int variant)
    {
        Sprite[] frames = variant == 1 ? NamiArt.Frames.pinkSitIdle : NamiArt.Frames.blondeSitIdle;
        return NamiArt.Valid(frames);
    }

    static Vector2 Art(float x, float y) => NamiArt.ArtToWorld(x, y);

    public static NamiWorld Build(Transform worldRoot, PlayerMovement player, CustomerSpawner spawner,
        MachineController spring, MachineController tidal)
    {
        var world = worldRoot.gameObject.AddComponent<NamiWorld>();
        Instance = world;
        world.spring = spring;
        world.tidal = tidal;
        world.DaySprite = officeArtwork != null ? officeArtwork : LoadSprite("NamiArt/background/environment_day", 32f, new Vector2(.5f, .5f));
        world.EveningSprite = officeEveningArtwork != null ? officeEveningArtwork : LoadSprite("NamiArt/background/environment_evening", 32f, new Vector2(.5f, .5f));
        var room = new GameObject("NAMI Core office artwork");
        room.transform.SetParent(worldRoot, false);
        world.Environment = room.AddComponent<SpriteRenderer>();
        world.Environment.sprite = world.DaySprite;
        world.Environment.sortingOrder = SortRoom;
        world.BuildAnimatedRoom(worldRoot);

        // Collision follows the furniture painted in the 288x288 office (rectangles in art pixels).
        // The dark horizontal strip between the two halves of the office is floor and stays walkable.
        world.ArtBlocker("West wall and conveyor", 0, 0, 48, 288);
        world.ArtBlocker("East wall", 272, 0, 288, 288);
        world.ArtBlocker("North wall, cabinets and worktop", 0, 0, 288, 52);
        world.ArtBlocker("South wall", 0, 271, 288, 288);
        world.ArtBlocker("Discard bin", 256, 44, 272, 62);
        world.ArtBlocker("Server racks", 55, 58, 66, 128);
        world.ArtBlocker("Upper workstation desks", 73, 56, 99, 101);
        world.ArtBlocker("Upper lamp desk", 73, 103, 99, 126);
        world.ArtBlocker("Lower-left desk and chair", 68, 168, 88, 213);
        world.ArtBlocker("Bottom-left desk", 68, 232, 88, 260);
        world.ArtBlocker("Left partition north", 119, 165, 131, 228);
        world.ArtBlocker("Left partition south", 119, 238, 131, 271);
        world.ArtBlocker("Right partition north", 154, 165, 166, 228);
        world.ArtBlocker("Right partition south", 154, 238, 166, 271);
        world.ArtBlocker("Right desk and chair", 203, 168, 223, 213);
        world.ArtBlocker("Right desk side chair", 191, 181, 204, 206);
        world.ArtBlocker("Bottom-right bench, desk and chairs", 199, 221, 226, 270);

        // A* uses every non-trigger collider above plus the two machines.
        world.Navigation = worldRoot.gameObject.AddComponent<RoomPathfinder>();
        var playerInteraction = player.GetComponent<PlayerInteraction>();
        if (playerInteraction != null) playerInteraction.navigation = world.Navigation;
        spawner.navigation = world.Navigation;

        player.transform.position = Art(150, 112);
        var playerCollider = player.GetComponent<CircleCollider2D>();
        if (playerCollider == null) playerCollider = player.gameObject.AddComponent<CircleCollider2D>();
        playerCollider.radius = .16f;
        playerCollider.offset = new Vector2(0f, .04f);
        var body = player.GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        player.speed = 3.1f;
        NamiCharacterAnimation.Attach(player.gameObject, "Sporty Ponytail User", false);

        world.ConfigureMachine(spring, "SPRING", new Vector2(187, 53), new Vector2(226, 87));
        world.ConfigureMachine(tidal, "TIDAL", new Vector2(187, 88), new Vector2(226, 119));
        Vector2 springBar = Art(206.5f, 62f), tidalBar = Art(206.5f, 96f);
        world.springLightBackground = world.Light("SPRING progress background", springBar, new Color(.08f, .12f, .1f, .95f));
        world.springLight = world.Light("SPRING progress bar", springBar, new Color(.3f, .9f, .45f));
        world.tidalLightBackground = world.Light("TIDAL progress background", tidalBar, new Color(.08f, .12f, .1f, .95f));
        world.tidalLight = world.Light("TIDAL progress bar", tidalBar, new Color(.3f, .9f, .45f));
        world.springReadyBadge = world.StatusBadge("SPRING READY badge", springBar);
        world.tidalReadyBadge = world.StatusBadge("TIDAL READY badge", tidalBar);
        world.springReadyText = world.springReadyBadge.GetComponentInChildren<TMP_Text>();
        world.tidalReadyText = world.tidalReadyBadge.GetComponentInChildren<TMP_Text>();
        world.StationLabel("SPRING -8", Art(206.5f, 45f), 104f, new Color(.5f, 1f, .9f));
        world.StationLabel("TIDAL -14", Art(206.5f, 126f), 104f, new Color(.8f, .7f, 1f));

        world.CreateDiscardStation(worldRoot.transform, Art(264, 54));

        Vector2 door = Art(260, 136);
        spawner.spawnPoint = world.Point("Customer entrance", door);
        spawner.waitingPoint = world.Point("Customer entrance waiting area", door);
        spawner.entranceQueueSpacing = .85f;
        // Each seat is the chair to the right of a desk, so seated customers face left toward their desk.
        spawner.workstationSeats = new[]
        {
            world.Point("Customer seat right desk", Art(230, 199)),
            world.Point("Customer seat lower-left desk", Art(95, 199)),
            world.Point("Customer seat bottom-left desk", Art(95, 249)),
            world.Point("Customer seat upper desk", Art(106, 80))
        };
        spawner.workstationApproachPoints = new[]
        {
            world.Point("Serve right desk", Art(250, 199)),
            world.Point("Serve lower-left desk", Art(110, 199)),
            world.Point("Serve bottom-left desk", Art(110, 249)),
            world.Point("Serve upper desk", Art(124, 80))
        };
        var zones = new[]
        {
            new Rect(203, 166, 34, 48), new Rect(68, 166, 33, 48),
            new Rect(68, 230, 33, 31), new Rect(73, 56, 39, 46)
        };
        spawner.workstationDropPoints = new Transform[zones.Length];
        spawner.workstationHighlightCenters = new Vector2[zones.Length];
        spawner.workstationHighlightSizes = new Vector2[zones.Length];
        for (int i = 0; i < zones.Length; i++)
        {
            Vector2 center = Art(zones[i].center.x, zones[i].center.y);
            spawner.workstationDropPoints[i] = world.Point("Workstation drop target " + (i + 1), center);
            spawner.workstationHighlightCenters[i] = center;
            spawner.workstationHighlightSizes[i] = NamiArt.ArtSize(zones[i].width, zones[i].height);
        }
        spawner.workstationHighlights = new LineRenderer[zones.Length];
        world.DispatchPoint = world.Point("Dispatch point", spawner.workstationApproachPoints[0].position);
        var template = new GameObject("Customer template (inactive)");
        template.SetActive(false);
        template.transform.SetParent(worldRoot, false);
        var customer = template.AddComponent<CustomerController>();
        var customerCollider = template.AddComponent<CapsuleCollider2D>();
        customerCollider.direction = CapsuleDirection2D.Vertical;
        customerCollider.size = new Vector2(.7f, 1.05f);
        customerCollider.offset = new Vector2(0f, .45f);
        customerCollider.isTrigger = true;
        NamiCharacterAnimation.Attach(template, "Blonde office Worker User", true);
        spawner.customerPrefab = customer;
        return world;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void BuildAnimatedRoom(Transform root)
    {
        NamiAnimationArt art = NamiArt.Frames;
        if (art == null) return;
        if (NamiArt.Valid(art.ambienceDay) != null)
            ambienceVisual = NamiArt.Overlay(root, "Room ambience (monitors, racks, plant)", 58, 18, art.ambienceDay, 4f, SortRoomOverlay);
        if (NamiArt.Valid(art.beltDay) != null)
            beltVisual = NamiArt.Overlay(root, "Conveyor belt loop", 17, 50, art.beltDay, 10f, SortRoomOverlay + 1);
        if (NamiArt.Valid(art.fabricatorDay) != null)
        {
            fabricatorVisual = NamiArt.Overlay(root, "Card fabricator", 22, 232, art.fabricatorDay, 10f, SortRoomOverlay + 2);
            fabricatorVisual.Show(art.fabricatorDay[0]);
        }
        if (art.HasMachineArt)
        {
            springVisual = NamiArt.Overlay(root, "SPRING machine animation", SpringIdleAt.x, SpringIdleAt.y, art.springIdleDay, 4f, SortRoomOverlay + 3);
            tidalVisual = NamiArt.Overlay(root, "TIDAL machine animation", TidalIdleAt.x, TidalIdleAt.y, art.tidalIdleDay, 4f, SortRoomOverlay + 3);
        }
    }

    /// <summary>A new prompt card rides the belt down to the fabricator, which stamps it.</summary>
    public void AnnounceNewCustomer()
    {
        if (!isActiveAndEnabled) return;
        StartCoroutine(TicketRide());
    }

    IEnumerator TicketRide()
    {
        Sprite ticketSprite = NamiArt.Frames != null ? NamiArt.Frames.promptTicket : null;
        if (ticketSprite != null)
        {
            var ticket = new GameObject("Prompt ticket on belt", typeof(SpriteRenderer));
            ticket.transform.SetParent(transform, false);
            var renderer = ticket.GetComponent<SpriteRenderer>();
            renderer.sprite = ticketSprite;
            renderer.sortingOrder = SortRoomOverlay + 4;
            Vector2 from = Art(32, 58), to = Art(32, 226);
            float t = 0f;
            const float duration = 1.6f;
            while (t < duration && ticket != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                Vector2 position = Vector2.Lerp(from, to, p);
                ticket.transform.position = new Vector3(Mathf.Round(position.x * 32f) / 32f, Mathf.Round(position.y * 32f) / 32f, 0f);
                renderer.color = new Color(1f, 1f, 1f, p > .9f ? (1f - p) * 10f : 1f);
                yield return null;
            }
            if (ticket != null) Destroy(ticket);
        }
        if (fabricatorVisual != null)
        {
            Sprite[] frames = eveningShown ? NamiArt.Frames.fabricatorEvening : NamiArt.Frames.fabricatorDay;
            fabricatorVisual.Play(frames, 10f, false, () =>
            {
                Sprite[] rest = eveningShown ? NamiArt.Frames.fabricatorEvening : NamiArt.Frames.fabricatorDay;
                if (fabricatorVisual != null && rest != null && rest.Length > 0) fabricatorVisual.Show(rest[0]);
            });
        }
    }

    private void Update()
    {
        UpdateMachineFeedback(springLight, springLightBackground, springReadyBadge, spring);
        UpdateMachineFeedback(tidalLight, tidalLightBackground, tidalReadyBadge, tidal);
        UpdateAnimatedRoom();
    }

    void UpdateAnimatedRoom()
    {
        NamiAnimationArt art = NamiArt.Frames;
        if (art == null) return;
        bool evening = Environment != null && EveningSprite != null && Environment.sprite == EveningSprite && EveningSprite != DaySprite;
        bool lightingChanged = evening != eveningShown;
        eveningShown = evening;
        if (lightingChanged)
        {
            ambienceVisual?.Play(evening ? art.ambienceEvening : art.ambienceDay, 4f, true);
            beltVisual?.Play(evening ? art.beltEvening : art.beltDay, 10f, true);
            if (fabricatorVisual != null && (fabricatorVisual.Finished || fabricatorVisual.frames == null || fabricatorVisual.frames.Length <= 1))
            {
                Sprite[] fab = evening ? art.fabricatorEvening : art.fabricatorDay;
                if (fab != null && fab.Length > 0) fabricatorVisual.Show(fab[0]);
            }
        }
        if (spring != null && springVisual != null && (spring.State != springShown || lightingChanged))
        {
            springShown = spring.State;
            switch (spring.State)
            {
                case MachineState.Processing:
                    PlaceOverlay(springVisual, SpringProcessingAt);
                    springVisual.Play(evening ? art.springProcessingEvening : art.springProcessingDay, 4f, true);
                    break;
                case MachineState.Ready:
                    PlaceOverlay(springVisual, SpringReadyAt);
                    springVisual.Show(evening ? art.springReadyEvening : art.springReadyDay);
                    break;
                default:
                    PlaceOverlay(springVisual, SpringIdleAt);
                    springVisual.Play(evening ? art.springIdleEvening : art.springIdleDay, 4f, true);
                    break;
            }
        }
        if (tidal != null && tidalVisual != null && (tidal.State != tidalShown || lightingChanged))
        {
            tidalShown = tidal.State;
            switch (tidal.State)
            {
                case MachineState.Processing:
                    PlaceOverlay(tidalVisual, TidalProcessingAt);
                    tidalVisual.Play(evening ? art.tidalProcessingEvening : art.tidalProcessingDay, 4f, true);
                    break;
                case MachineState.Ready:
                    PlaceOverlay(tidalVisual, TidalReadyAt);
                    tidalVisual.Show(evening ? art.tidalReadyEvening : art.tidalReadyDay);
                    break;
                default:
                    PlaceOverlay(tidalVisual, TidalIdleAt);
                    tidalVisual.Play(evening ? art.tidalIdleEvening : art.tidalIdleDay, 4f, true);
                    break;
            }
        }
    }

    static void PlaceOverlay(SpriteAnimator overlay, Vector2 artTopLeft)
    {
        if (overlay != null) overlay.transform.position = Art(artTopLeft.x, artTopLeft.y);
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
        if (readyBadge != null)
        {
            if (readyBadge.activeSelf != ready) readyBadge.SetActive(ready);
            if (ready)
            {
                // Bouncing READY! chip, like the prototype's two-frame bounce.
                float bounce = Mathf.Abs(Mathf.Sin(Time.time * 6f)) * .06f;
                readyBadge.transform.localPosition = readyBadge.GetComponent<NamiBadgeAnchor>().basePosition + Vector3.up * bounce;
            }
        }
    }

    /// <summary>Places where Nami can stand to use a machine; the closest reachable one is chosen.</summary>
    public Vector3[] MachineApproachPoints(MachineController machine)
    {
        if (machine == null) return new Vector3[0];
        if (machine == spring)
            return new Vector3[] { Art(176, 72), Art(240, 72) };
        return new Vector3[] { Art(176, 104), Art(240, 104), Art(206, 128) };
    }

    public Vector3 DiscardApproachPoint => Art(250, 72);
    public Transform DiscardStationTransform => discardStation;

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
        rect.sizeDelta = new Vector2(width, 22f);
        var canvas = sign.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = SortLabels;
        var backing = sign.GetComponent<Image>();
        backing.color = new Color(.035f, .055f, .1f, .82f);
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
        text.fontSize = 13;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 3f;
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
        badge.AddComponent<NamiBadgeAnchor>().basePosition = badge.transform.localPosition;
        var rect = badge.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(112f, 25f);
        var canvas = badge.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = SortBadges;
        var background = badge.GetComponent<Image>();
        background.color = new Color(.12f, .65f, .28f, .98f);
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
        collider.size = new Vector2(.9f, .9f);
        collider.isTrigger = true;
        discardStation = station.transform;
        discardLabel = StationLabel("DISCARD", position + new Vector2(-.15f, -.55f), 90f, new Color(1f, .45f, .45f));
    }

    private void ConfigureMachine(MachineController machine, string label, Vector2 artMin, Vector2 artMax)
    {
        machine.name = label + " machine";
        Vector2 center = Art((artMin.x + artMax.x) * .5f, (artMin.y + artMax.y) * .5f);
        machine.transform.position = center;
        var collider = machine.GetComponent<BoxCollider2D>();
        if (collider == null) collider = machine.gameObject.AddComponent<BoxCollider2D>();
        collider.size = NamiArt.ArtSize(artMax.x - artMin.x, artMax.y - artMin.y);
        collider.isTrigger = false;
    }

    private void ArtBlocker(string label, float x0, float y0, float x1, float y1)
    {
        var blocker = new GameObject(label);
        blocker.transform.SetParent(transform, false);
        Vector2 center = Art((x0 + x1) * .5f, (y0 + y1) * .5f);
        blocker.transform.localPosition = new Vector3(center.x, center.y, 0f);
        blocker.AddComponent<BoxCollider2D>().size = NamiArt.ArtSize(x1 - x0, y1 - y0);
    }

    private SpriteRenderer Light(string label, Vector2 position, Color color)
    {
        var indicator = new GameObject(label);
        indicator.transform.SetParent(transform, false);
        indicator.transform.position = position;
        indicator.transform.localScale = new Vector3(.76f, .09f, 1f);
        var renderer = indicator.AddComponent<SpriteRenderer>();
        renderer.sprite = NamiArt.Solid;
        renderer.color = color;
        renderer.sortingOrder = SortLabels - 2;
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

public class NamiBadgeAnchor : MonoBehaviour { public Vector3 basePosition; }

/// <summary>
/// Character presentation: four-direction walks, breathing idles, carry poses, seated idles,
/// a contact shadow, pixel-grid snapping and y-sorting.
/// </summary>
public class NamiCharacterAnimation : MonoBehaviour
{
    public string characterFolder;
    public bool chooseCustomerCharacter;
    private SpriteRenderer visual, shadow, heldIcon;
    private Sprite[][] frames;
    private CustomerController customer;
    private PlayerMovement playerMovement;
    private Vector3 lastPosition;
    private int facing; // 0 down, 1 left, 2 right, 3 up
    private int customerVariant;
    private float animTime;
    private string customerName = "";
    private string currentClip = "";
    private float fade = 1f;

    public Sprite Portrait => chooseCustomerCharacter ? NamiWorld.CustomerPortraitFor(customerName) : NamiWorld.namiPortrait;
    public float Alpha { get => fade; set => fade = Mathf.Clamp01(value); }

    public static void Attach(GameObject target, string character, bool customer)
    {
        var animation = target.AddComponent<NamiCharacterAnimation>();
        animation.characterFolder = character;
        animation.chooseCustomerCharacter = customer;

        var shadowObject = new GameObject("Contact shadow", typeof(SpriteRenderer));
        shadowObject.transform.SetParent(target.transform, false);
        shadowObject.transform.localPosition = new Vector3(0f, .02f, 0f);
        animation.shadow = shadowObject.GetComponent<SpriteRenderer>();
        animation.shadow.sprite = NamiArt.Shadow;
        animation.shadow.sortingOrder = NamiWorld.SortShadow;

        var visualObject = new GameObject("Character visual", typeof(SpriteRenderer));
        visualObject.transform.SetParent(target.transform, false);
        animation.visual = visualObject.GetComponent<SpriteRenderer>();
        Sprite initial = customer ? NamiWorld.CustomerPortraitFor("") : NamiWorld.namiPortrait;
        if (initial == null)
            initial = NamiWorld.LoadSprite("NamiArt/Character Animation/" + character + "/Down/Walk_Down_1", 224f, new Vector2(.5f, .28f));
        animation.SetVisual(initial);

        if (!customer)
        {
            var held = new GameObject("Held item", typeof(SpriteRenderer));
            held.transform.SetParent(target.transform, false);
            held.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            animation.heldIcon = held.GetComponent<SpriteRenderer>();
            animation.heldIcon.sprite = NamiArt.Frames != null ? NamiArt.Frames.promptTicket : null;
            animation.heldIcon.sortingOrder = NamiWorld.SortLabels - 5;
            animation.heldIcon.enabled = false;
        }
    }

    public void SetCustomerIdentity(string name)
    {
        customerName = name ?? "";
        customerVariant = NamiWorld.CustomerVariantFor(customerName);
        FindParts();
        characterFolder = customerVariant == 0 ? "Blonde office Worker User" : "Cute Short Hair User";
        frames = null;
        if (visual != null) LoadFrames();
    }

    private void SetVisual(Sprite sprite)
    {
        if (visual == null || sprite == null) return;
        visual.sprite = sprite;
        // Sprites authored at 32 px/unit are drawn 1:1 with the room; legacy fallbacks are scaled to match.
        float ppu = sprite.pixelsPerUnit;
        visual.transform.localScale = Vector3.one * (ppu > 0f ? ppu / NamiArt.PixelsPerUnit : 1f);
    }

    /// <summary>Private references are not copied by Instantiate, so clones find their child renderers again.</summary>
    void FindParts()
    {
        if (visual == null) visual = transform.Find("Character visual")?.GetComponent<SpriteRenderer>();
        if (shadow == null) shadow = transform.Find("Contact shadow")?.GetComponent<SpriteRenderer>();
        if (heldIcon == null) heldIcon = transform.Find("Held item")?.GetComponent<SpriteRenderer>();
    }

    private void Awake() { FindParts(); }

    private void Start()
    {
        FindParts();
        customer = chooseCustomerCharacter ? GetComponent<CustomerController>() : null;
        playerMovement = chooseCustomerCharacter ? null : GetComponent<PlayerMovement>();
        if (frames == null) LoadFrames();
        lastPosition = transform.position;
        facing = chooseCustomerCharacter ? 1 : 0;
        SetVisual(frames[facing][0]);
    }

    private void LoadFrames()
    {
        frames = new Sprite[4][];
        var directions = new[] { "Down", "Left", "Right", "Up" };
        for (int direction = 0; direction < 4; direction++)
        {
            Sprite[] configured = chooseCustomerCharacter
                ? NamiWorld.CustomerWalkFramesFor(customerVariant)?[direction]
                : NamiWorld.namiWalkFrames != null && NamiWorld.namiWalkFrames.Length > direction
                    ? NamiWorld.namiWalkFrames[direction] : null;
            configured = NamiArt.Valid(configured);
            if (configured != null) { frames[direction] = configured; continue; }
            frames[direction] = new Sprite[6];
            for (int frame = 0; frame < 6; frame++)
                frames[direction][frame] = NamiWorld.LoadSprite("NamiArt/Character Animation/" + characterFolder + "/" + directions[direction] + "/Walk_" + directions[direction] + "_" + (frame + 1), 224f, new Vector2(.5f, .28f));
        }
    }

    void Play(string clip, Sprite[] sequence, float fps, bool flip)
    {
        if (clip != currentClip) { currentClip = clip; animTime = 0f; }
        animTime += Time.deltaTime;
        if (sequence == null || sequence.Length == 0) return;
        Sprite frame = sequence[Mathf.FloorToInt(animTime * fps) % sequence.Length];
        if (frame != null && visual.sprite != frame) SetVisual(frame);
        visual.flipX = flip;
    }

    private void LateUpdate()
    {
        if (frames == null || visual == null) return;
        Vector3 delta = transform.position - lastPosition;
        bool moving = delta.sqrMagnitude > .0000004f;
        if (moving) facing = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * .9f ? (delta.x > 0 ? 2 : 1) : (delta.y > 0 ? 3 : 0);
        NamiAnimationArt art = NamiArt.Frames;

        if (chooseCustomerCharacter)
        {
            bool seated = customer != null && customer.IsSeated;
            Sprite[] sit = NamiWorld.CustomerSitFramesFor(customerVariant);
            if (seated && sit != null) Play("sit", sit, 2.5f, false);
            else if (seated) Play("sit-static", new[] { Portrait }, 1f, false);
            else if (moving) Play("walk" + facing, frames[facing], 8f, false);
            else Play("stand" + facing, new[] { frames[facing][0] }, 1f, false);
        }
        else
        {
            PromptManager prompts = GameManager.Instance != null ? GameManager.Instance.prompts : null;
            bool carryingResult = prompts != null && prompts.IsHoldingResult;
            bool carryingPrompt = prompts != null && prompts.HeldCount > 0 && !carryingResult;
            if (moving) Play("walk" + facing, frames[facing], 8f, false);
            else if (carryingResult && NamiArt.Valid(art?.namiCarryResult) != null) Play("carry-result", art.namiCarryResult, 3f, false);
            else if (carryingPrompt && NamiArt.Valid(art?.namiCarryPrompt) != null) Play("carry-prompt", art.namiCarryPrompt, 3f, false);
            else if (facing == 0 && NamiArt.Valid(art?.namiIdleDown) != null) Play("idle-down", art.namiIdleDown, 3f, false);
            else if ((facing == 2 || facing == 1) && NamiArt.Valid(art?.namiIdleRight) != null) Play("idle-side", art.namiIdleRight, 3f, facing == 1);
            else Play("stand" + facing, new[] { frames[facing][0] }, 1f, false);

            if (heldIcon != null)
            {
                // While walking the carry poses are unavailable, so the held card floats above Nami.
                bool showIcon = moving && (carryingPrompt || carryingResult);
                heldIcon.enabled = showIcon;
                if (showIcon)
                {
                    heldIcon.color = carryingResult ? new Color(.55f, 1f, .95f, fade) : new Color(1f, 1f, 1f, fade);
                    heldIcon.transform.localPosition = new Vector3(0f, 1.12f + Mathf.Sin(Time.time * 10f) * .025f, 0f);
                }
            }
        }

        // Snap the drawn sprite to the 32 px grid so it lines up with the room's pixels.
        Vector3 world = transform.position;
        Vector3 snapped = new Vector3(Mathf.Round(world.x * NamiArt.PixelsPerUnit) / NamiArt.PixelsPerUnit,
            Mathf.Round(world.y * NamiArt.PixelsPerUnit) / NamiArt.PixelsPerUnit, world.z);
        visual.transform.localPosition = snapped - world;
        if (shadow != null) shadow.transform.localPosition = snapped - world + new Vector3(0f, .03f, 0f);

        visual.color = new Color(1f, 1f, 1f, fade);
        if (shadow != null)
        {
            shadow.color = new Color(1f, 1f, 1f, fade * (chooseCustomerCharacter && customer != null && customer.IsSeated ? .6f : 1f));
            shadow.sortingOrder = NamiWorld.SortShadow;
        }
        visual.sortingOrder = NamiWorld.SortCharacterBase - Mathf.RoundToInt(world.y * 10f);
        lastPosition = transform.position;
    }
}
