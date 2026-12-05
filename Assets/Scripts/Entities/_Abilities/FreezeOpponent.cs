using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class FreezeOpponent : MonoBehaviour
{
    private static readonly int IceAmountId = Shader.PropertyToID("_IceAmount");
    private const float ThawFadeSeconds = 0.28f;

    private readonly List<Collider> disabledColliders = new();
    private readonly List<IceOverlay> iceOverlays = new();
    private readonly List<StoppedParticle> stoppedParticles = new();
    private readonly List<ParticleSystem> particleBuffer = new();

    private BaseOpponent opponent;
    private Animator animator;
    private MaterialPropertyBlock iceProperties;

    private float remainingSeconds;
    private float savedAnimatorSpeed;

    public bool IsFrozen { get; private set; }

    public bool TryFreeze(
        BaseOpponent target, Material iceMaterial, float duration)
    {
        if (IsFrozen || target == null || !target.isActiveAndEnabled)
            return false;

        opponent = target;
        animator = GetComponentInChildren<Animator>(true);

        if (iceProperties == null)
        {
            iceProperties = new MaterialPropertyBlock();
            CreateIceOverlays(iceMaterial);
        }

        remainingSeconds = duration;
        IsFrozen = true;
        enabled = true;

        opponent.enabled = false;

        if (animator != null)
        {
            savedAnimatorSpeed = animator.speed;
            animator.speed = 0f;
        }

        StopLoopingParticles();

        foreach (Collider hitbox in GetComponentsInChildren<Collider>(true))
        {
            if (!hitbox.enabled)
                continue;

            disabledColliders.Add(hitbox);
            hitbox.enabled = false;
        }

        foreach (IceOverlay layer in iceOverlays)
        {
            if (layer.Source == null || layer.Renderer == null)
                continue;

            Mesh mesh = layer.Renderer.sharedMesh;

            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                layer.Renderer.SetBlendShapeWeight(
                    i, layer.Source.GetBlendShapeWeight(i));
            }

            layer.Renderer.enabled =
                layer.Source.enabled && layer.Source.gameObject.activeInHierarchy;
        }

        UpdateIceOpacity(1f);
        return true;
    }

    private void Update()
    {
        if (!IsFrozen)
        {
            enabled = false;
            return;
        }

        GameManager game = GameManager.Instance;

        if (game == null || game.SimulationPaused ||
            game.WorldMovementForcedStopped || GamePauseUI.IsGameplayInputBlocked)
        {
            return;
        }

        float frozenStep = Mathf.Min(Time.deltaTime, remainingSeconds);
        transform.position += Vector3.back * (game.CurrentSpeed * frozenStep);
        remainingSeconds -= frozenStep;

        if (remainingSeconds <= 0f)
        {
            Thaw();
            return;
        }

        if (remainingSeconds < ThawFadeSeconds)
            UpdateIceOpacity(remainingSeconds / ThawFadeSeconds);
    }

    public void Thaw()
    {
        if (IsFrozen)
            enabled = false;
    }

    private void OnDisable()
    {
        if (!IsFrozen)
            return;

        IsFrozen = false;

        foreach (Collider hitbox in disabledColliders)
        {
            if (hitbox != null)
                hitbox.enabled = true;
        }

        disabledColliders.Clear();

        foreach (IceOverlay layer in iceOverlays)
        {
            if (layer.Renderer != null)
                layer.Renderer.enabled = false;
        }

        if (animator != null)
            animator.speed = savedAnimatorSpeed;

        if (opponent != null)
            opponent.enabled = true;

        RestoreLoopingParticles();
    }

    private void StopLoopingParticles()
    {
        GetComponentsInChildren<ParticleSystem>(false, particleBuffer);

        foreach (ParticleSystem particles in particleBuffer)
        {
            if (particles == null)
                continue;

            ParticleSystem.MainModule main = particles.main;

            if (!main.loop || !particles.isPlaying || particles.isPaused)
                continue;

            ParticleSystem.EmissionModule emission = particles.emission;

            stoppedParticles.Add(new StoppedParticle(
                particles, emission.enabled, main.stopAction));

            main.stopAction = ParticleSystemStopAction.None;
            emission.enabled = false;

            particles.Stop(
                false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        particleBuffer.Clear();
    }

    private void RestoreLoopingParticles()
    {
        foreach (StoppedParticle entry in stoppedParticles)
        {
            ParticleSystem particles = entry.System;

            if (particles == null)
                continue;

            ParticleSystem.MainModule main = particles.main;
            main.stopAction = entry.StopAction;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = entry.EmissionWasEnabled;

            if (particles.gameObject.activeInHierarchy)
                particles.Play(false);
        }

        stoppedParticles.Clear();
    }

    private void CreateIceOverlays(Material material)
    {
        SkinnedMeshRenderer[] sources =
            GetComponentsInChildren<SkinnedMeshRenderer>(true);

        foreach (SkinnedMeshRenderer source in sources)
        {
            Mesh mesh = source.sharedMesh;

            if (mesh == null || mesh.subMeshCount == 0)
                continue;

            GameObject layerObject = new GameObject("Freeze Ice Overlay");
            layerObject.layer = source.gameObject.layer;
            layerObject.transform.SetParent(source.transform, false);

            SkinnedMeshRenderer layer =
                layerObject.AddComponent<SkinnedMeshRenderer>();

            layer.enabled = false;
            layer.sharedMesh = mesh;
            layer.rootBone = source.rootBone;
            layer.bones = source.bones;
            layer.quality = source.quality;
            layer.localBounds = source.localBounds;
            layer.shadowCastingMode = ShadowCastingMode.Off;
            layer.receiveShadows = false;
            layer.renderingLayerMask = 1;

            var materials = new Material[mesh.subMeshCount];

            for (int i = 0; i < materials.Length; i++)
                materials[i] = material;

            layer.sharedMaterials = materials;
            iceOverlays.Add(new IceOverlay(source, layer));
        }
    }

    private void UpdateIceOpacity(float amount)
    {
        iceProperties.SetFloat(IceAmountId, Mathf.Clamp01(amount));

        foreach (IceOverlay layer in iceOverlays)
        {
            if (layer.Renderer != null && layer.Renderer.enabled)
                layer.Renderer.SetPropertyBlock(iceProperties);
        }
    }

    private readonly struct IceOverlay
    {
        public readonly SkinnedMeshRenderer Source;
        public readonly SkinnedMeshRenderer Renderer;

        public IceOverlay(
            SkinnedMeshRenderer source, SkinnedMeshRenderer renderer)
        {
            Source = source;
            Renderer = renderer;
        }
    }

    private readonly struct StoppedParticle
    {
        public readonly ParticleSystem System;
        public readonly bool EmissionWasEnabled;
        public readonly ParticleSystemStopAction StopAction;

        public StoppedParticle(
            ParticleSystem system,
            bool emissionWasEnabled,
            ParticleSystemStopAction stopAction)
        {
            System = system;
            EmissionWasEnabled = emissionWasEnabled;
            StopAction = stopAction;
        }
    }
}