using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class IntroScreen : MonoBehaviour
{
    public InputActionReference startAction;
    public string nextScene = "CharacterSelection";

    private bool loading;

    private void OnEnable()
    {
        startAction.action.performed += StartGame;
        startAction.action.Enable();
    }

    private void OnDisable()
    {
        startAction.action.performed -= StartGame;
        startAction.action.Disable();
    }

    private void StartGame(InputAction.CallbackContext context)
    {
        if (loading)
            return;

        loading = true;
        SceneManager.LoadScene(nextScene);
    }
}