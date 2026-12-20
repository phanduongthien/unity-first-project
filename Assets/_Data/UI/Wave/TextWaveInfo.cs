using UnityEngine;

// Gan vao 1 TextMeshPro tren Canvas: hien "Man 2 - Quai con: 10" hoac "Nghi... chuan bi man 3"
public class TextWaveInfo : TextAbstract
{
    [SerializeField] protected EnemySpawning enemySpawning;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadEnemySpawning();
    }

    protected virtual void LoadEnemySpawning()
    {
        if (this.enemySpawning != null) return;
        this.enemySpawning = FindObjectOfType<EnemySpawning>();
    }

    protected virtual void FixedUpdate()
    {
        if (this.enemySpawning == null || this.textPro == null) return;
        int level = this.enemySpawning.CurrentLevel;
        bool isBoss = GameManager.HasInstance && GameManager.Instance.IsBossLevel(level);
        string man = "Man " + level + (isBoss ? " (BOSS)" : "");

        if (this.enemySpawning.IsWaveRunning)
            this.textPro.text = man + " - Quai con: " + this.enemySpawning.RemainingEnemies;
        else
            this.textPro.text = "Nghi " + Mathf.CeilToInt(this.enemySpawning.ShopTimeLeft) + "s... chuan bi " + man + " (P: Shop)";
    }
}
