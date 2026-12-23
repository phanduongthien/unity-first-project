using System.Collections.Generic;
using UnityEngine;

// Phat 1 tieng skill tai 1 vi tri, chay toi da maxTime giay roi nho dan (file mp3 dai 4-8 giay, skill thi ngan).
// Am luong nhan voi thanh SFX trong SoundManager, nen chinh Setting la skill nho/to theo.
public class BossSound : MonoBehaviour
{
    protected const float fadeTime = 0.4f;
    protected static readonly List<BossSound> pool = new List<BossSound>();

    protected AudioSource source;
    protected float volume;
    protected float timeLeft;

    // File nhac dang tat Preload Audio Data nen phai nap truoc, khong thi lan ra chieu dau tien bi khung
    public static void Preload(AudioClip clip)
    {
        if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
    }

    public static void Play(AudioClip clip, Vector3 position, float volume, float maxTime, float startAt)
    {
        if (clip == null) return;
        Preload(clip);
        pool.RemoveAll(s => s == null);
        BossSound sound = pool.Find(s => !s.gameObject.activeSelf);
        if (sound == null)
        {
            sound = new GameObject("BossSound").AddComponent<BossSound>();
            sound.source = sound.gameObject.AddComponent<AudioSource>();
            sound.source.playOnAwake = false;
            sound.source.spatialBlend = 1f;  // am thanh 3D: nghe duoc huong
            sound.source.minDistance = 12f;  // trong 12m nghe ro 100%
            sound.source.maxDistance = 60f;
            pool.Add(sound);
        }
        sound.gameObject.SetActive(true);
        sound.transform.position = position;
        sound.volume = volume;
        sound.timeLeft = Mathf.Min(maxTime, clip.length - startAt);
        sound.source.clip = clip;
        sound.UpdateVolume();
        sound.source.Play();
        sound.source.time = Mathf.Clamp(startAt, 0f, clip.length * 0.9f);
    }

    // unscaledDeltaTime: luc thua Time.timeScale = 0, tieng van phai nho dan roi tat
    protected virtual void Update()
    {
        this.timeLeft -= Time.unscaledDeltaTime;
        this.UpdateVolume();
        if (this.timeLeft <= 0f) gameObject.SetActive(false);
    }

    protected virtual void UpdateVolume()
    {
        float sfx = SoundManager.HasInstance ? SoundManager.Instance.VolumeSfx : 1f;
        this.source.volume = sfx * this.volume * Mathf.Clamp01(this.timeLeft / fadeTime);
    }
}
