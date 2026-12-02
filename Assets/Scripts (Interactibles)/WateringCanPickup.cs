using UnityEngine;
using UnityEngine.EventSystems;

public class WateringCanPickup : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private string itemId = "watering_can";

    public void OnPointerClick(PointerEventData eventData)
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        Sprite icon = spriteRenderer != null ? spriteRenderer.sprite : null;

        if (Inventory.Instance != null && !Inventory.Instance.Add(itemId, icon))
        {
            Debug.Log("Inventory is full.");
            return; // leave the can on the ground
        }

        PlayerTools.Instance.PickUpWateringCan();
        Destroy(gameObject);
    }
}
