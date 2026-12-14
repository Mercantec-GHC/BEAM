using UnityEngine;

// Reuses two channels so an impact doesn't cut off the swing that caused it.
public class FighterAudio : MonoBehaviour
{
    private AudioSource swing;
    private AudioSource hit;
    private CharacterRoster.Character character;
    private float swingEnd;
    private float hitEnd;
    private float swingVolume;
    private float hitVolume;

    private void Awake()
    {
        swing = CreateSource();
        hit = CreateSource();
    }

    private AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0;
        return source;
    }

    public void Configure(CharacterRoster.Character definition) { character = definition; }
    public void Swing()
    {
        if (character != null) Play(swing, character.swingSound, out swingEnd, out swingVolume);
    }
    public void Hit()
    {
        if (character != null) Play(hit, character.hitSound, out hitEnd, out hitVolume);
    }

    private static void Play(AudioSource source, CharacterRoster.SoundCue cue, out float end, out float volume)
    {
        end = 0;
        volume = 0;
        if (cue == null || cue.clip == null || cue.clip.length <= 0) return;
        source.Stop();
        source.clip = cue.clip;
        source.time = Mathf.Clamp(cue.startTime, 0, Mathf.Max(0, cue.clip.length - 0.01f));
        volume = Mathf.Clamp01(cue.volume);
        source.volume = volume;
        end = Time.unscaledTime + Mathf.Min(Mathf.Max(0.05f, cue.duration), cue.clip.length - source.time);
        source.Play();
    }

    private void Update()
    {
        FadeAndStop(swing, swingEnd, swingVolume);
        FadeAndStop(hit, hitEnd, hitVolume);
    }

    private static void FadeAndStop(AudioSource source, float end, float volume)
    {
        if (!source.isPlaying) return;
        float remaining = end - Time.unscaledTime;
        if (remaining <= 0) { source.Stop(); return; }
        source.volume = volume * Mathf.Clamp01(remaining / 0.05f);
    }

    private void OnDisable()
    {
        if (swing != null) swing.Stop();
        if (hit != null) hit.Stop();
    }
}
