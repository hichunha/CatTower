using UnityEngine;

// Gắn vào object gốc của tháp. Kéo các sprite layer vào các ô tương ứng.
// Pivot của đèn nên đặt ở đầu xích (xem rig.json) để đèn lắc đúng.
public class TowerAnimator : MonoBehaviour
{
    [Header("Đèn lồng")]
    public Transform lanternLeft, lanternRight;
    public float swingDegrees = 5f;
    public float swingPeriod = 2f;

    [Header("Tinh thể đỉnh (dung nham)")]
    public Transform topCrystal;        // pivot ở đáy tinh thể
    public float crystalScale = 0.04f;
    public float crystalFloat = 0.02f;  // đơn vị world

    [Header("Phát sáng (tuỳ chọn)")]
    public SpriteRenderer[] glowSprites; // sprite cộng sáng (additive)
    public float glowMin = 0.5f, glowMax = 1f;

    Vector3 crystalBase;
    void Start() { if (topCrystal) crystalBase = topCrystal.localPosition; }

    void Update()
    {
        float t = Time.time * Mathf.PI * 2f / swingPeriod;
        if (lanternLeft)  lanternLeft.localRotation  = Quaternion.Euler(0, 0, swingDegrees * (Mathf.Sin(t) + 0.22f * Mathf.Sin(2 * t + 0.5f)));
        if (lanternRight) lanternRight.localRotation = Quaternion.Euler(0, 0, swingDegrees * (Mathf.Sin(t + 1.1f) + 0.22f * Mathf.Sin(2 * t + 2.4f)));

        float k = 0.5f - 0.5f * Mathf.Cos(t);
        if (topCrystal)
        {
            topCrystal.localScale = Vector3.one * (1f + crystalScale * k);
            topCrystal.localPosition = crystalBase + Vector3.up * crystalFloat * k;
        }
        float g = Mathf.Lerp(glowMin, glowMax, 0.5f + 0.5f * Mathf.Sin(t - 0.8f));
        foreach (var s in glowSprites) if (s) { var c = s.color; c.a = g; s.color = c; }
    }
}
