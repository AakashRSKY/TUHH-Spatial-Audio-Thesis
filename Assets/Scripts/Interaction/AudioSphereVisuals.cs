using UnityEngine;

public class AudioSphereVisuals : MonoBehaviour
{
    [Header("Rotation")]
    [SerializeField] private Transform shell;
    [SerializeField] private float baseRotationSpeed = 20f;

    private AudioOrbAnimator orbAnimator;

    private float currentRotationSpeed;
    private float stateRotationMultiplier = 1f;

    private void Awake()
    {
        orbAnimator = GetComponent<AudioOrbAnimator>();

        currentRotationSpeed = baseRotationSpeed;

        SetState(InteractionState.Idle);
    }

    private void Update()
    {
        if (shell != null)
        {
            shell.Rotate(
                0f,
                currentRotationSpeed * stateRotationMultiplier * Time.deltaTime,
                0f,
                Space.Self);
        }
    }

    public void SetState(InteractionState state)
    {
        switch (state)
        {
            case InteractionState.Idle:
                stateRotationMultiplier = 60f;
                if (orbAnimator != null)
                    orbAnimator.SetSpeedMultiplier(60f);
                break;

            case InteractionState.Targeted:
                stateRotationMultiplier = 2f;
                if (orbAnimator != null)
                    orbAnimator.SetSpeedMultiplier(2f);
                break;

            case InteractionState.Grabbed:
                stateRotationMultiplier = 0.05f;
                if (orbAnimator != null)
                    orbAnimator.SetSpeedMultiplier(0.05f);
                break;

            case InteractionState.ForceFeedback:
                if (orbAnimator != null)
                    orbAnimator.SetSpeedMultiplier(0.05f);
                break;

            case InteractionState.Releasing:
                if (orbAnimator != null)
                    orbAnimator.SetSpeedMultiplier(2f);
                break;
        }
    }

    public void Pulse(bool active)
    {
        // Reserved for future use.
    }
}