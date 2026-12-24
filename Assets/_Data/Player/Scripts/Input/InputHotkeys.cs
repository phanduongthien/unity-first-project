using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Noi duy nhat doc phim tat (hotkey). Cac script khac chi hoi "frame nay co bam khong?"
public class InputHotkeys : SaiSingleton<InputHotkeys>
{
    [SerializeField] protected KeyCode inventoryKey = KeyCode.Tab;    // doi phim trong Inspector neu muon
    [SerializeField] protected KeyCode settingKey = KeyCode.Escape;
    [SerializeField] protected KeyCode shopPanelKey = KeyCode.E; // dung trong Shop/Gara: dong, mo lai bang mua do
    [SerializeField] protected KeyCode reviveKey = KeyCode.R;    // dang chet: tra vang de hoi sinh ngay
    public KeyCode ShopPanelKey => shopPanelKey;
    public virtual bool IsInteractHeld() => Input.GetKey(this.shopPanelKey); // giu E: lay hang tren ke, tra tien
    public KeyCode ReviveKey => reviveKey;
    public virtual bool IsReviveDown() => Input.GetKeyDown(this.reviveKey);

    protected bool isToogleInventoryUI = false;
    public bool IsToogleInventoryUI => isToogleInventoryUI;

    protected bool isToogleSettingUI = false;
    public bool IsToogleSettingUI => isToogleSettingUI;

    protected bool isToogleShopUI = false;
    public bool IsToogleShopUI => isToogleShopUI;

    // Vu khi thu may trong tui vua duoc bam: phim 1 -> 0, phim 2 -> 1... Khong bam = -1
    [SerializeField] protected int maxWeaponSlot = 9;
    protected int weaponSlot = -1;
    public int WeaponSlot => weaponSlot;

    [SerializeField] protected KeyCode healKey = KeyCode.H; // uong tui mau
    public virtual bool IsHealDown() => Input.GetKeyDown(this.healKey);

    [SerializeField] protected KeyCode throwKey = KeyCode.F; // cam luu dan len / cat di
    public virtual bool IsGrenadeDown() => Input.GetKeyDown(this.throwKey);
    public virtual float GetScroll() => Input.mouseScrollDelta.y;

    // Skill kiem: 0 = Z, 1 = X, 2 = C, 3 = V. Doi phim trong Inspector neu muon
    [SerializeField] protected KeyCode[] skillKeys = { KeyCode.Z, KeyCode.X, KeyCode.C, KeyCode.V };
    public int SkillCount => skillKeys.Length;

    public virtual bool IsSkillDown(int index)
    {
        return index < this.skillKeys.Length && Input.GetKeyDown(this.skillKeys[index]);
    }
    public virtual bool IsSkillHeld(int index)
    {
        return index < this.skillKeys.Length && Input.GetKey(this.skillKeys[index]);
    }
    public virtual string GetSkillKeyName(int index)
    {
        return index < this.skillKeys.Length ? this.skillKeys[index].ToString() : "";
    }

    protected virtual void Update()
    {
        this.ChooseWeapon();
        this.OpenInventory();
        this.OpenSetting();
        this.OpenShop();
    }

    protected virtual void ChooseWeapon()
    {
        this.weaponSlot = -1;
        for (int i = 0; i < this.maxWeaponSlot; i++)
        {
            // Hang phim so tren ban phim, hoac ban phim so ben phai
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) this.weaponSlot = i;
        }
    }

    protected virtual void OpenShop()
    {
        this.isToogleShopUI = Input.GetKeyDown(this.shopPanelKey);
    }

    protected virtual void OpenInventory()
    {
        // GetKeyDown: chi true dung 1 frame luc vua an phim xuong
        this.isToogleInventoryUI = Input.GetKeyDown(this.inventoryKey);
    }

    protected virtual void OpenSetting()
    {
        this.isToogleSettingUI = Input.GetKeyDown(this.settingKey);
    }
}
