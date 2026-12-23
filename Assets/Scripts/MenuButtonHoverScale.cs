using UnityEngine;
using UnityEngine.EventSystems;

public class MenuButtonHoverScale : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] float hoverScale = 1.08f;
    [SerializeField] float animationSpeed = 12f;

    Vector3 normalScale;
    bool isHovered;

    void Awake()
    {
        normalScale = transform.localScale;
    }

    void Update()
    {
        float targetMultiplier = isHovered ? hoverScale : 1f;
        Vector3 targetScale = normalScale * targetMultiplier;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            animationSpeed * Time.unscaledDeltaTime
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }
}