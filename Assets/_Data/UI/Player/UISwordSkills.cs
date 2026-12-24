using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 4 o skill Z X C V o duoi man hinh, chi hien khi cam kiem. O toi dan = dang hoi chieu, vien vang = dang giu Z.
// SwordSkills tu tao ra trong Canvas, khoi dung tay.
public class UISwordSkills : MonoBehaviour
{
    protected class Box
    {
        public Image cover;            // lop toi che o, ngan dan theo hoi chieu
        public Image hold;
        public TextMeshProUGUI time;
        public int shownTime = -1;
    }

    protected const float size = 54f, gap = 10f;
    protected static readonly Color holdColor = new Color(1f, 0.8f, 0.2f, 0.8f);
    protected static readonly Color holdFullColor = new Color(1f, 0.35f, 0.15f, 0.9f);

    protected SwordSkills skills;
    protected GameObject content;
    protected Box[] boxes;

    public static UISwordSkills Create(SwordSkills skills)
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;
        float width = skills.Count * (size + gap) - gap;
        RectTransform root = UISwordCharge.NewRect("UISwordSkills", canvas.transform, new Vector2(width, size));
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0f, 58f); // ngay duoi thanh ulti
        root.SetAsFirstSibling();

        UISwordSkills ui = root.gameObject.AddComponent<UISwordSkills>();
        ui.skills = skills;
        ui.Build(root, width);
        return ui;
    }

    protected virtual void Build(RectTransform root, float width)
    {
        RectTransform holder = UISwordCharge.NewRect("Content", root, Vector2.zero);
        UISwordCharge.Stretch(holder);
        this.content = holder.gameObject;
        this.boxes = new Box[this.skills.Count];
        for (int i = 0; i < this.boxes.Length; i++)
        {
            RectTransform rect = UISwordCharge.NewRect("Skill" + i, holder, new Vector2(size, size));
            rect.anchoredPosition = new Vector2(-width * 0.5f + size * 0.5f + i * (size + gap), 0f);
            UISwordCharge.NewImage(rect, new Color(0.1f, 0.12f, 0.2f, 0.75f));

            Box box = this.boxes[i] = new Box();
            box.hold = this.NewCover(rect, holdColor);
            string key = InputHotkeys.HasInstance ? InputHotkeys.Instance.GetSkillKeyName(i) : "";
            this.NewText(rect, key, 26f, new Vector2(0f, 7f));
            this.NewText(rect, this.skills.GetSkill(i).name, 10f, new Vector2(0f, -18f));
            box.cover = this.NewCover(rect, new Color(0f, 0f, 0f, 0.75f));
            box.time = this.NewText(rect, "", 24f, Vector2.zero);
        }
    }

    protected virtual Image NewCover(RectTransform parent, Color color)
    {
        RectTransform rect = UISwordCharge.NewRect("Cover", parent, Vector2.zero);
        UISwordCharge.Stretch(rect);
        rect.anchorMax = new Vector2(1f, 0f);
        return UISwordCharge.NewImage(rect, color);
    }

    protected virtual TextMeshProUGUI NewText(RectTransform parent, string text, float fontSize, Vector2 position)
    {
        RectTransform rect = UISwordCharge.NewRect("Text", parent, new Vector2(size + gap, 30f));
        rect.anchoredPosition = position;
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    protected virtual void Update()
    {
        bool isShow = this.skills != null && WeaponSwitcher.HasInstance && WeaponSwitcher.Instance.IsHoldingSword;
        if (this.content.activeSelf != isShow) this.content.SetActive(isShow);
        if (!isShow) return;

        for (int i = 0; i < this.boxes.Length; i++)
        {
            Box box = this.boxes[i];
            SwordSkills.Skill skill = this.skills.GetSkill(i);
            float percent = skill.used > 0f ? Mathf.Clamp01(skill.timer / skill.used) : 0f;
            box.cover.rectTransform.anchorMax = new Vector2(1f, percent);

            float hold = i == SwordSkills.dash ? this.skills.HoldPercent : 0f;
            box.hold.rectTransform.anchorMax = new Vector2(1f, hold);
            box.hold.color = hold >= 1f ? holdFullColor : holdColor;

            int time = Mathf.CeilToInt(Mathf.Max(0f, skill.timer));
            if (time == box.shownTime) continue; // so khong doi thi khong tao chuoi moi
            box.shownTime = time;
            box.time.text = time > 0 ? time.ToString() : "";
        }
    }
}
