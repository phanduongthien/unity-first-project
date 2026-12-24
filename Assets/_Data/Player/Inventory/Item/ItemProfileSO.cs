using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ItemProfile", menuName = "ScriptableObjects/ItemProfile", order =1)]
public class ItemProfileSO : ScriptableObject
{
    public ItemCode itemCode;
    public InvCodeName invCodeName;
    public string itemName;
    public bool isStackable = false;
    public Texture2D icon;          // anh hien trong tui do, de trong thi chi hien ten

    [Header("Chi dung cho binh mau, luu dan")]
    public int healAmount = 0;      // uong 1 binh hoi bao nhieu mau (luu dan de 0)
    public GameObject handModel;    // model cam tren tay luc uong, luc nem
    public float handScale = 1f;
}
