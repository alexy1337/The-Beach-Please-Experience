using UnityEngine;
using UnityEngine.Video;

// Umple ecranul cu o imagine de rezerva (gradient) cat timp nu are video.
// Cand pui un clip in VideoPlayer, la Play ruleaza video-ul.
// Se pune automat de StageRingWizard pe obiectele Video_Wings si Video_Ring.
[ExecuteAlways]
[RequireComponent(typeof(VideoPlayer))]
public class ScreenVideo : MonoBehaviour
{
    public Texture placeholder;

    void OnEnable()
    {
        var vp = GetComponent<VideoPlayer>();
        if (vp.targetTexture == null || placeholder == null) return;

        bool hasVideo = vp.clip != null || !string.IsNullOrEmpty(vp.url);
        if (!hasVideo || !Application.isPlaying)
            Graphics.Blit(placeholder, vp.targetTexture);
    }
}
