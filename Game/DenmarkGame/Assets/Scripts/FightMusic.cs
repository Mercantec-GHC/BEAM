using TMPro;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FightMusic : MonoBehaviour
{
    public MapMusicLibrary library;
    public TMP_Text creditText;
    private AudioSource source;
    private FightResult result;
    private float volume;
    private float endingAt = -1;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.loop = true;
    }

    private void Start()
    {
        result = FindAnyObjectByType<FightResult>();
        int map = MapSelection.SelectedMap;
        if (library == null || library.tracks == null || map < 0 || map >= library.tracks.Length)
        {
            Debug.LogError("FightMusic: the saved map music library is missing. Run Tools > Game > Set Up Map Music in Edit Mode and save the fighting scene.", this);
            return;
        }
        MapMusicLibrary.Track track = library.tracks[map];
        if (track == null || track.clip == null)
        {
            Debug.LogError("FightMusic: no soundtrack assigned for map " + (map + 1), this);
            return;
        }
        if (creditText != null) creditText.text = track.title + "\nChosen by " + track.chosenBy;
        volume = Mathf.Clamp01(track.volume);
        source.clip = track.clip;
        source.volume = 0;
        source.Play();
    }

    private void Update()
    {
        if (source.clip == null) return;
        if (result != null && result.IsFinished && endingAt < 0) endingAt = Time.unscaledTime;
        if (endingAt >= 0)
        {
            source.volume = volume * (1 - Mathf.Clamp01((Time.unscaledTime - endingAt) / 0.6f));
            if (Time.unscaledTime - endingAt >= 0.6f) source.Stop();
        }
        else source.volume = Mathf.MoveTowards(source.volume, volume, volume * Time.unscaledDeltaTime / 0.4f);
    }

    private void OnDisable() { if (source != null) source.Stop(); }
}
