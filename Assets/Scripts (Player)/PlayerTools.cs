using System.Collections;
using UnityEngine;

public class PlayerTools : MonoBehaviour
{
    public static PlayerTools Instance { get; private set; }

    [Tooltip("Child object with a SpriteRenderer using 'Layer 36 Copy 4'. Keep it disabled.")]
    [SerializeField] private GameObject wateringCanVisual;

    [SerializeField] private bool startWithCan;

    public bool HasWateringCan { get; private set; }

    // The can lives under the player. While it is in use it is detached, so the player's
    // flip (negative scale) can't mirror its tilt. It is attached again afterwards.
    private Transform canOriginalParent;
    private Vector3 canOriginalPosition;
    private Quaternion canOriginalRotation;
    private Vector3 canOriginalScale;
    private Vector3 canWorldScale;

    private void Awake()
    {
        Instance = this;
        HasWateringCan = startWithCan;

        Transform canTransform = wateringCanVisual.transform;
        canOriginalParent = canTransform.parent;
        canOriginalPosition = canTransform.localPosition;
        canOriginalRotation = canTransform.localRotation;
        canOriginalScale = canTransform.localScale;

        wateringCanVisual.SetActive(false);
    }

    public void PickUpWateringCan()
    {
        HasWateringCan = true;
    }

    public IEnumerator ShowCan(Vector3 plantPosition, bool fromLeft)
    {
        Transform canTransform = wateringCanVisual.transform;
        float side = fromLeft ? -1f : 1f;

        // Remember the size on screen before detaching.
        Vector3 worldScale = canTransform.lossyScale;
        canWorldScale = new Vector3(Mathf.Abs(worldScale.x), Mathf.Abs(worldScale.y), 1f);

        canTransform.SetParent(null, true);
        canTransform.position = plantPosition + new Vector3(side * 0.9f, 0.8f, 0f);
        canTransform.localScale = new Vector3(side * -canWorldScale.x, canWorldScale.y, 1f); // spout faces the plant
        canTransform.rotation = Quaternion.identity;
        wateringCanVisual.SetActive(true);

        yield return new WaitForSeconds(0.25f);
    }

    public IEnumerator Pour(float duration = 1.2f)
    {
        Transform canTransform = wateringCanVisual.transform;
        float tiltDirection = Mathf.Sign(-canTransform.localScale.x); // tilt toward the plant
        float tiltAngle = 28f * tiltDirection;

        yield return RotateCan(canTransform, 0f, tiltAngle, 0.35f);
        yield return new WaitForSeconds(duration); // spawn water particles here
        yield return RotateCan(canTransform, tiltAngle, 0f, 0.3f);
    }

    public IEnumerator HideCan()
    {
        yield return new WaitForSeconds(0.15f);
        wateringCanVisual.SetActive(false); // back to the inventory

        Transform canTransform = wateringCanVisual.transform;
        canTransform.SetParent(canOriginalParent, false);
        canTransform.localPosition = canOriginalPosition;
        canTransform.localRotation = canOriginalRotation;
        canTransform.localScale = canOriginalScale;
    }

    private static IEnumerator RotateCan(Transform canTransform, float startAngle, float endAngle, float duration)
    {
        for (float timePassed = 0; timePassed < duration; timePassed += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0, 1, timePassed / duration);
            canTransform.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(startAngle, endAngle, progress));
            yield return null;
        }

        canTransform.rotation = Quaternion.Euler(0, 0, endAngle);
    }
}
