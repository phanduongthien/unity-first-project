using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InputManager : SaiSingleton<InputManager>
{
    protected bool isAiming=false;
    [SerializeField] protected float attackLightLimit = 1f; // giu chuot trai lau hon so giay nay thi la heavy
    protected float attackHold = 0f;
    protected bool isAttackHeavy = false;
    protected bool isAttackLight = false;

    // Tu tao InputManager neu trong scene chua co
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    protected static void AutoCreate()
    {
        if (FindAnyObjectByType<InputManager>() != null) return;
        new GameObject("InputManager").AddComponent<InputManager>();
    }
    protected virtual void CheckAttacking()
    {
        // Mỗi frame đặt lại trước, tránh giá trị cũ còn sót
        this.isAttackLight = false;
        this.isAttackHeavy = false;

        if (!this.IsAiming())
        {
            this.attackHold = 0f; // bỏ nhắm thì huỷ lượt đang gồng
            return;
        }

        if (Input.GetMouseButton(0)) this.attackHold += Time.deltaTime;

        if (Input.GetMouseButtonUp(0))
        {
            // Tha chuot: giu ngan = light, giu >= attackLightLimit = heavy (chi ban 1 lan)
            this.isAttackLight = this.attackHold < this.attackLightLimit;
            this.isAttackHeavy = this.attackHold >= this.attackLightLimit;
            Debug.Log("Tha chuot trai: giu " + this.attackHold.ToString("0.00") + "s -> " + (this.isAttackHeavy ? "HEAVY" : "LIGHT"));
            this.attackHold = 0f;
        }
    }
    protected virtual void Update()
    {
       // this.CheckAttackLight();   // chạy trước, không kiểm tra IsAiming
        this.CheckAttacking();
    }

 /*   protected virtual void CheckAttackLight()
    {
        this.isAttackLight = Input.GetMouseButtonUp(0);
    }*/
    public virtual bool IsAttackLight()
    {
        return this.isAttackLight;
    }
    public virtual bool IsAttackHeavy()
    {
        return this.isAttackHeavy;
    }
    public bool IsAiming()
    {
        // Player dang cho hoi sinh thi khong ngam, khong ban
        if (PlayerCtrl.HasInstance && PlayerCtrl.Instance.IsDead) return false;
        // Dang uong mau, cam luu dan thi khong ngam
        if (this.IsHoldingGrenade()) return false;
        if (PlayerPotion.HasInstance && PlayerPotion.Instance.IsDrinking) return false;
        // Dang mo shop thi chuot dung de bam nut, khong ngam ban
        if (UIShop.HasInstance && UIShop.Instance.IsShow) return false;
        if (UpgradeBench.IsOpen) return false;
        // Dang cam kiem thi chuot phai la gong ulti, khong phai ngam gay
        if (WeaponSwitcher.HasInstance && WeaponSwitcher.Instance.IsHoldingSword) return false;
        return Input.GetMouseButton(1);
    }

    protected virtual bool IsHoldingGrenade()
    {
        return PlayerGrenade.HasInstance && PlayerGrenade.Instance.IsUsingMouse;
    }

    // Dang cam luu dan: giu chuot phai = ngam, bam chuot trai = nem (PlayerGrenade doc 3 ham nay)
    public virtual bool IsGrenadeAim() => Input.GetMouseButton(1);
    public virtual bool IsGrenadeThrowDown() => Input.GetMouseButtonDown(0);
    public virtual bool IsGrenadeThrowHeld() => Input.GetMouseButton(0);

    // Dang mo bang nao do thi chuot dung de bam nut, khong danh
    public virtual bool IsUIOpen()
    {
        if (UIShop.HasInstance && UIShop.Instance.IsShow) return true;
        if (UpgradeBench.IsOpen) return true;
        if (InventoryUI.HasInstance && InventoryUI.Instance.IsShow) return true;
        if (UISetting.HasInstance && UISetting.Instance.IsShow) return true;
        return GameManager.HasInstance && GameManager.Instance.IsGameOver;
    }

    // Kiem: bam chuot trai = chem, giu chuot phai = gong ulti (AttackSword doc 2 ham nay)
    public virtual bool IsSwordSlash()
    {
        return !this.IsUIOpen() && !this.IsHoldingGrenade() && Input.GetMouseButtonDown(0);
    }
    public virtual bool IsSwordCharge()
    {
        return !this.IsUIOpen() && !this.IsHoldingGrenade() && Input.GetMouseButton(1);
    }
}
