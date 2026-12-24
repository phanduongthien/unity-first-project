using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Khoa chuot khi dang choi, hien chuot khi dang mo Tui do, Setting hoac thua game
public class HideMouse : MonoBehaviour
{
    protected bool isMouseShowing = true;

    void Start()
    {
        this.SetMouse(false);
    }

    // LateUpdate chay sau Update/LateUpdate cua InventoryUI, UISetting
    // nen luc nay trang thai mo/dong UI cua frame da xong
    void LateUpdate()
    {
        bool isGameOver = GameManager.HasInstance && GameManager.Instance.IsGameOver;
        bool isShopOpen = UIShop.HasInstance && UIShop.Instance.IsShow;
        bool anyUIOpen = InventoryUI.Instance.IsShow || UISetting.Instance.IsShow || isGameOver || isShopOpen || UpgradeBench.IsOpen;
        if (anyUIOpen == this.isMouseShowing) return; // khong doi thi khong set lai
        this.SetMouse(anyUIOpen);
    }

    protected virtual void SetMouse(bool show)
    {
        this.isMouseShowing = show;
        Cursor.visible = show;
        Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
    }
}
