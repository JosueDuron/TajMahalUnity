using UnityEngine;

/// <summary>Optional rain effect that follows the current scene lighting.</summary>
public sealed class TajMahalRain : MonoBehaviour
{
    public ParticleSystem particles;
    public TajMahalLighting lighting;
    public TajMahalCameraController cameraController;
    public Camera viewCamera;
    public Bounds siteBounds;
    public bool isRaining;

    ParticleSystem.EmissionModule emission;
    ParticleSystem.ShapeModule shape;
    float baseRate;

    void Awake()
    {
        if (!particles) particles = GetComponent<ParticleSystem>();
        if (particles)
        {
            emission = particles.emission;
            shape = particles.shape;
            baseRate = emission.rateOverTime.constant;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha5)) SetRain(!isRaining);
        if (!isRaining || !particles) return;

        bool sheltered = cameraController && cameraController.firstPerson &&
                         viewCamera && Physics.Raycast(viewCamera.transform.position, Vector3.up,
                             8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        // Keep one broad emitter over the complete landscaped estate in both
        // camera modes. The previous orbit-size cap only rained over a patch.
        transform.position = new Vector3(siteBounds.center.x,
            siteBounds.max.y + 30f, siteBounds.center.z);
        shape.scale = new Vector3(siteBounds.size.x*1.04f,.1f,siteBounds.size.z*1.04f);
        emission.rateOverTime = sheltered ? 0f : baseRate;

        if (sheltered)
        {
            if (particles.isPlaying) particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        else if (!particles.isPlaying) particles.Play();

        if (lighting)
        {
            var main = particles.main;
            main.startColor = lighting.RainTint;
        }
    }

    public void SetRain(bool enabled)
    {
        isRaining = enabled;
        if (!particles) return;
        if (enabled)
        {
            particles.Play(true);
        }
        else
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
