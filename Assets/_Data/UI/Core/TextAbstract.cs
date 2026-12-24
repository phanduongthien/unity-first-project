using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public abstract class TextAbstract : SaiMonoBehaviour
{
    [SerializeField] protected TextMeshProUGUI textPro;
    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadTextPro();
        // Chu chi de nhin. De raycastTarget bat thi khung chu (ke ca luc trong) van chan chuot cua nut nam duoi
        if (this.textPro != null) this.textPro.raycastTarget = false;
    }
    protected virtual void LoadTextPro()
    {
        if (textPro != null) return;
        this.textPro = transform.GetComponent<TextMeshProUGUI>();
    }

    protected int shownNumber = -1;
    // Hien so co dau cham hang nghin: 100000 -> 100.000. So khong doi thi khong tao chuoi moi
    protected virtual void ShowNumber(int number)
    {
        if (number == this.shownNumber) return;
        this.shownNumber = number;
        this.textPro.text = number.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
    }

}
