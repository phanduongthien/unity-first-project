using UnityEngine;

// Nut "Danh tiep": bat dau dot quai moi ngay, khong cho het gio nghi.
public class BtnNextWave : ButtonAbstract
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
        this.enemySpawning = FindAnyObjectByType<EnemySpawning>();
    }

    protected virtual void Update()
    {
        // Dang co quai thi nut mo di
        if (this.button != null && this.enemySpawning != null)
            this.button.interactable = !this.enemySpawning.IsWaveRunning;
    }

    protected override void OnClick()
    {
        if (this.enemySpawning == null) return;
        this.enemySpawning.StartNextWaveNow();
    }
}
