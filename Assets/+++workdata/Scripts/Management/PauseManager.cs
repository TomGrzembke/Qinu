using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance;

    [SerializeField] GameObject objectToToggle;

    PlayerInputActions inputActions;
    CursorLockMode lastCursorState;
    bool paused;
    public bool Paused => paused;

    void Awake()
    {
        Instance = this;
        inputActions = new();

        inputActions.Player.Pause.performed += ctx => PauseLogic();
        inputActions.UserInterface.Back.performed += ctx => QueueClosePause();

        lastCursorState = Cursor.lockState;
    }

    public void OnEnable()
    {
        inputActions.Enable();
    }

    public void OnDisable()
    {
        inputActions.Disable();
    }

    public void PauseLogic()
    {
        PauseLogic(!paused);
    }

    public void QueueClosePause()
    {
        StartCoroutine(ClosePauseRoutine());
        IEnumerator ClosePauseRoutine()
        {
            yield return null;
            PauseLogic(false);
        }
    }

    public void PauseLogic(bool _paused)
    {
        if(_paused == paused) return;
        paused = _paused;

        if (paused && SceneLoader.IsSceneLoaded("3_MainMenu")) return;

        TimeScaler.Instance.SetPaused(paused); //Could slowmow blend this 

        objectToToggle.SetActive(paused);

        HandleCursor();
    }

    void HandleCursor()
    {
        if (paused)
        {
            lastCursorState = Cursor.lockState;
            InputManager.Instance.ShowCursor();
            return;
        }

        if (lastCursorState != CursorLockMode.Locked) return;

        InputManager.Instance.HideCursor();
        lastCursorState = Cursor.lockState;
    }
}