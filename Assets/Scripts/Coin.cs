using UnityEngine;

public class Coin : MonoBehaviour
{
    public float spinSpeed = 120f;
    public float bobAmplitude = 0.25f;
    public float bobSpeed = 2.5f;
    public bool standVertically = true;
    public Vector3 uprightEuler = new Vector3(90f, 0f, 0f);
    public Material sparkMaterial;
    private Vector3 startPosition;
    private float randomPhase;
    private bool isCollected = false;

    void Start()
    {
        startPosition = transform.position;
        randomPhase = Random.Range(0f, Mathf.PI * 2f);
        if (standVertically) {
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Quaternion.Euler(uprightEuler);
        }
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed + randomPhase) * bobAmplitude;
        transform.position = new Vector3(startPosition.x, newY, startPosition.z);
    }

    public bool Collect()
    {
        if (isCollected) return false;
        isCollected = true;
        SpawnGoldSparks();
        Destroy(gameObject);
        return true;
    }

    private void SpawnGoldSparks()
    {
        GameObject fxObj = new GameObject("CoinSparkFX");
        fxObj.transform.position = transform.position;
        ParticleSystem ps = fxObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.duration = 0.35f;
        main.startLifetime = 0.45f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.32f);
        main.startColor = new Color(1f, 0.85f, 0.15f, 1f);
        main.gravityModifier = 0.6f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 20) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f;
        ParticleSystemRenderer psr = fxObj.GetComponent<ParticleSystemRenderer>();
        if (sparkMaterial != null) {
            psr.sharedMaterial = sparkMaterial;
        }
        else {
            Renderer coinRenderer = GetComponentInChildren<Renderer>();
            if (coinRenderer != null) psr.sharedMaterial = coinRenderer.sharedMaterial;
        }

        ps.Play();
        Destroy(fxObj, 1.5f);
    }
}