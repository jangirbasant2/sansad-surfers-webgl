using System.Collections.Generic;
using UnityEngine;

namespace SansadSurfers.World
{
    public class TrackChunk : MonoBehaviour
    {
        public const float ChunkLength = 36f;

        public GameObject stationGroup;
        public GameObject cowCameo;
        public TextMesh stationSignText;
        public TextMesh stationSignHindiText;
        public Renderer stationBoardRenderer;
        public Material[] stationSignMaterials;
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
            if (hasStation && stationBoardRenderer != null)
            {
                int row = 0;
                if (!string.IsNullOrEmpty(engName))
                {
                    if (engName.Contains("JUMLA")) row = 1;
                    else if (engName.Contains("CHAI")) row = 2;
                    else if (engName.Contains("SAMOSA") || engName.Contains("LOKTANTRA")) row = 3;
                }
                if (stationSignMaterials != null && row < stationSignMaterials.Length && stationSignMaterials[row] != null)
                    stationBoardRenderer.sharedMaterial = stationSignMaterials[row];
            }
            if (hasStation && stationSignText != null) stationSignText.text = engName;
            if (hasStation && stationSignHindiText != null) stationSignHindiText.text = hiName;
        }
    }
}
