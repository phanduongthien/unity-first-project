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
        // Dang mo shop thi chuot dung de bam nut, khong ngam ban
        if (UIShop.HasInstance && UIShop.Instance.IsShow) return false;
        return Input.GetMouseButton(1);
    }
}
