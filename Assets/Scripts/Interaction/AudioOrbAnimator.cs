using UnityEngine;

public class AudioOrbAnimator : MonoBehaviour
{
    [Header("Rings")]
    [SerializeField] private Transform ring1;
    [SerializeField] private Transform ring2;
    [SerializeField] private Transform ring3;

    [Header("Swirls")]
    [SerializeField] private Transform swirl1;
    [SerializeField] private Transform swirl2;
    [SerializeField] private Transform swirl3;

    [Header("Shards")]
    [SerializeField] private Transform[] shards;

    [Header("Base Speeds")]
    [SerializeField] private float ring1Speed = 40f;
    [SerializeField] private float ring2Speed = -30f;
    [SerializeField] private float ring3Speed = 20f;

    [SerializeField] private float swirl1Speed = 18f;
    [SerializeField] private float swirl2Speed = -24f;
    [SerializeField] private float swirl3Speed = 12f;

    [Header("Shard Rotation")]
    [SerializeField] private float minShardSpeed = 8f;
    [SerializeField] private float maxShardSpeed = 20f;

    private float speedMultiplier = 1f;

    private Vector3[] shardAxes;
    private float[] shardSpeeds;

    private void Awake()
    {
        if (shards != null)
        {
            shardAxes = new Vector3[shards.Length];
            shardSpeeds = new float[shards.Length];

            for (int i = 0; i < shards.Length; i++)
            {
                shardAxes[i] = Random.onUnitSphere;
                shardSpeeds[i] = Random.Range(minShardSpeed, maxShardSpeed);

                if (Random.value > 0.5f)
                    shardSpeeds[i] *= -1f;
            }
        }
    }

    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }

    private void Update()
    {
        RotatePart(ring1, Vector3.up, ring1Speed * speedMultiplier);
        RotatePart(ring2, Vector3.right, ring2Speed * speedMultiplier);
        RotatePart(ring3, Vector3.up, ring3Speed * speedMultiplier);

        RotatePart(swirl1, Vector3.up, swirl1Speed * speedMultiplier);
        RotatePart(swirl2, Vector3.up, swirl2Speed * speedMultiplier);
        RotatePart(swirl3, Vector3.up, swirl3Speed * speedMultiplier);

        if (shards != null)
        {
            for (int i = 0; i < shards.Length; i++)
            {
                if (shards[i] == null)
                    continue;

                // Orbit around the center of the orb
                shards[i].RotateAround(
                    transform.position,
                    shardAxes[i],
                    shardSpeeds[i] * speedMultiplier * Time.deltaTime);

                // Optional: spin a little on their own axis
                shards[i].Rotate(
                    Vector3.up,
                    10f * speedMultiplier * Time.deltaTime,
                    Space.Self);
            }
        }
    }

    private void RotatePart(Transform part, Vector3 axis, float speed)
    {
        if (part == null)
            return;

        part.Rotate(axis, speed * Time.deltaTime, Space.Self);
    }
}