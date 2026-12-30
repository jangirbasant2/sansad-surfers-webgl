using System.Collections.Generic;
using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.World
{
    public class VfxPool : MonoBehaviour
    {
        private readonly Queue<ParticleSystem> _burstPool = new Queue<ParticleSystem>();
        private Material _particleMat;
        private ParticleSystem _jetpackTrail;
        private ParticleSystem _speedLines;
        private DeathEffects _deathEffects;

        private void Awake()
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader == null) spriteShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (spriteShader == null) spriteShader = Shader.Find("SansadSurfers/PBRCurved");
            _particleMat = new Material(spriteShader);
            _particleMat.color = Color.white;
            _particleMat.mainTexture = CreateSoftDiscTexture();
            _deathEffects = gameObject.AddComponent<DeathEffects>();
            _deathEffects.Initialize(_particleMat);

            for (int i = 0; i < 14; i++)
            {
                _burstPool.Enqueue(CreateBurstSystem());
            }
        }

        private static Texture2D CreateSoftDiscTexture()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 1.0f, d));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private ParticleSystem CreateBurstSystem()
        {
            var go = new GameObject("VfxBurst");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.45f;
            main.startLifetime = 0.42f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.gravityModifier = 0.8f;
            main.maxParticles = 40;
            main.startColor = Palette.CoinGold;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = _particleMat;
            return ps;
        }

        public void AttachPlayerTrails(Transform playerTransform)
        {
            if (_jetpackTrail == null)
            {
                var jetGo = new GameObject("JetpackMarigoldTrail");
                jetGo.transform.SetParent(playerTransform, false);
                jetGo.transform.localPosition = new Vector3(0f, 0.9f, -0.35f);
                _jetpackTrail = jetGo.AddComponent<ParticleSystem>();
                _jetpackTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = _jetpackTrail.main;
                main.playOnAwake = false;
                main.loop = true;
                main.startLifetime = 0.55f;
                main.startSpeed = 4.5f;
                main.startSize = 0.34f;
                main.startColor = new ParticleSystem.MinMaxGradient(Palette.SaffronAccent, Palette.MarigoldGold);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = _jetpackTrail.emission;
                emission.rateOverTime = 28f;
                var shape = _jetpackTrail.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 18f;
                shape.radius = 0.15f;
                _jetpackTrail.transform.localRotation = Quaternion.Euler(145f, 0f, 0f);
                var sol = _jetpackTrail.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
                jetGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = _particleMat;
                _jetpackTrail.Stop();
            }
        }

        public void SetJetpackTrailActive(bool active)
        {
            if (_jetpackTrail == null) return;
            if (active && !_jetpackTrail.isPlaying) _jetpackTrail.Play();
            else if (!active && _jetpackTrail.isPlaying) _jetpackTrail.Stop();
        }

        public void PlayCoinBurst(Vector3 pos) => SpawnBurst(pos, Palette.CoinGold, 10, 0.8f);
        public void PlayLandingDust(Vector3 pos) => SpawnBurst(pos + Vector3.up * 0.08f, Palette.SandstoneWarm, 6, 0.15f);
        public void PlayPowerUpBurst(Vector3 pos, Color tint) => SpawnBurst(pos + Vector3.up * 0.6f, tint, 16, 0.3f);

        public void PlayConfettiBurst(Vector3 pos)
        {
            SpawnBurst(pos + Vector3.up * 0.9f, Palette.SaffronAccent, 18, 1.4f);
            SpawnBurst(pos + Vector3.up * 1.1f, Palette.StationYellow, 16, 1.4f);
            SpawnBurst(pos + Vector3.up * 1.0f, Palette.AutoGreen, 14, 1.4f);
        }

        public void PlayDeathReaction(DeathCause cause, Vector3 pos)
        {
            _deathEffects?.Play(cause, pos);
            switch (cause)
            {
                case DeathCause.FrontTrain:
                    SpawnBurst(pos + Vector3.up, Palette.MarigoldGold, 14, 1.1f);
                    break;
                case DeathCause.LowBarrier:
                    SpawnBurst(pos + Vector3.up * 0.1f, Palette.SandstoneWarm, 24, 0.25f);
                    break;
                case DeathCause.OverheadGantry:
                    SpawnBurst(pos + Vector3.up * 1.6f, Palette.StationYellow, 10, 0.35f);
                    break;
                case DeathCause.GuardCatch:
                    SpawnBurst(pos + Vector3.up * 1.3f, Palette.SaffronAccent, 12, 0.6f);
                    break;
                case DeathCause.AutoShield:
                    PlayConfettiBurst(pos);
                    break;
            }
        }

        private void SpawnBurst(Vector3 pos, Color color, int count, float gravity)
        {
            if (_burstPool.Count == 0) return;
            var ps = _burstPool.Dequeue();
            _burstPool.Enqueue(ps);
            ps.transform.position = pos;
            var main = ps.main;
            main.startColor = color;
            main.gravityModifier = gravity;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Emit(count);
        }
    }
}
