using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class Flickering : MonoBehaviour
{
    public Sprite[] sprites;
    public float switchTime = 2f;

    private Image img;
    private float time = 0f;
    private int i = 0;

    private void Awake() => img = GetComponent<Image>();

    private void Update()
    {
        if (sprites == null || sprites.Length == 0 || switchTime <= 0f) return;

        time += Time.deltaTime;
        if (time < switchTime) return;

        time -= switchTime;                 // 초과분 보존(드리프트 최소화)
        i = (i + 1) % sprites.Length;
        img.sprite = sprites[i];
    }
}
