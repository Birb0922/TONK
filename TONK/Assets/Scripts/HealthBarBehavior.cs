using UnityEngine;
using UnityEngine.UI;

public class HealthBarBehavior : MonoBehaviour
{
    public Color low;
    public Color high;
    public Vector3 offset;

    public Image foreground;
    public Image background;

    private void LateUpdate()
    {
        transform.rotation = Quaternion.identity;

        transform.position = transform.parent.position + new Vector3(0, 0.75f, 0);
    }

    public void SetHealth(float health, float maxHealth)
    {
        if (this == null || foreground == null) return;

        
        foreground.gameObject.SetActive(health < maxHealth);
        background.gameObject.SetActive(health < maxHealth);
        

        float normalized = Mathf.Clamp01(health/ maxHealth);

        foreground.fillAmount = normalized;
        foreground.color = Color.Lerp(low, high, normalized);

    }
}
