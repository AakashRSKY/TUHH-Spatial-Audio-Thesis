using UnityEngine;
using TMPro;

public class AudioSphereManager : MonoBehaviour
{
    [Header("Orb Renderers")]
    [SerializeField] private MeshRenderer coreRenderer;
    [SerializeField] private MeshRenderer shellRenderer;
    [SerializeField] private MeshRenderer glowRenderer;

    [SerializeField] private AudioSourceData sourceData;
    public AudioSourceData SourceData => sourceData;

    [SerializeField] private GameObject nameCanvas;
    [SerializeField] private TMP_Text nameLabel;
    
    [Header("Managers")]
    [SerializeField] private AudioManager audioManager;
    [Header("Haptic Audio Reactivity")]
    [SerializeField] private float hapticGain = 4f;
    [SerializeField] private int hapticSampleSize = 256; // must be power of 2

    private float[] _hapticSamples;

    private AudioSphereVisuals visuals;
    private InteractionManager interactionManager;

    private Vector3 originalScale;

    [Header("Scale")]
    [SerializeField] private float idleScaleMultiplier = 1f;
    [SerializeField] private float scaleSmoothSpeed = 8f;

    [Header("UI")]
    [SerializeField] private AudioControlPanelAnimator panelAnimator;

    [SerializeField] private float smoothTime = 0.15f;
    private Vector3 grabVelocity;

    private InteractionState currentState = InteractionState.Idle;

    private Rigidbody rb;

    private void Awake()
    {
        interactionManager = FindAnyObjectByType<InteractionManager>();
        visuals = GetComponent<AudioSphereVisuals>();
        ChangeState(InteractionState.Idle);

        if (rb != null)
            rb.useGravity = false; // orbs shouldn't fall under gravity
        _hapticSamples = new float[hapticSampleSize];
    }

    private void Start()
    {
        originalScale = transform.localScale;

        transform.localScale = originalScale * idleScaleMultiplier;

        if (sourceData != null)
        {
            nameLabel.text = sourceData.deviceName;
        }
    }

    private void Update()
    {
        // Scale behaviour
        Vector3 targetScale = originalScale;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.deltaTime * scaleSmoothSpeed);
        
        // Drive music haptics while this orb is held
        if (currentState == InteractionState.Grabbed
            && sourceData != null
            && sourceData.audioSource != null
            && sourceData.audioSource.isPlaying
            && HapticBLEManager.Instance != null)
        {
            sourceData.audioSource.GetOutputData(_hapticSamples, 0);

            float sum = 0f;
            for (int i = 0; i < _hapticSamples.Length; i++)
                sum += _hapticSamples[i] * _hapticSamples[i];

            float rms = Mathf.Sqrt(sum / _hapticSamples.Length);
            float amplitude01 = Mathf.Clamp01(rms * hapticGain);

            HapticBLEManager.Instance.SetAllAmplitudes(amplitude01);
        }
    }

    public void ReturnHome()
    {
        if (rb != null)
            rb.isKinematic = true;

        ChangeState(InteractionState.Idle);

        if (panelAnimator != null)
        {
            panelAnimator.Hide();

        }
    }

    // Wire this to "When Select" on the Interactable Unity Event Wrapper
    public void OnGrabbedISDK()
    {
        Grab();
    }

    // Wire this to "When Unselect" on the Interactable Unity Event Wrapper
    public void OnReleasedISDK()
    {
        Release();
    }

    private void ChangeState(InteractionState newState)
    {
        currentState = newState;

        if (visuals != null)
        {
            visuals.SetState(currentState);
        }
    }

    public void SetTargeted(bool targeted)
    {
        if (currentState == InteractionState.Grabbed)
            return;
        
        if (nameCanvas != null)
        {
            nameCanvas.SetActive(targeted);
        }

        ChangeState(targeted ?
            InteractionState.Targeted :
            InteractionState.Idle);
    }

    public bool IsGrabbed()
    {
        return currentState == InteractionState.Grabbed;
    }

    public void Grab()
    {
        if (currentState == InteractionState.Grabbed)
            return;

        ChangeState(InteractionState.Grabbed);
        if (HapticBLEManager.Instance != null)
        {
            Debug.Log("GRAB");
            HapticBLEManager.Instance.SendGrabPulse();
        }

        interactionManager.SetCurrentGrabbedOrb(this);
        audioManager.SelectSource(sourceData);

        if (panelAnimator != null)
        {
            panelAnimator.Show(transform);
        }

        if (nameCanvas != null)
        nameCanvas.SetActive(false);
    }

    public void Release()
    {
        if (currentState != InteractionState.Grabbed)
            return;
        
        if (nameCanvas != null)
        nameCanvas.SetActive(false);

        ChangeState(InteractionState.Idle);

        if (HapticBLEManager.Instance != null)
        {
            Debug.Log("RELEASE");
            HapticBLEManager.Instance.SendReleasePulse();
        }

        if (panelAnimator != null)
        {
            panelAnimator.Hide();
        }
    }

    public void Deselect()
    {
        if(currentState == InteractionState.Grabbed)
            ReturnHome();

        ChangeState(InteractionState.Idle);
    }

    public void SetHomePosition(Vector3 position)
    {
        //originalPosition = position;
    }
}