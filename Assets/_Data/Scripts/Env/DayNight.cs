using System.Collections.Generic;
using UnityEngine;

// Ngay va dem noi tiep nhau. Ban ngay lay dung mau dang chinh trong Lighting (menu Moi truong 5), ban dem lay cac o duoi day.
// Dang Play thi keo thanh "hour" trong Inspector de xem ngay luc do: 6 = binh minh, 12 = trua, 18 = hoang hon, 0 = nua dem.
// Menu Tools > Moi truong > 11 tao object nay.
public class DayNight : MonoBehaviour
{
    [Range(0f, 24f)] public float hour = 9f;      // gio luc bat dau game
    public float dayMinutes = 5f;                 // tu 6h toi 18h keo dai may phut that
    public float nightMinutes = 3f;               // tu 18h toi 6h sang

    [Header("Mat troi (ban dem chinh no lam mat trang)")]
    public Light sun;
    public float sunHeight = 50f;                 // luc 12h mat troi cao may do
    public Color sunsetColor = new Color(1f, 0.55f, 0.3f);
    public Color moonColor = new Color(0.62f, 0.74f, 1f);
    public float moonIntensity = 0.45f;
    public Vector3 moonAngle = new Vector3(55f, 215f, 0f);

    [Header("Ban dem: toi qua hay sang qua thi chinh o day")]
    public Material nightSky;
    public float nightSkyExposure = 0.045f;
    public Color nightFog = new Color(0.07f, 0.10f, 0.16f);
    public Color nightAmbientSky = new Color(0.17f, 0.21f, 0.33f);
    public Color nightAmbientEquator = new Color(0.12f, 0.15f, 0.22f);
    public Color nightAmbientGround = new Color(0.07f, 0.08f, 0.11f);

    [Header("Den tu sang khi troi toi")]
    public List<Light> lamps = new List<Light>();
    public float lampIntensity = 3f;

    public bool IsNight => this.moon > 0.5f;

    protected float day;   // 1 = ban ngay, 0 = mat troi da lan
    protected float moon;  // 1 = dem han

    protected Color dayFog, daySky, dayEquator, dayGround, sunColor;
    protected float sunIntensity, dayExposure, dayReflection;
    protected float sunYaw;
    protected Material daySkyCopy, nightSkyCopy;

    protected static readonly int exposureId = Shader.PropertyToID("_Exposure");
    protected static readonly int tintId = Shader.PropertyToID("_Tint");

    protected virtual void Start()
    {
        if (this.sun == null) this.sun = RenderSettings.sun;
        if (this.sun == null)
        {
            Debug.LogWarning("DayNight: chua co mat troi (Directional Light)", gameObject);
            this.enabled = false;
            return;
        }
        this.sunColor = this.sun.color;
        this.sunIntensity = this.sun.intensity;
        this.sunYaw = this.sun.transform.eulerAngles.y;
        this.dayFog = RenderSettings.fogColor;
        this.daySky = RenderSettings.ambientSkyColor;
        this.dayEquator = RenderSettings.ambientEquatorColor;
        this.dayGround = RenderSettings.ambientGroundColor;
        this.dayReflection = RenderSettings.reflectionIntensity;

        // Chinh tren ban sao, khong dung vao file material goc
        if (RenderSettings.skybox != null)
        {
            this.daySkyCopy = new Material(RenderSettings.skybox);
            if (this.daySkyCopy.HasProperty(exposureId)) this.dayExposure = this.daySkyCopy.GetFloat(exposureId);
        }
        if (this.nightSky != null)
        {
            this.nightSkyCopy = new Material(this.nightSky);
            this.nightSkyCopy.SetColor(tintId, new Color(0.7f, 0.75f, 0.85f));
        }
        this.Apply();
    }

    protected virtual void Update()
    {
        bool isDayTime = this.hour >= 6f && this.hour < 18f;
        float minutes = Mathf.Max(0.05f, isDayTime ? this.dayMinutes : this.nightMinutes);
        this.hour = Mathf.Repeat(this.hour + Time.deltaTime * 12f / (minutes * 60f), 24f);
        this.Apply();
    }

    protected virtual void Apply()
    {
        // Hoang hon 17h -> 18h15: nang tat dan. Roi 18h15 -> 19h30 trang moi len. Binh minh nguoc lai.
        this.day = Smooth(5.75f, 7f, this.hour) * (1f - Smooth(17f, 18.25f, this.hour));
        this.moon = this.hour > 12f ? Smooth(18.25f, 19.5f, this.hour) : 1f - Smooth(4.5f, 5.75f, this.hour);
        float dusk = 4f * this.day * (1f - this.day); // chi khac 0 luc binh minh, hoang hon

        this.ApplySun();
        this.ApplySky();

        Color fog = Color.Lerp(this.nightFog, this.dayFog, this.day);
        RenderSettings.fogColor = Color.Lerp(fog, new Color(0.62f, 0.45f, 0.38f), dusk * 0.45f);
        RenderSettings.ambientSkyColor = Color.Lerp(this.nightAmbientSky, this.daySky, this.day);
        RenderSettings.ambientEquatorColor = Color.Lerp(this.nightAmbientEquator, this.dayEquator, this.day);
        RenderSettings.ambientGroundColor = Color.Lerp(this.nightAmbientGround, this.dayGround, this.day);
        RenderSettings.reflectionIntensity = this.dayReflection * Mathf.Lerp(0.2f, 1f, this.day);

        float lampPower = (1f - this.day) * this.lampIntensity;
        foreach (Light lamp in this.lamps)
        {
            if (lamp == null) continue;
            lamp.enabled = lampPower > 0.02f;
            lamp.intensity = lampPower;
        }
    }

    // Chi dung 1 den: luc mat troi tat han thi quay no thanh mat trang, nen khong thay bong bi giat
    protected virtual void ApplySun()
    {
        if (this.day > 0f)
        {
            float rise = Mathf.Sin(Mathf.Clamp01((this.hour - 5.5f) / 13f) * Mathf.PI);
            this.sun.transform.rotation = Quaternion.Euler(4f + (this.sunHeight - 4f) * rise, this.sunYaw + (this.hour - 12f) * 8f, 0f);
            this.sun.color = Color.Lerp(this.sunsetColor, this.sunColor, Smooth(0.15f, 0.6f, rise));
            this.sun.intensity = this.sunIntensity * this.day;
            return;
        }
        this.sun.transform.rotation = Quaternion.Euler(this.moonAngle);
        this.sun.color = this.moonColor;
        this.sun.intensity = this.moonIntensity * this.moon;
    }

    // Troi ngay toi dan, doi sang troi sao luc ca hai deu dang toi, roi sao sang dan
    protected virtual void ApplySky()
    {
        bool useDay = this.day > 0f || this.nightSkyCopy == null;
        Material sky = useDay ? this.daySkyCopy : this.nightSkyCopy;
        if (sky == null) return;
        float exposure = useDay
            ? this.dayExposure * Mathf.Lerp(0.08f, 1f, this.day)
            : this.nightSkyExposure * Mathf.Lerp(0.2f, 1f, this.moon);
        if (sky.HasProperty(exposureId)) sky.SetFloat(exposureId, exposure);
        if (RenderSettings.skybox != sky) RenderSettings.skybox = sky;
    }

    protected static float Smooth(float from, float to, float value)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
    }

    protected virtual void OnDestroy()
    {
        if (this.daySkyCopy != null) Destroy(this.daySkyCopy);
        if (this.nightSkyCopy != null) Destroy(this.nightSkyCopy);
    }
}
