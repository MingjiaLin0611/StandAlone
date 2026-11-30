using UnityEngine;

namespace Nightfall
{
    public sealed class HideoutFacilityView : MonoBehaviour
    {
        [SerializeField] string displayName;
        [SerializeField] string facilityId;
        [SerializeField] GameObject[] appearances;
        [SerializeField] int startingLevel;
        [SerializeField] int startingAppearance;

        public string DisplayName => displayName;
        public string FacilityId => string.IsNullOrEmpty(facilityId) ? gameObject.name : facilityId;
        public HideoutStation Station => HideoutStation.Find(FacilityId);
        public float InstallationRemaining => HideoutInstallations.Remaining(FacilityId);
        bool awaitingInstallation;
        public int Level { get; private set; }
        public int VisibleLevel { get; private set; }

        public void Configure(string label, GameObject[] models, int initialLevel, int initialAppearance)
        {
            displayName = label;
            facilityId = gameObject.name;
            appearances = models;
            startingLevel = initialLevel;
            startingAppearance = initialAppearance;
            RestoreStartingAppearance();
        }

        void Awake() => RestoreStartingAppearance();

        public bool ContainsEmptyFloor(Vector3 hit)
        {
            if (VisibleLevel != 0 || appearances == null) return false;
            Vector3 local = appearances[0].transform.InverseTransformPoint(hit);
            return Mathf.Abs(local.y) < .10f && Mathf.Abs(local.x) <= .52f && Mathf.Abs(local.z) <= .52f;
        }

        public bool TryBeginInstallation()
        {
            if (Level != 0 || !HideoutInstallations.TryBegin(FacilityId, Station)) return false;
            awaitingInstallation = true;
            return true;
        }

        void Update()
        {
            if (awaitingInstallation && InstallationRemaining <= 0)
            {
                awaitingInstallation = false;
                SetLevel(1);
            }
        }

        public void RestoreStartingAppearance()
        {
            Level = startingLevel;
            Show(startingAppearance);
            awaitingInstallation = Application.isPlaying && HideoutInstallations.HasOrder(FacilityId);
            if (awaitingInstallation) Update();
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
