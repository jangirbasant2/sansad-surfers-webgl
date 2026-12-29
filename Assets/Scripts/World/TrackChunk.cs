using System.Collections.Generic;
using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.World
{
    public class TrackChunk : MonoBehaviour
    {
        public const float ChunkLength = 36f;

        public GameObject stationGroup;
        public GameObject cowCameo;
        public TextMesh stationSignText;
        public TextMesh stationSignHindiText;
        public GameObject[] sceneryVariants;
        public GameObject[] sceneryDetails;
        [System.NonSerialized] public int SceneryIndex;

        [HideInInspector] public List<GameObject> activeSpawnedItems = new List<GameObject>();

        public void SetScenery(int index, bool high)
        {
            if (sceneryVariants == null || sceneryVariants.Length == 0) return;
            int selected = index % sceneryVariants.Length;
            for (int i = 0; i < sceneryVariants.Length; i++)
            {
                if (sceneryVariants[i] != null) sceneryVariants[i].SetActive(i == selected);
                if (sceneryDetails != null && i < sceneryDetails.Length && sceneryDetails[i] != null)
                    sceneryDetails[i].SetActive(i == selected && high);
            }
        }

        public void SetStationVisuals(bool hasStation, string engName, string hiName, bool showCow)
        {
            if (stationGroup != null) stationGroup.SetActive(hasStation);
            if (cowCameo != null) cowCameo.SetActive(hasStation && showCow);
            if (hasStation && stationSignText != null) stationSignText.text = engName;
            if (hasStation && stationSignHindiText != null) stationSignHindiText.text = hiName;
        }
    }
}
