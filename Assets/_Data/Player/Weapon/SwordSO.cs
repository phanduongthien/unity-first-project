using UnityEngine;

public enum SwordElement
{
    None = 0,
    Fire = 1,   // trung thi chay: mat them mau trong effectTime giay
    Ice = 2,    // trung thi di cham trong effectTime giay
}

// 1 cay kiem = 1 file .asset nam trong Resources/Swords.
// Chinh so trong file nay ngay luc dang Play cung duoc, tat Play so van con (khac voi chinh tren object trong scene).
[CreateAssetMenu(fileName = "Sword", menuName = "ScriptableObjects/Sword", order = 3)]
public class SwordSO : ScriptableObject
{
    public ItemCode itemCode;
    public SwordElement element = SwordElement.None;

    [Header("Dame")]
    public int damage = 8;                     // dame 1 nhat chem thuong, chua nang cap
    public float effectTime = 3f;              // chay / cham bao nhieu giay
    [Range(0f, 1f)] public float burnPercent = 0.3f;   // kiem lua: moi giay dot them bao nhieu phan dame cua nhat chem
    [Range(0f, 1f)] public float slowMul = 0.5f;       // kiem bang: quai con bao nhieu phan toc do
    [Range(0f, 1f)] public float slowMulBoss = 0.8f;   // boss cham it hon

    [Header("Cam trong tay")]
    public GameObject prefab;
    public float length = 1.3f;                // kiem dai bao nhieu met, tinh ca chuoi
    [Range(0f, 0.5f)] public float gripRatio = 0.15f;  // tay nam cho nao: 0 = cuoi chuoi, 0.5 = giua kiem
    public bool tipAtTop = true;               // mui kiem o phia +Y cua model. Kiem bi cam nguoc thi doi o nay
    public Vector3 extraPosition;              // chinh them bang tay neu chua vua
    public Vector3 extraRotation;

    [Header("Hieu ung")]
    public GameObject slashVfx;                // vet chem
    public GameObject impactVfx;               // ulti nua
    public GameObject multiSlashVfx;           // ulti day: nhieu vet chem
    public GameObject multiImpactVfx;          // ulti day: don cuoi
    public float vfxScale = 1f;
    [ColorUsage(false)] public Color vfxColor = Color.white;  // cho nao trong goi VFX mau tim thi doi thanh mau nay

    [Header("Skill Z X C V")]
    public GameObject waveVfx;                 // X: duong chem bay
    public GameObject explosionVfx;            // V: no lua
    public GameObject lightningVfx;            // V: set
    public AudioClip explosionSound;
    public float explosionSoundStart = 0.75f;  // file mp3 im lang luc dau
    public AudioClip lightningSound;

    [Header("Am thanh")]
    public AudioClip slashSound;
    public float soundStart = 2.5f;            // file mp3 im lang 2 giay dau nen phai bat dau tu giua
    public float soundTime = 0.7f;
    [Range(0f, 1f)] public float soundVolume = 0.8f;
}
