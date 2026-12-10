using UnityEngine;

public enum ItemType { CONSUMABLE, EQUIPMENT }
public enum TargetType { SINGLE_ALLY, SELF }
public enum EffectType { HEAL_HP, UNLOCK_QTE, BUFF_ATK, HEAL_SP }

[System.Serializable]
public class Item
{
    public string itemId;
    public string name;
    public Sprite icon;
    public ItemType type;
    public int price;
    public TargetType targetType;
    public EffectType effectType;
    public float effectValue;
    public string description;
    public int count = 1; // Stok item yang dibawa ke battle
}