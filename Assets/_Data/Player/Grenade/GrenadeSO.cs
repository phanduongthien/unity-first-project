using UnityEngine;

// Thong so 1 loai luu dan, nam trong thu muc Resources/Grenades. Model lay tu ItemProfile cung itemCode.
[CreateAssetMenu(fileName = "Grenade", menuName = "ScriptableObjects/Grenade", order = 4)]
public class GrenadeSO : ScriptableObject
{
    public ItemCode itemCode = ItemCode.Grenade;

    public string displayName;       // ten hien canh hinh, viet khong dau
    public Texture2D icon;           // hinh o goc duoi phai man hinh

    [Header("Vu no")]
    public float fuseTime = 4.5f;    // rut chot xong bao lau thi no
    public int damage = 40;          // o giua vu no. Ra toi mep con mot nua
    public float radius = 5f;
    public int selfDamage = 40;      // giu lau qua, no ngay tren tay thi player mat bao nhieu mau
    public float stunTime = 0f;      // quai trong vu no dung yen bao lau, 0 = khong choang

    [Header("Hieu ung")]
    public GameObject vfx;
    public float vfxScale = 1f;
    public float vfxHeight = 0f;     // dat hieu ung cao hon mat dat bao nhieu
    public float vfxTime = 1f;
    public Color lightColor = Color.white;

    [Header("Tieng no")]
    public AudioClip sound;
    public float soundStart = 0f;    // bo doan im lang o dau file
    public float soundTime = 2.5f;
    [Range(0f, 1f)] public float soundVolume = 1f;
}
