using UnityEngine;
using UnityEngine.EventSystems;

namespace AppleCatch3D
{
    /// <summary>
    /// 3D 立體關卡按鈕動態回饋：
    /// 滑鼠移入時上蓋微幅浮起，按下時實體下壓貼合 3D 底座。
    /// </summary>
    public class Button3DEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform topFace;
        [SerializeField] private float restY = 0f;
        [SerializeField] private float hoverLiftY = 5f;
        [SerializeField] private float pressDepthY = -9f;
        [SerializeField] private float smoothSpeed = 22f;

        private float targetY = 0f;
        private bool isHovered = false;

        private void Awake()
        {
            if (topFace != null)
            {
                restY = topFace.anchoredPosition.y;
                targetY = restY;
            }
        }

        private void OnEnable()
        {
            isHovered = false;
            targetY = restY;
            if (topFace != null)
            {
                Vector2 p = topFace.anchoredPosition;
                p.y = restY;
                topFace.anchoredPosition = p;
            }
        }

        private void Update()
        {
            if (topFace == null) return;
            Vector2 p = topFace.anchoredPosition;
            p.y = Mathf.Lerp(p.y, targetY, 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime));
            topFace.anchoredPosition = p;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            targetY = restY + hoverLiftY;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            targetY = restY;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            targetY = restY + pressDepthY;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            targetY = isHovered ? restY + hoverLiftY : restY;
        }
    }
}
