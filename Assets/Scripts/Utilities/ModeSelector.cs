using UnityEngine;
using UnityEngine.InputSystem;

public class ModeSelector : MonoBehaviour
{
    private CompanionAgent companionAgent;

    private void Start()
    {
        companionAgent = FindFirstObjectByType<CompanionAgent>();
    }

    private void Update()
    {
        if (companionAgent == null)
            return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
            companionAgent.SetCooperationMode(CooperationMode.Baseline);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            companionAgent.SetCooperationMode(CooperationMode.Mimic);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame)
            companionAgent.SetCooperationMode(CooperationMode.Complement);
    }
}
