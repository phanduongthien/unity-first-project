using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bang "Thua". Can 1 object con ten "ShowHide" chua noi dung bang (hinh nen, chu...).
// Trong ShowHide co 1 Text (TMP) thi script tu dien chu thua vao.
public class UIGameOver : SaiSingleton<UIGameOver>
{
    protected bool isShow = true;
    public bool IsShow => isShow;

    [SerializeField] protected Transform showHide;
    [SerializeField] protected TextMeshProUGUI textGameOver;
    // Font mac dinh cua TMP khong co dau tieng Viet, nen de khong dau. Doi font co tieng Viet thi viet co dau duoc.
    [SerializeField] protected string message = "BAN THUA ROI!\nNha da sap o man {0}";

    // Hinh nen bang thua: moi lan thua chon ngau nhien 1 hinh trong list nay
    [SerializeField] protected RawImage background;
    [SerializeField] protected List<Texture> backgroundImages = new List<Texture>();

    protected override void Start()
    {
        base.Start();
        this.Hide();
        if (GameManager.HasInstance) GameManager.Instance.OnStateChanged += this.OnGameStateChanged;
    }

    protected virtual void OnDestroy()
    {
        if (GameManager.HasInstance) GameManager.Instance.OnStateChanged -= this.OnGameStateChanged;
    }

    protected virtual void OnGameStateChanged(GameState state)
    {
        if (state == GameState.GameOver) this.Show();
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadShowHide();
        this.LoadTextGameOver();
        this.LoadBackground();
    }

    protected virtual void LoadBackground()
    {
        if (this.background != null) return;
        this.background = GetComponentInChildren<RawImage>(true);
    }

    protected virtual void RandomBackground()
    {
        if (this.background == null)
        {
            Debug.LogWarning(transform.name + ": chua co RawImage Background", gameObject);
            return;
        }
        int count = this.backgroundImages.Count;
        if (count == 0) return;

        // Nho hinh lan thua truoc (luu qua cac lan Play) de lan nay chon hinh khac
        int lastIndex = PlayerPrefs.GetInt("GameOverLastImage", -1);
        int index = Random.Range(0, count);
        if (count > 1 && index == lastIndex) index = (index + Random.Range(1, count)) % count;
        PlayerPrefs.SetInt("GameOverLastImage", index);

        Texture image = this.backgroundImages[index];
        if (image != null) this.background.texture = image;
        Debug.Log(transform.name + ": hinh thua so " + index + " = " + (image != null ? image.name : "null"), gameObject);
    }

    protected virtual void LoadShowHide()
    {
        if (this.showHide != null) return;
        this.showHide = transform.Find("ShowHide");
        if (this.showHide == null) Debug.LogError(transform.name + ": thieu object con ShowHide", gameObject);
    }

    protected virtual void LoadTextGameOver()
    {
        if (this.textGameOver != null) return;
        this.textGameOver = GetComponentInChildren<TextMeshProUGUI>(true); // true: tim ca object dang tat
    }

    public virtual void Show()
    {
        this.isShow = true;
        // Canvas ve tu tren xuong duoi trong Hierarchy, con cuoi cung nam tren het
        // -> bang thua che thanh mau boss, chu hoi sinh, shop...
        transform.SetAsLastSibling();
        if (this.showHide != null) this.showHide.gameObject.SetActive(true);
        this.RandomBackground();
        this.UpdateText();
    }

    public virtual void Hide()
    {
        this.isShow = false;
        if (this.showHide != null) this.showHide.gameObject.SetActive(false);
    }

    protected virtual void UpdateText()
    {
        if (this.textGameOver == null)
        {
            Debug.LogWarning(transform.name + ": chua co Text (TMP) trong ShowHide nen khong hien chu thua", gameObject);
            return;
        }
        int level = GameManager.HasInstance ? GameManager.Instance.Level : 1;
        this.textGameOver.text = string.Format(this.message, level);
        this.textGameOver.transform.SetAsLastSibling(); // ve sau cung -> nam tren hinh nen
    }
}
