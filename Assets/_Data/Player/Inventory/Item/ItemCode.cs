using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ItemCode
{
    NoName = 0,
    Monies = 1,
    Wand = 2,
    Items = 3,
    Gold=4,
    WandEnergy=5,
    PlayerExp=6,

    // Vu khi cam tay (Wand o tren la mon nhat duoc de nang cap, khong phai cay gay)
    WeaponWand=10,
    SwordNormal=11,
    SwordFire=12,
    SwordIce=13,

    HealthPotion=20,     // binh mau nho, bam H de uong
    HealthPotionLarge=21, // binh mau lon

    Grenade=30,          // luu dan no, phim F
    StunGrenade=31       // luu dan choang, phim F
}
