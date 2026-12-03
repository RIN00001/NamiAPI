using System.Collections.Generic;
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
    private SpriteRenderer springLight;
    private SpriteRenderer tidalLight;
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
    private static Sprite solid;

    public static NamiWorld Build(Transform worldRoot, PlayerMovement player, CustomerSpawner spawner,
        MachineController spring, MachineController tidal)
    {
        var world = worldRoot.gameObject.AddComponent<NamiWorld>();
        world.spring = spring;
        world.tidal = tidal;
        world.DaySprite = LoadSprite("NamiArt/background/environment_day", 32f, new Vector2(.5f, .5f));
        world.EveningSprite = LoadSprite("NamiArt/background/environment_evening", 32f, new Vector2(.5f, .5f));
        var room = new GameObject("Room artwork — original 288px environment");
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
        world.Blocker("Horizontal counter", -.35f, .25f, 6.3f, .36f);
        world.Blocker("Left workstation", -1.85f, 1.75f, 1.1f, 1.9f);
        world.Blocker("Lower left desk", -1.9f, -1.62f, 1.05f, .7f);
        world.Blocker("Lower right desk", 2.15f, -1.62f, 1.05f, .7f);
        world.Blocker("Lower left chair", -2.05f, -3.23f, .65f, .8f);
        world.Blocker("Lower right chair", 2.15f, -3.23f, .65f, .8f);
        world.Blocker("Left partition", -.62f, -2.2f, .22f, 1.9f);
        world.Blocker("Right partition", .53f, -2.2f, .22f, 1.9f);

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
        world.springLight = world.Light("SPRING indicator", new Vector2(1.95f, 1.76f), new Color(.3f, .9f, .85f));
        world.tidalLight = world.Light("TIDAL indicator", new Vector2(1.95f, .78f), new Color(.65f, .5f, 1f));
        world.StationLabel("SPRING", new Vector2(3.28f, 2.16f), 90f, new Color(.5f, 1f, .9f));
        world.StationLabel("TIDAL", new Vector2(3.28f, 1.18f), 90f, new Color(.8f, .7f, 1f));
        world.StationLabel("INTAKE / DISPATCH", new Vector2(.15f, .32f), 180f, new Color(1f, .87f, .5f));

        spawner.spawnPoint = world.Point("Customer entrance", new Vector2(3.7f, .8f));
        spawner.waitingPoint = world.Point("Customer waiting point", new Vector2(.25f, .78f));
        world.DispatchPoint = world.Point("Dispatch point", new Vector2(.25f, .78f));
        var template = new GameObject("Customer template (inactive)");
        template.SetActive(false);
        template.transform.SetParent(worldRoot, false);
        var customer = template.AddComponent<CustomerController>();
        var customerCollider = template.AddComponent<CircleCollider2D>();
        customerCollider.radius = .24f;
        customerCollider.offset = new Vector2(0f, .18f);
        customerCollider.isTrigger = true;
        NamiCharacterAnimation.Attach(template, "Blonde office Worker User", true);
        spawner.customerPrefab = customer;
        spawner.intervalBetweenCustomers = 1.2f;
        return world;
    }

    private void Update()
    {
        UpdateLight(springLight, spring, new Color(.3f, .9f, .85f));
        UpdateLight(tidalLight, tidal, new Color(.65f, .5f, 1f));
    }

    private static void UpdateLight(SpriteRenderer light, MachineController machine, Color idle)
    {
        if (light == null || machine == null) return;
        light.color = machine.State == MachineState.Ready ? new Color(.65f, 1f, .4f) : idle;
        float width = machine.State == MachineState.Processing ? Mathf.Max(.05f, machine.Progress) : 1f;
        light.transform.localScale = new Vector3(.72f * width, .055f, 1f);
    }

    private Transform Point(string label, Vector2 position)
    {
        var point = new GameObject(label).transform;
        point.SetParent(transform, false);
        point.position = position;
        return point;
    }

    private void StationLabel(string title, Vector2 position, float width, Color ink)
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
        backing.raycastTarget = false;
        var letters = new GameObject("Station name", typeof(RectTransform), typeof(Text));
        letters.transform.SetParent(sign.transform, false);
        var textRect = letters.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var text = letters.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = title;
        text.fontSize = 14;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = ink;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private void ConfigureMachine(MachineController machine, string label, Vector2 position)
    {
        machine.name = label + " machine";
        machine.transform.position = position;
        var collider = machine.GetComponent<BoxCollider2D>();
        if (collider == null) collider = machine.gameObject.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(1.15f, .65f);
        collider.isTrigger = false;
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
        indicator.transform.localScale = new Vector3(.72f, .055f, 1f);
        var renderer = indicator.AddComponent<SpriteRenderer>();
        renderer.sprite = solid;
        renderer.color = color;
        renderer.sortingOrder = 4;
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

/// <summary>Four directional six-frame animation without changing the supplied source images.</summary>
public class NamiCharacterAnimation : MonoBehaviour
{
    public string characterFolder;
    public bool chooseCustomerCharacter;
    private SpriteRenderer visual;
    private Sprite[][] frames;
    private Vector3 lastPosition;
    private int facing;
    private float walkTime;
    private static int nextCustomer;

    public static void Attach(GameObject target, string character, bool customer)
    {
        var animation = target.AddComponent<NamiCharacterAnimation>();
        animation.characterFolder = character;
        animation.chooseCustomerCharacter = customer;
        animation.visual = target.GetComponent<SpriteRenderer>();
        if (animation.visual == null) animation.visual = target.AddComponent<SpriteRenderer>();
        animation.visual.sprite = NamiWorld.LoadSprite("NamiArt/Character Animation/" + character + "/Down/Walk_Down_1", 224f, new Vector2(.5f, .28f));
        animation.visual.sortingOrder = 20;
    }

    private void Start()
    {
        if (chooseCustomerCharacter)
            characterFolder = (nextCustomer++ % 2 == 0) ? "Blonde office Worker User" : "Sporty Ponytail User";
        visual = GetComponent<SpriteRenderer>();
        frames = new Sprite[4][];
        var directions = new[] { "Down", "Left", "Right", "Up" };
        for (int direction = 0; direction < 4; direction++)
        {
            frames[direction] = new Sprite[6];
            for (int frame = 0; frame < 6; frame++)
                frames[direction][frame] = NamiWorld.LoadSprite("NamiArt/Character Animation/" + characterFolder + "/" + directions[direction] + "/Walk_" + directions[direction] + "_" + (frame + 1), 224f, new Vector2(.5f, .28f));
        }
        lastPosition = transform.position;
        visual.sprite = frames[0][0];
    }

    private void LateUpdate()
    {
        if (frames == null) return;
        Vector3 delta = transform.position - lastPosition;
        bool moving = delta.sqrMagnitude > .000001f;
        if (moving)
        {
            facing = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x > 0 ? 2 : 1) : (delta.y > 0 ? 3 : 0);
            walkTime += Time.deltaTime;
        }
        else walkTime = 0f;
        visual.sprite = frames[facing][moving ? (int)(walkTime * 9f) % 6 : 0];
        visual.sortingOrder = 30 - Mathf.RoundToInt(transform.position.y * 4f);
        lastPosition = transform.position;
    }
}
