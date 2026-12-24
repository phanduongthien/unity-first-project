// Ma cua tung mon trong shop. ShopManager.Apply() doc ma nay de biet mua xong thi lam gi.
// Them mon moi: them ma o day + 1 case trong ShopManager.CanApply/Apply + 1 file ShopItemSO.
public enum ShopItemCode
{
    NoName = 0,

    // Tra bang Vang
    HouseMaxHP = 1,     // nha them mau toi da (va hoi luon phan vua them)
    HouseRepair = 2,    // sua nha: hoi mau nha
    WandDamage = 3,     // dame gay phep (light + heavy + vung dot)
    GunDamage = 4,      // dame sung may cua thap
    Stun = 5,           // heavy attack choang lau hon
    HealthPack = 6,     // binh mau nho: mua xong nam trong tui do, bam H de uong
    InstantRevive = 7,  // hoi sinh ngay, khong phai cho
    HealthPackLarge = 8, // binh mau lon
    Grenade = 9,        // luu dan no, phim F
    GrenadeAim = 11,    // tia ngam luu dan, chi mua 1 lan
    StunGrenade = 10,   // luu dan choang, phim F

    // Kiem - tra bang Vang
    SwordNormal = 30,       // mua kiem (moi cay chi mua 1 lan)
    SwordFire = 31,
    SwordIce = 32,
    SwordNormalDamage = 33, // dame nang rieng tung cay
    SwordFireDamage = 34,
    SwordIceDamage = 35,
    SwordSpeed = 36,        // toc do chem: chung cho ca 3 cay

    // Tra bang Exp
    PlayerMaxHP = 20,   // player them mau toi da
    Armor = 21,         // giap: giam dame quai danh vao player
    Power = 22,         // suc manh: tang moi dame cua player
}
