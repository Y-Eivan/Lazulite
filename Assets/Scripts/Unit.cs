using UnityEngine;

public class Unit : MonoBehaviour
{
    public string unitName;
    public int maxHp = 100;
    public int currentHp = 100;
    public int maxSp = 50;
    public int currentSp = 50;
    public int attack = 15; // Added attack stat
    public bool isDowned = false;

    public bool TakeDamage(int damage)
    {
        currentHp -= damage;
        if (currentHp <= 0)
        {
            currentHp = 0;
            isDowned = true;
        }
        return isDowned;
    }

    // Added Heal method
    public void Heal(int amount)
    {
        currentHp = Mathf.Min(maxHp, currentHp + amount);
        if (currentHp > 0)
        {
            isDowned = false; // Revives unit if healed from 0 HP
        }
    }
}