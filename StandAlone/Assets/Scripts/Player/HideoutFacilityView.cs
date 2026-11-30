using UnityEngine;

namespace Nightfall
{
    public sealed class HideoutFacilityView : MonoBehaviour
    {
        [SerializeField] string displayName;
        [SerializeField] GameObject[] appearances;
        [SerializeField] int startingLevel;
        [SerializeField] int startingAppearance;

        public string DisplayName => displayName;
        public int Level { get; private set; }
        public int VisibleLevel { get; private set; }

        public void Configure(string label, GameObject[] models, int initialLevel, int initialAppearance)
        {
            displayName = label;
            appearances = models;
            startingLevel = initialLevel;
            startingAppearance = initialAppearance;
            RestoreStartingAppearance();
        }

        void Awake() => RestoreStartingAppearance();

        public void RestoreStartingAppearance()
        {
            Level = startingLevel;
            Show(startingAppearance);
        }

        public void SetLevel(int level)
        {
            if (level < 0 || level > 3)
                throw new System.ArgumentOutOfRangeException(nameof(level));
            Level = level;
            Show(level);
        }

        void Show(int level)
        {
            VisibleLevel = level;
            if (appearances == null) return;
            for (int i = 0; i < appearances.Length; i++)
                appearances[i].SetActive(i == level);
        }
    }
}
