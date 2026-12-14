using UnityEngine;

[CreateAssetMenu(menuName = "Game/Map Music")]
public class MapMusicLibrary : ScriptableObject
{
    [System.Serializable]
    public class Track
    {
        public AudioClip clip;
        public string title;
        public string chosenBy;
        [Range(0, 1)] public float volume = 0.22f;
    }
    public Track[] tracks = new Track[4];
}
