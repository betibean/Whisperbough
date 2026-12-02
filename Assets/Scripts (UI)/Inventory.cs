using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fills the square slot images under Canvas/Inventory, in sibling order.
/// Each slot gets an "Icon" child image that shows the item.
/// Attaches itself to an object called "Inventory" automatically, but you can also
/// add it to Canvas/Inventory by hand.
/// </summary>
public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    [Tooltip("Leave empty to use the Image children of this object.")]
    [SerializeField] private Image[] slots;
    [SerializeField, Range(0f, 0.4f)] private float iconPadding = 0.12f;

    private Image[] slotIcons;
    private string[] slotItemIds;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindAnyObjectByType<Inventory>(FindObjectsInactive.Include) != null)
        {
            return;
        }

        GameObject inventoryObject = GameObject.Find("Inventory");
        if (inventoryObject != null)
        {
            inventoryObject.AddComponent<Inventory>();
        }
        else
        {
            Debug.LogWarning("Inventory: no object named 'Inventory' found in the scene.");
        }
    }

    private void Awake()
    {
        Instance = this;

        // If no slots were assigned, use every child that has an Image.
        if (slots == null || slots.Length == 0)
        {
            List<Image> childImages = new List<Image>();
            foreach (Transform child in transform)
            {
                Image childImage = child.GetComponent<Image>();
                if (childImage != null)
                {
                    childImages.Add(childImage);
                }
            }
            slots = childImages.ToArray();
        }

        slotIcons = new Image[slots.Length];
        slotItemIds = new string[slots.Length];

        // Give each slot an icon image that sits inside it.
        for (int i = 0; i < slots.Length; i++)
        {
            GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObject.transform.SetParent(slots[i].transform, false);

            RectTransform iconRect = (RectTransform)iconObject.transform;
            iconRect.anchorMin = new Vector2(iconPadding, iconPadding);
            iconRect.anchorMax = new Vector2(1f - iconPadding, 1f - iconPadding);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;

            Image iconImage = iconObject.GetComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            iconImage.enabled = false;
            slotIcons[i] = iconImage;
        }
    }

    public bool Has(string id)
    {
        foreach (string itemId in slotItemIds)
        {
            if (itemId == id)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Puts the item into the first empty slot. Returns false if full.</summary>
    public bool Add(string id, Sprite icon)
    {
        for (int i = 0; i < slotItemIds.Length; i++)
        {
            if (slotItemIds[i] != null)
            {
                continue;
            }

            slotItemIds[i] = id;
            slotIcons[i].sprite = icon;
            slotIcons[i].enabled = icon != null;
            return true;
        }

        return false;
    }

    public void Remove(string id)
    {
        for (int i = 0; i < slotItemIds.Length; i++)
        {
            if (slotItemIds[i] != id)
            {
                continue;
            }

            slotItemIds[i] = null;
            slotIcons[i].sprite = null;
            slotIcons[i].enabled = false;
            return;
        }
    }
}
