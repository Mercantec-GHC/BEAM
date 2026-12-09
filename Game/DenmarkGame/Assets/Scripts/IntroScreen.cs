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
        if (startAction == null || startAction.action == null) return;
        startAction.action.performed += StartGame;
        startAction.action.Enable();
    }

    private void OnDisable()
    {
        if (startAction == null || startAction.action == null) return;
        startAction.action.performed -= StartGame;
        startAction.action.Disable();
    }

    private void StartGame(InputAction.CallbackContext context)
    {
        LoadNextScene();
    }

    private void Update()
    {
        if (PlayerControls.ControllerStart) LoadNextScene();
    }

    private void LoadNextScene()
    {
        if (loading)
            return;

        loading = true;
        SceneManager.LoadScene(nextScene);
    }
}
