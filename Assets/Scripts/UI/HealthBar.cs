using UnityEngine;
using UnityEngine.UI;

// Coloque este script no Slider da barra de vida (dentro do Canvas).
public class HealthBar : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth; // arraste o Player aqui
    [SerializeField] private Slider slider;             // arraste o próprio Slider aqui

    [Header("Cores (opcional)")]
    [SerializeField] private Image fillImage;           // arraste o "Fill" do Slider aqui
    [SerializeField] private Gradient colorByHealth;    // ex.: vermelho -> amarelo -> verde

    private void Awake()
    {
        if (slider == null) slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = false; // o jogador não pode arrastar a barra
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged += UpdateBar;
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= UpdateBar;
    }

    private void UpdateBar(float current, float max)
    {
        float percent = max > 0f ? current / max : 0f;
        slider.value = percent;

        if (fillImage != null && colorByHealth != null)
            fillImage.color = colorByHealth.Evaluate(percent);
    }
}
