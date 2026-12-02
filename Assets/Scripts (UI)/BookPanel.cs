using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisperbough.Core;
using Whisperbough.Plants;

namespace Whisperbough.Hud
{
    /// <summary>
    /// The orchard book window (press B). Put this on the "Book" panel you build in the editor.
    /// It makes one BookEntry (prefab) per plant inside the scroll list's Content object.
    /// WhisperboughHud opens/closes it, so the Book object can stay switched off in the scene.
    /// </summary>
    public class BookPanel : MonoBehaviour
    {
        public static BookPanel Instance { get; private set; }

        [Tooltip("The ScrollRect's Content object (has the Vertical Layout Group).")]
        [SerializeField] private RectTransform content;
        [Tooltip("The BookEntry prefab (has a BookEntryView on its root).")]
        [SerializeField] private BookEntryView entryPrefab;
        [Tooltip("Optional text object shown when there are no plants, e.g. 'No plants in the orchard yet.'")]
        [SerializeField] private GameObject emptyLabel;

        private readonly List<BookEntryView> entries = new List<BookEntryView>();

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Called by WhisperboughHud (the book may be inactive, so Awake can't do this).</summary>
        public void Register()
        {
            Instance = this;
        }

        public void Unregister()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Rebuild();
            Refresh();
        }

        /// <summary>Also hook this to the Close button's OnClick in the Inspector.</summary>
        public void Close()
        {
            gameObject.SetActive(false);
        }

        public void Tick()
        {
            if (!IsOpen)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            // Rebuild the list if plants were added or removed.
            if (entries.Count != PlantCare.All.Count)
            {
                Rebuild();
            }
            Refresh();
        }

        private void Rebuild()
        {
            foreach (BookEntryView oldEntry in entries)
            {
                if (oldEntry != null)
                {
                    Destroy(oldEntry.gameObject);
                }
            }
            entries.Clear();

            if (emptyLabel != null)
            {
                emptyLabel.SetActive(PlantCare.All.Count == 0);
            }
            if (entryPrefab == null || content == null)
            {
                return;
            }

            // List the plants from left to right, the way they stand in the orchard.
            List<PlantCare> sortedPlants = new List<PlantCare>(PlantCare.All);
            sortedPlants.Sort((first, second) => first.transform.position.x.CompareTo(second.transform.position.x));

            foreach (PlantCare plant in sortedPlants)
            {
                BookEntryView newEntry = Instantiate(entryPrefab, content);
                newEntry.Init(plant);
                entries.Add(newEntry);
            }
        }

        private void Refresh()
        {
            DayManager dayManager = DayManager.Instance;
            Season season = dayManager != null ? dayManager.Clock.Season : Season.Spring;

            foreach (BookEntryView entry in entries)
            {
                if (entry != null)
                {
                    entry.Refresh(season);
                }
            }
        }
    }
}
