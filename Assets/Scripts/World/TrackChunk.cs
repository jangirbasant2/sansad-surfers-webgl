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

        [HideInInspector] public List<GameObject> activeSpawnedItems = new List<GameObject>();

        public void SetStationVisuals(bool hasStation, string engName, string hiName, bool showCow)
        {
            if (stationGroup != null) stationGroup.SetActive(hasStation);
            if (cowCameo != null) cowCameo.SetActive(hasStation && showCow);
            if (hasStation && stationSignText != null) stationSignText.text = engName;
            if (hasStation && stationSignHindiText != null) stationSignHindiText.text = hiName;
        }
    }
}
