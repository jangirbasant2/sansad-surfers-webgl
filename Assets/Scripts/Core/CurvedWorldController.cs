using UnityEngine;

namespace SansadSurfers.Core
{
    [ExecuteAlways]
    public class CurvedWorldController : MonoBehaviour
    {
        private static readonly int CurvatureXId = Shader.PropertyToID("_CurvatureX");
        private static readonly int CurvatureYId = Shader.PropertyToID("_CurvatureY");
        private static readonly int CurveOriginZId = Shader.PropertyToID("_CurveOriginZ");

        [Header("Horizon Curve")]
        public float baseCurvatureY = -0.0014f;
        public float swayCurvatureX = 0.00055f;
        public float swayPeriodSeconds = 18f;
        public Transform followTarget;
        public float curveStartOffset = 6f;

        private void OnEnable()
        {
            ApplyUniforms();
        }

        private void LateUpdate()
        {
            ApplyUniforms();
        }

        public void ApplyUniforms()
        {
            float t = Application.isPlaying ? Time.time : 0f;
            float cx = swayCurvatureX * Mathf.Sin(t * (Mathf.PI * 2f / Mathf.Max(1f, swayPeriodSeconds)));
            float originZ = followTarget != null ? followTarget.position.z + curveStartOffset : curveStartOffset;

            Shader.SetGlobalFloat(CurvatureXId, cx);
            Shader.SetGlobalFloat(CurvatureYId, baseCurvatureY);
            Shader.SetGlobalFloat(CurveOriginZId, originZ);
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(CurvatureXId, 0f);
            Shader.SetGlobalFloat(CurvatureYId, 0f);
        }
    }
}
