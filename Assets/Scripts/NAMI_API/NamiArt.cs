using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animation frames from the team's asset pack (Assets/NewAssets/NAMI_API_Unity_Assets).
/// Every world sprite uses 32 pixels per unit, the same pixel density as the office painting,
/// so characters, machines and the room share one pixel grid.
/// </summary>
[Serializable]
public class NamiAnimationArt
{
    [Header("Nami (player)")]
    public Sprite[] namiIdleDown;
    public Sprite[] namiIdleRight;
    public Sprite[] namiCarryPrompt;
    public Sprite[] namiCarryResult;

    [Header("Customers")]
    public Sprite[] blondeSitIdle;
    public Sprite[] pinkSitIdle;

    [Header("Machines (pivot top-left, drawn at painted art-pixel positions)")]
    public Sprite[] springIdleDay, springIdleEvening;
    public Sprite[] springProcessingDay, springProcessingEvening;
    public Sprite springReadyDay, springReadyEvening;
    public Sprite[] tidalIdleDay, tidalIdleEvening;
    public Sprite[] tidalProcessingDay, tidalProcessingEvening;
    public Sprite tidalReadyDay, tidalReadyEvening;

    [Header("Room")]
    public Sprite[] beltDay, beltEvening;
    public Sprite[] fabricatorDay, fabricatorEvening;
    public Sprite[] ambienceDay, ambienceEvening;
    public Sprite promptTicket;

    [Header("River panel and reactions")]
    public Sprite[] riverShimmer;
    public Sprite[] riverDust;
    public Sprite[] emoteHappy;
    public Sprite[] emoteDelighted;

    public bool HasMachineArt => springIdleDay != null && springIdleDay.Length > 0 && tidalIdleDay != null && tidalIdleDay.Length > 0;
}

public static class NamiArt
{
    public const float PixelsPerUnit = 32f;
    public static NamiAnimationArt Frames = new NamiAnimationArt();

    static Sprite shadow, solid, softGlow;

    /// <summary>Converts a position on the 288x288 office painting (top-left origin) to world units.</summary>
    public static Vector2 ArtToWorld(float x, float y) => new Vector2(x / PixelsPerUnit - 4.5f, 4.5f - y / PixelsPerUnit);

    public static Vector2 ArtSize(float width, float height) => new Vector2(width / PixelsPerUnit, height / PixelsPerUnit);

    /// <summary>Pixel-art ellipse used as a contact shadow under characters.</summary>
    public static Sprite Shadow
    {
        get
        {
            if (shadow != null) return shadow;
            const int w = 18, h = 7;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            float cx = (w - 1) * .5f, cy = (h - 1) * .5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / (w * .5f), dy = (y - cy) / (h * .5f);
                    float d = dx * dx + dy * dy;
                    byte alpha = d <= .45f ? (byte)110 : d <= 1f ? (byte)70 : (byte)0;
                    pixels[y * w + x] = new Color32(12, 18, 40, alpha);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            shadow = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), PixelsPerUnit);
            shadow.name = "NAMI contact shadow";
            return shadow;
        }
    }

    public static Sprite Solid
    {
        get
        {
            if (solid != null) return solid;
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply(false, true);
            solid = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            return solid;
        }
    }

    /// <summary>Soft radial gradient for highlights and the "ready" glow.</summary>
    public static Sprite SoftGlow
    {
        get
        {
            if (softGlow != null) return softGlow;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float c = (size - 1) * .5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Pow(1f - d, 2f)));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            softGlow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), PixelsPerUnit);
            return softGlow;
        }
    }

    /// <summary>Creates a child sprite drawn at a painted art-pixel position (top-left anchored sprites).</summary>
    public static SpriteAnimator Overlay(Transform parent, string name, float artX, float artY, Sprite[] frames, float fps, int sortingOrder)
    {
        var obj = new GameObject(name, typeof(SpriteRenderer));
        obj.transform.SetParent(parent, false);
        obj.transform.position = ArtToWorld(artX, artY);
        var renderer = obj.GetComponent<SpriteRenderer>();
        renderer.sortingOrder = sortingOrder;
        var animator = obj.AddComponent<SpriteAnimator>();
        animator.Play(frames, fps, true);
        return animator;
    }

    public static Sprite[] Valid(Sprite[] frames)
    {
        if (frames == null) return null;
        var list = new List<Sprite>(frames.Length);
        foreach (Sprite frame in frames) if (frame != null) list.Add(frame);
        return list.Count > 0 ? list.ToArray() : null;
    }

    public static float SmoothStep01(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    public static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}

/// <summary>Plays a sprite sequence on a SpriteRenderer or a UI Image. Uses game time unless told otherwise.</summary>
public class SpriteAnimator : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 8f;
    public bool loop = true;
    public bool unscaledTime;
    public bool Finished { get; private set; }
    SpriteRenderer spriteRenderer;
    Image image;
    float time;
    int lastFrame = -1;
    Action onFinished;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        image = GetComponent<Image>();
    }

    public void Play(Sprite[] sequence, float framesPerSecond, bool repeat, Action finished = null, bool restart = true)
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (image == null) image = GetComponent<Image>();
        bool same = sequence == frames;
        frames = NamiArt.Valid(sequence);
        fps = Mathf.Max(.1f, framesPerSecond);
        loop = repeat;
        onFinished = finished;
        if (!same || restart) { time = 0f; lastFrame = -1; Finished = false; }
        Apply(0);
    }

    public void Show(Sprite sprite)
    {
        frames = sprite != null ? new[] { sprite } : null;
        loop = true;
        Finished = false;
        lastFrame = -1;
        Apply(0);
    }

    void Update()
    {
        if (frames == null || frames.Length <= 1 || Finished) return;
        time += unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        int frame = Mathf.FloorToInt(time * fps);
        if (!loop && frame >= frames.Length)
        {
            Apply(frames.Length - 1);
            Finished = true;
            Action callback = onFinished;
            onFinished = null;
            callback?.Invoke();
            return;
        }
        Apply(frame % frames.Length);
    }

    void Apply(int frame)
    {
        if (frames == null || frames.Length == 0 || frame == lastFrame) return;
        lastFrame = frame;
        Sprite sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
        if (spriteRenderer != null) spriteRenderer.sprite = sprite;
        if (image != null) image.sprite = sprite;
    }
}

/// <summary>Small floating emote that hops above a character and fades away.</summary>
public class FloatingEmote : MonoBehaviour
{
    float age;
    float life = 1.8f;
    SpriteRenderer spriteRenderer;
    Vector3 start;

    public static void Spawn(Transform anchor, Sprite[] frames, float height)
    {
        frames = NamiArt.Valid(frames);
        if (anchor == null || frames == null) return;
        var obj = new GameObject("Reaction emote", typeof(SpriteRenderer));
        obj.transform.position = anchor.position + Vector3.up * height;
        var renderer = obj.GetComponent<SpriteRenderer>();
        renderer.sortingOrder = 400;
        obj.AddComponent<SpriteAnimator>().Play(frames, 8f, true);
        var emote = obj.AddComponent<FloatingEmote>();
        emote.spriteRenderer = renderer;
        emote.start = obj.transform.position;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position = start + Vector3.up * (age * .25f);
        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = age < life - .4f ? 1f : Mathf.Clamp01((life - age) / .4f);
            spriteRenderer.color = color;
        }
        if (age >= life) Destroy(gameObject);
    }
}
