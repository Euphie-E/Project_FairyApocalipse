using UnityEngine;
using UnityEngine.EventSystems;

public class CursorHoverTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("Tag que identifica qual cursor usar. Deve bater com objectTags no MultiCursorHandler2D.")]
    public string cursorTag = "Entry";

    public void OnPointerEnter(PointerEventData eventData)
    {
        MultiCursorHandler2D.Instance?.OnHoverEnter(cursorTag);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        MultiCursorHandler2D.Instance?.OnHoverExit(cursorTag);
    }
}