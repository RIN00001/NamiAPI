using System.Collections.Generic;
using UnityEngine;

/// <summary>Owns the facility's mix. All sources live with the current scene's Systems object.</summary>
[DisallowMultipleComponent]
public sealed class NamiAudio : MonoBehaviour
{
    const string EffectsKey = "Nami.Audio.Effects";
    const string RoomKey = "Nami.Audio.Ambience";
    const string MuteKey = "Nami.Audio.Muted";

    public int Effects { get; private set; }
    public int Ambience { get; private set; }
    public bool Muted { get; private set; }

    GameManager game;
    MachineController spring, tidal;
    PlayerMovement player;
    AudioSource effects, room, springMotor, tidalMotor;
    Dictionary<NamiCue, AudioClip> bank;
    int previousWater;
    bool leftStep;
    float stride;
    Vector3 lastPosition;

    public void Initialize(GameManager owner, MachineController light, MachineController heavy, PlayerMovement operatorPlayer)
    {
        game = owner;
        spring = light;
        tidal = heavy;
        player = operatorPlayer;
        lastPosition = player.transform.position;
        Effects = Mathf.Clamp(PlayerPrefs.GetInt(EffectsKey, 80), 0, 100);
        Ambience = Mathf.Clamp(PlayerPrefs.GetInt(RoomKey, 40), 0, 100);
        Muted = PlayerPrefs.GetInt(MuteKey, 0) != 0;

        bank = NamiSoundBank.Effects();
        effects = Source(null, 0);
        room = Source(NamiSoundBank.Motor("Ventilation", 83, .5f, 137), 0);
        springMotor = Source(NamiSoundBank.Motor("SPRING", 157, 5, 83), -.2f);
        tidalMotor = Source(NamiSoundBank.Motor("TIDAL", 92, 3, 171), .2f);
        ApplyVolumes();
        previousWater = game.resources.Water;
        game.resources.StatsChanged += WaterChanged;
        game.PhaseChanged += PhaseChanged;
    }

    AudioSource Source(AudioClip clip, float pan)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = clip != null;
        source.clip = clip;
        source.panStereo = pan;
        source.spatialBlend = 0;
        source.volume = 0;
        return source;
    }

    public void SetLevels(int effectsLevel, int roomLevel, bool muted)
    {
        Effects = Mathf.Clamp(effectsLevel, 0, 100);
        Ambience = Mathf.Clamp(roomLevel, 0, 100);
        Muted = muted;
        PlayerPrefs.SetInt(EffectsKey, Effects);
        PlayerPrefs.SetInt(RoomKey, Ambience);
        PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    void ApplyVolumes()
    {
        effects.volume = Muted ? 0 : Effects * .01f;
        if (effects.volume == 0) effects.Stop();
        if (Muted || Ambience == 0) Silence(room);
        if (Muted || Effects == 0) { Silence(springMotor); Silence(tidalMotor); }
    }

    static void Silence(AudioSource source)
    {
        source.volume = 0;
        source.Stop();
    }

    public void Play(NamiCue cue)
    {
        if (!isActiveAndEnabled || Muted || Effects == 0 || effects == null) return;
        effects.PlayOneShot(bank[cue]);
    }

    public void Tap() => Play(NamiCue.Tap);

    void WaterChanged(ResourceSnapshot stats)
    {
        int before = previousWater;
        previousWater = stats.water;
        // Only sound a downward crossing, never a UI refresh or a checkpoint restore.
        if (!game.IsGameplayActive || stats.water <= 0) return;
        if (before >= 30 && stats.water < 30) Play(NamiCue.Critical);
        else if (before >= 60 && stats.water < 60) Play(NamiCue.LowWater);
    }

    void PhaseChanged(GamePhase phase)
    {
        stride = 0f;
        previousWater = game.resources.Water;
        if (phase == GamePhase.ShiftSummary) Play(NamiCue.Summary);
        if (phase == GamePhase.Ending)
            Play(game.CurrentEnding == EndingType.BalancedFuture ? NamiCue.Summary :
                 game.CurrentEnding == EndingType.Drought ? NamiCue.Critical : NamiCue.Timeout);
    }

    static void Fade(AudioSource source, float target, float rate)
    {
        if (target > 0f && !source.isPlaying) source.Play();
        source.volume = Mathf.MoveTowards(source.volume, target, rate * Time.unscaledDeltaTime);
        if (source.volume == 0f && source.isPlaying) source.Stop();
    }

    void LateUpdate()
    {
        if (game == null || Muted) return;
        bool active = game.IsGameplayActive;
        bool light = active && spring.State == MachineState.Processing;
        bool heavy = active && tidal.State == MachineState.Processing;
        // The two jobs can overlap. Fade independently even when the pause menu stops game time.
        Fade(springMotor, light ? Effects * .0022f : 0, 2.4f);
        Fade(tidalMotor, heavy ? Effects * .0027f : 0, 2.4f);
        // As cooling water runs low, the fans have to work harder.
        float strain = game.Phase == GamePhase.Playing ? Mathf.InverseLerp(60, 0, game.resources.Water) : 0;
        room.pitch = Mathf.MoveTowards(room.pitch, 1f + .3f * strain, .25f * Time.unscaledDeltaTime);
        float fan = game.IsPaused ? .025f : active ? .13f + .05f * strain : .085f;
        if (game.Phase == GamePhase.Ending && game.CurrentEnding == EndingType.Drought) fan = 0f;
        Fade(room, Ambience * .01f * fan, .16f);

        Vector3 position = player.transform.position;
        float distance = Vector2.Distance(position, lastPosition);
        lastPosition = position;
        if (!active || !player.IsAutoWalking || distance > 1f) { stride = 0; return; }
        stride += distance;
        if (stride >= .88f)
        {
            stride -= .88f;
            leftStep = !leftStep;
            Play(leftStep ? NamiCue.FootLeft : NamiCue.FootRight);
        }
    }

    void OnDestroy()
    {
        if (game != null)
        {
            game.PhaseChanged -= PhaseChanged;
            if (game.resources != null) game.resources.StatsChanged -= WaterChanged;
        }
        if (bank != null) foreach (AudioClip clip in bank.Values) Destroy(clip);
        if (room != null) Destroy(room.clip);
        if (springMotor != null) Destroy(springMotor.clip);
        if (tidalMotor != null) Destroy(tidalMotor.clip);
    }
}
