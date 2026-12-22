using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class SoundManager : SaiSingleton<SoundManager>
{
    [SerializeField] protected SoundName bgName = SoundName.DMC;
    [SerializeField] protected MusicCtrl bgMusic;
    [SerializeField] protected SoundSpawnerCtrl ctrl;
    public SoundSpawnerCtrl Ctrl => ctrl;

    [Range(0f, 1f)]
    [SerializeField] protected float volumeMusic = 0.695f;

    [Range(0f, 1f)]
    [SerializeField] protected float volumeSfx = 0.124f;
    public float VolumeMusic => volumeMusic; // cho Slider doc am luong luc vao game
    public float VolumeSfx => volumeSfx;
    [SerializeField] protected List<MusicCtrl> listMusic;
    [SerializeField] protected List<SFXCtrl> listSfx;

    // ===== Nhac nen theo trang thai tran dau (Phase 5) =====
    // Tu nap tu cac thu muc trong _Data/Audio (xem LoadMusicClips). Muon doi bai thi keo tha lai trong Inspector.
    [Header("Nhac nen theo level (tu nap tu _Data/Audio)")]
    [SerializeField] protected List<AudioClip> lobbyClips = new List<AudioClip>();    // OpeningUIMusic: sanh / menu (scene khong co GameManager)
    [SerializeField] protected List<AudioClip> fightingClips = new List<AudioClip>(); // FightingMusic: level thuong, moi level 1 bai
    [SerializeField] protected List<AudioClip> bossClips = new List<AudioClip>();     // BossFightMusic: boss thu 1, 2, 3 (level 3, 6, 8)
    [SerializeField] protected List<AudioClip> shopClips = new List<AudioClip>();     // ShoppingMusic: luc mo shop giua cac level
    [SerializeField] protected float fadeTime = 1.2f;            // thoi gian nho dan bai cu / to dan bai moi
    [Range(0f, 1f)]
    [SerializeField] protected float gameOverVolume = 0.35f;     // thua thi nhac nho lai

    [Header("Dang phat (chi de xem)")]
    [SerializeField] protected AudioClip currentClip;
    [SerializeField] protected AudioClip targetClip;
    [SerializeField] protected float fade = 1f;                  // 0..1, nhan voi volumeMusic

    protected const string audioFolder = "Assets/_Data/Audio/";

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    protected override void Start()
    {
        base.Start();
        this.StartMusicBackground(); // bat nhac nen khi vao game
    }

    // Moi frame xem dang o sanh / level / boss / shop de chon bai.
    // Dung "hoi lien tuc" thay vi nghe su kien vi SoundManager song qua nhieu scene (DontDestroyOnLoad),
    // con GameManager thi bi tao lai moi lan choi lai -> khong lo bi mat dang ky su kien.
    protected virtual void Update()
    {
        this.MusicByStateUpdating();
    }

    protected virtual void FixedUpdate()
    {
        //this.VolumeMusicUpdating();
        //this.VolumeSfxUpdating();
    }

    // Keo thanh Volume Music / Volume Sfx trong Inspector luc dang Play thi am luong doi ngay
    protected virtual void OnValidate()
    {
        if (!Application.isPlaying) return;
        if (this.listMusic != null) this.VolumeMusicUpdating(this.volumeMusic);
        if (this.listSfx != null) this.VolumeSfxUpdating(this.volumeSfx);
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadSoundSpawnerCtrl();
        this.LoadMusicClips();
    }

    protected virtual void LoadSoundSpawnerCtrl()
    {
        if (this.ctrl != null) return;
        this.ctrl = GameObject.FindAnyObjectByType<SoundSpawnerCtrl>();

    }

    // Chi chay trong Editor: list nao con trong thi lay het file nhac trong thu muc tuong ung, xep theo ten (A-Z).
    // FightingMusic co 6 bai = dung 6 level thuong 1, 2, 4, 5, 7, 9.
    // BossFightMusic: boss-level2 -> boss-level4 -> Final-boss (boss cuoi o level 8).
    protected virtual void LoadMusicClips()
    {
#if UNITY_EDITOR
        this.FillClips(this.lobbyClips, "OpeningUIMusic");
        this.FillClips(this.fightingClips, "FightingMusic");
        this.FillClips(this.bossClips, "BossFightMusic");
        this.FillClips(this.shopClips, "ShoppingMusic");
#endif
    }

#if UNITY_EDITOR
    protected virtual void FillClips(List<AudioClip> list, string folderName)
    {
        if (list.Count > 0) return;
        string folder = audioFolder + folderName;
        if (!AssetDatabase.IsValidFolder(folder)) return;

        List<string> paths = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            paths.Add(AssetDatabase.GUIDToAssetPath(guid));
        paths.Sort(System.StringComparer.OrdinalIgnoreCase);

        foreach (string path in paths)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null) list.Add(clip);
        }
        Debug.Log(transform.name + ": nap " + list.Count + " bai tu " + folder, gameObject);
    }

    // Chuot phai vao component SoundManager -> "Nap lai nhac tu _Data/Audio" (sau khi them/xoa file nhac)
    [ContextMenu("Nap lai nhac tu _Data/Audio")]
    protected virtual void ReloadMusicClips()
    {
        this.lobbyClips.Clear();
        this.fightingClips.Clear();
        this.bossClips.Clear();
        this.shopClips.Clear();
        this.LoadMusicClips();
        EditorUtility.SetDirty(this);
    }
#endif

    // ===== Chon bai theo trang thai =====

    protected virtual void MusicByStateUpdating()
    {
        if (!this.EnsureBgMusic()) return;

        AudioClip wanted = this.GetClipForState();
        if (wanted != null && wanted != this.targetClip) this.targetClip = wanted;

        this.FadeUpdating();
    }

    // Bai can phat luc nay. Tra ve null = giu nguyen bai dang phat.
    public virtual AudioClip GetClipForState()
    {
        if (!GameManager.HasInstance) return this.PickClip(this.lobbyClips, 0); // chua vao tran = sanh

        GameManager gm = GameManager.Instance;
        int level = gm.Level;
        switch (gm.State)
        {
            case GameState.BossWave:
                return this.PickClip(this.bossClips, this.CountBossLevelsBefore(level), true);
            case GameState.Wave:
                return this.PickClip(this.fightingClips, this.CountNormalLevelsBefore(level));
            case GameState.Shop:
                return this.PickClip(this.shopClips, level);
            default:
                return null; // GameOver: giu bai cu, chi nho lai (xem GetTargetFade)
        }
    }

    // Level thuong thu may (bo qua level boss): L1 -> 0, L2 -> 1, L4 -> 2, L5 -> 3, L7 -> 4, L9 -> 5...
    protected virtual int CountNormalLevelsBefore(int level)
    {
        int count = 0;
        for (int lv = 1; lv < level; lv++)
            if (!GameManager.Instance.IsBossLevel(lv)) count++;
        return count;
    }

    // Boss thu may: L3 -> 0, L6 -> 1, L8 -> 2
    protected virtual int CountBossLevelsBefore(int level)
    {
        int count = 0;
        for (int lv = 1; lv < level; lv++)
            if (GameManager.Instance.IsBossLevel(lv)) count++;
        return count;
    }

    // Het bai thi quay vong lai tu dau. Boss: het bai thi dung bai cuoi (Final-boss).
    protected virtual AudioClip PickClip(List<AudioClip> clips, int index, bool clampToLast = false)
    {
        if (clips == null || clips.Count == 0) return null;
        if (index < 0) index = 0;
        if (clampToLast) index = Mathf.Min(index, clips.Count - 1);
        else index %= clips.Count;
        return clips[index];
    }

    protected virtual float GetTargetFade()
    {
        if (GameManager.HasInstance && GameManager.Instance.IsGameOver) return this.gameOverVolume;
        return 1f;
    }

    // Doi bai: nho dan bai cu ve 0 -> doi clip -> to dan len.
    // Dung unscaledDeltaTime vi luc thua Time.timeScale = 0.
    protected virtual void FadeUpdating()
    {
        AudioSource source = this.bgMusic.AudioSource;
        if (source == null) return;

        float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, this.fadeTime);
        bool needSwap = this.targetClip != null && this.currentClip != this.targetClip;

        if (needSwap)
        {
            this.fade = Mathf.MoveTowards(this.fade, 0f, step);
            if (this.fade <= 0f || !source.isPlaying) this.SwapClip(source);
        }
        else
        {
            this.fade = Mathf.MoveTowards(this.fade, this.GetTargetFade(), step);
        }

        source.volume = this.volumeMusic * this.fade;
    }

    protected virtual void SwapClip(AudioSource source)
    {
        this.currentClip = this.targetClip;
        source.clip = this.currentClip;
        source.loop = true;
        source.time = 0f;
        if (source.gameObject.activeInHierarchy) source.Play(); // dang tat nhac (ToggleMusic) thi bat lai se tu phat
        Debug.Log("SoundManager: doi nhac -> " + this.currentClip.name, gameObject);
    }

    // Choi lai (load lai scene) thi SoundSpawner cu bi xoa kem bgMusic -> tao lai
    protected virtual bool EnsureBgMusic()
    {
        if (this.bgMusic != null) return true;
        this.listMusic.RemoveAll(m => m == null);
        this.listSfx.RemoveAll(s => s == null);
        if (this.ctrl == null) this.LoadSoundSpawnerCtrl();
        if (this.ctrl == null) return false;
        this.currentClip = null;
        this.StartMusicBackground();
        return this.bgMusic != null;
    }

    public virtual void StartMusicBackground()
    {
        if (this.bgMusic == null) this.bgMusic = this.CreateMusic(this.bgName);
        this.bgMusic.gameObject.SetActive(true);
        // Bai mac dinh cua prefab DMC dang phat -> ghi nhan de lan dau doi sang bai cua level cung fade muot
        if (this.currentClip == null) this.currentClip = this.bgMusic.AudioSource.clip;
    }

    public virtual void ToggleMusic()
    {
        if (this.bgMusic == null)
        {
            this.StartMusicBackground();
            return;
        }

        bool status = this.bgMusic.gameObject.activeSelf;
        this.bgMusic.gameObject.SetActive(!status);
    }

    public virtual MusicCtrl CreateMusic(SoundName soundName)
    {
        MusicCtrl soundPrefab = (MusicCtrl)this.ctrl.Prefabs.getByName(soundName.ToString());
        return this.CreateMusic(soundPrefab);
    }

    public virtual MusicCtrl CreateMusic(MusicCtrl musicPrefab)
    {
        MusicCtrl newMusic = (MusicCtrl)this.ctrl.Spawner.Spawn(musicPrefab, Vector3.zero);
        this.AddMusic(newMusic);
        return newMusic;
    }

    public virtual void AddMusic(MusicCtrl newMusic)
    {
        newMusic.AudioSource.volume = this.volumeMusic;
        if (this.listMusic.Contains(newMusic)) return;
        this.listMusic.Add(newMusic);
    }

    public virtual SFXCtrl CreateSfx(SoundName soundName)
    {
        SFXCtrl soundPrefab = (SFXCtrl)this.ctrl.Prefabs.getByName(soundName.ToString());
        return this.CreateSfx(soundPrefab);
    }

    public virtual SFXCtrl CreateSfx(SFXCtrl sfxPrefab)
    {
        SFXCtrl newSound = (SFXCtrl)this.ctrl.Spawner.Spawn(sfxPrefab, Vector3.zero);
        this.AddSfx(newSound);
        return newSound;
    }

    public virtual void AddSfx(SFXCtrl newSound)
    {
        newSound.AudioSource.volume = this.volumeSfx;
        if (this.listSfx.Contains(newSound)) return;
        this.listSfx.Add(newSound);
    }

    public virtual void VolumeMusicUpdating(float volume)
    {
        this.volumeMusic = volume;
        foreach (MusicCtrl musicCtrl in this.listMusic)
        {
            if (musicCtrl == null) continue;
            float mul = musicCtrl == this.bgMusic ? this.fade : 1f; // nhac nen dang fade thi giu ti le fade
            musicCtrl.AudioSource.volume = this.volumeMusic * mul;
        }
    }

    public virtual void VolumeSfxUpdating(float volume)
    {
        this.volumeSfx = volume;
        foreach (SFXCtrl sfxCtrl in this.listSfx)
        {
            if (sfxCtrl == null) continue;
            sfxCtrl.AudioSource.volume = this.volumeSfx;
        }
    }
}
