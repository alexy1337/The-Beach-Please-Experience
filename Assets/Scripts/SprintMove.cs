using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

/// <summary>
/// Sprint pentru deplasarea continua: cat timp e tinut apasat trackpad-ul stang
/// (click) sau Ctrl stanga in simulare (Shift e folosit de simulator), viteza se inmulteste cu sprintMultiplier.
/// Se pune pe acelasi obiect cu ContinuousMoveProvider.
/// </summary>
[RequireComponent(typeof(ContinuousMoveProvider))]
public class SprintMove : MonoBehaviour
{
    [Tooltip("De cate ori creste viteza la sprint.")]
    public float sprintMultiplier = 2f;

    [Tooltip("La fel, pentru mersul cu WASD din simulator (1,1 m/s normal, ~3 m/s la sprint).")]
    public float simulatorSprintMultiplier = 2.7f;

    [Tooltip("Cat de repede trece viteza intre mers si sprint (pe secunda).")]
    public float blend = 6f;

    ContinuousMoveProvider move;
    InputAction sprint;
    float baseSpeed;
    float current;

    void Awake()
    {
        move = GetComponent<ContinuousMoveProvider>();
        baseSpeed = move.moveSpeed;
        current = baseSpeed;

        sprint = new InputAction("Sprint", InputActionType.Button);
        sprint.AddBinding("<XRController>{LeftHand}/{Primary2DAxisClick}");
        sprint.AddBinding("<XRController>{LeftHand}/{PrimaryAxisClick}");
        sprint.AddBinding("<Keyboard>/leftCtrl");
    }

    void OnEnable() => sprint.Enable();

    void OnDisable()
    {
        sprint.Disable();
        if (move != null) move.moveSpeed = baseSpeed;
    }

    void OnDestroy() => sprint.Dispose();

    void Update()
    {
        float target = sprint.IsPressed() ? baseSpeed * sprintMultiplier : baseSpeed;
        current = Mathf.MoveTowards(current, target, blend * baseSpeed * Time.deltaTime);
        move.moveSpeed = current;

        // In simulator, WASD muta corpul direct (nu prin ContinuousMoveProvider)
        if (simulator == null) simulator = FindAnyObjectByType<XRInteractionSimulator>();
        if (simulator != null)
        {
            if (simBase < 0f) simBase = simulator.bodyTranslateMultiplier;
            float t = (current - baseSpeed) / Mathf.Max(0.0001f, baseSpeed * (sprintMultiplier - 1f));
            simulator.bodyTranslateMultiplier = simBase * Mathf.Lerp(1f, simulatorSprintMultiplier, t);
        }
    }

    XRInteractionSimulator simulator;
    float simBase = -1f;
}
