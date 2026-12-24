using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Object "Weapons" trong tay phai: giu cac vu khi, chi hien 1 cai dang cam.
public class Weapon : SaiMonoBehaviour
{
    [SerializeField]protected List<WeaponAbstract> weapons = new List<WeaponAbstract>();
    protected WeaponAbstract current; // null = chua doi lan nao -> dung gay

    // Gay phep luon la vu khi dau tien
    public WeaponAbstract Wand => this.weapons.Count > 0 ? this.weapons[0] : null;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadWeapons();
    }
    protected virtual void LoadWeapons()
    {
        if (this.weapons.Count > 0)
        {
            return;
        }
        foreach (Transform child in transform)
        {
            WeaponAbstract weapon = child.GetComponent<WeaponAbstract>();
            if (weapon == null)
            {
                  continue;
            }
            this.weapons.Add(weapon);
        }
    }
    public virtual WeaponAbstract GetCurrentPoint()
    {
        if (this.current != null) return this.current;
        if (this.weapons.Count == 0)
        {
            Debug.LogError(transform.name + ": Chua co weapon nao trong list", gameObject);
            return null;
        }
        return this.weapons[0];
    }

    // Hien vu khi moi, an tat ca cai con lai
    public virtual void Equip(WeaponAbstract weapon)
    {
        if (weapon == null) return;
        if (!this.weapons.Contains(weapon)) this.weapons.Add(weapon);
        this.current = weapon;
        foreach (WeaponAbstract w in this.weapons) if (w != null) w.gameObject.SetActive(w == weapon);
    }
}
