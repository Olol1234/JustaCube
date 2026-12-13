using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Goes on a button inside a vertical ScrollRect: scrolls to it when the arrow keys select it.
public class UI_ScrollIntoView : MonoBehaviour, ISelectHandler
{
    [Tooltip("What has to be visible, usually the whole row. Empty = this object.")]
    [SerializeField] private RectTransform target;

    public void OnSelect(BaseEventData eventData)
    {
        // A mouse press selects too, and scrolling then would move the button from under the cursor.
        if (eventData is PointerEventData) return;

        ScrollRect scroll = GetComponentInParent<ScrollRect>();
        if (scroll == null) return;

        RectTransform shown = target != null ? target : (RectTransform)transform;
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, shown);
        Rect view = scroll.viewport.rect;

        float move = 0f;
        if (bounds.max.y > view.yMax) move = view.yMax - bounds.max.y;
        else if (bounds.min.y < view.yMin) move = view.yMin - bounds.min.y;

        scroll.content.anchoredPosition += new Vector2(0f, move);
    }
}
