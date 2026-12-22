using System;
using System.Collections.Generic;
using UnityEngine;

// Bo nao cua tran dau: dang o level may, dang danh hay dang mo shop, da thua chua.
// Cac he thong khac (UI, nhac, WaveManager...) nghe su kien OnStateChanged de tu doi theo.
public class GameManager : SaiSingleton<GameManager>
{
    [SerializeField] protected GameState state = GameState.Wave;
    public GameState State => state;

    [SerializeField] protected int level = 1;
    public int Level => level;

    [SerializeField] protected List<int> bossLevels = new List<int> { 3, 6, 8 };

    public bool IsGameOver => this.state == GameState.GameOver;

    // Bao cho ai dang nghe biet trang thai vua doi
    public event Action<GameState> OnStateChanged;

    protected override void Start()
    {
        base.Start();
        Time.timeScale = 1f;
        Debug.Log("GameManager: bat dau level " + this.level + ", trang thai " + this.state, gameObject);
    }

    public virtual bool IsBossLevel(int lv)
    {
        return this.bossLevels.Contains(lv);
    }

    // Level boss thu may trong list: level 3 -> 0, level 6 -> 1, level 8 -> 2. Khong phai level boss -> -1
    public virtual int GetBossIndex(int lv)
    {
        return this.bossLevels.IndexOf(lv);
    }

    public virtual void SetState(GameState newState)
    {
        if (this.state == newState) return;
        if (this.IsGameOver) return; // da thua thi khong doi trang thai nua
        this.state = newState;
        Debug.Log("GameManager: doi trang thai -> " + newState, gameObject);
        this.OnStateChanged?.Invoke(newState);
    }

    // Goi khi nha sap
    public virtual void TriggerGameOver()
    {
        if (this.IsGameOver) return;
        this.SetState(GameState.GameOver);
        Time.timeScale = 0f; // dung moi thu dang chay theo thoi gian
    }

    // WaveManager (giai doan 2) se goi khi danh xong 1 level
    public virtual void NextLevel()
    {
        if (this.IsGameOver) return;
        this.level++;
        Debug.Log("GameManager: len level " + this.level, gameObject);
    }
}
