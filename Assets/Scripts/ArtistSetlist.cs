using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

// Setlistul unui artist: numele lui si piesele, in ordinea in care le canta.
// Se creeaza din Project: click dreapta > Create > Beach Please > Artist Setlist.
// Ca sa schimbi ordinea, trage piesele in lista din Inspector.
[CreateAssetMenu(menuName = "Beach Please/Artist Setlist", fileName = "Setlist_Artist")]
public class ArtistSetlist : ScriptableObject
{
    public string artistName;
    public List<VideoClip> songs = new List<VideoClip>();
}
