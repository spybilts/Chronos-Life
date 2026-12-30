using UnityEngine;
using UnityEngine.EventSystems;

public class DpadController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    public PlayerMovement playerMovement;
    private RectTransform rectTransform;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    private void Start()
    {
        if (playerMovement == null)
        {
            playerMovement = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        UpdateDirection(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        UpdateDirection(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (playerMovement != null) playerMovement.SetDpadInput(Vector2.zero);
    }

    private void OnDisable()
    {
        if (playerMovement != null) playerMovement.SetDpadInput(Vector2.zero);
    }

    private void UpdateDirection(PointerEventData eventData)
    {
        if (playerMovement == null || rectTransform == null) return;
        Vector2 localPoint;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform, eventData.position, eventData.pressEventCamera, out localPoint))
            return;

        if (localPoint.magnitude < 16f)
        {
            playerMovement.SetDpadInput(Vector2.zero);
            return;
        }

        if (Mathf.Abs(localPoint.x) >= Mathf.Abs(localPoint.y))
        {
            playerMovement.SetDpadInput(new Vector2(Mathf.Sign(localPoint.x), 0f));
        }
        else
        {
            playerMovement.SetDpadInput(new Vector2(0f, Mathf.Sign(localPoint.y)));
        }
    }
}
