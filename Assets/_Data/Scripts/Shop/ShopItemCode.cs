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
    HealthPack = 6,     // tui mau: hoi mau player ngay
    InstantRevive = 7,  // hoi sinh ngay, khong phai cho

    // Tra bang Exp
    PlayerMaxHP = 20,   // player them mau toi da
    Armor = 21,         // giap: giam dame quai danh vao player
    Power = 22,         // suc manh: tang moi dame cua player
}
