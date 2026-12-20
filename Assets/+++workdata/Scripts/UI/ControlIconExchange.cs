using UnityEngine;
using UnityEngine.InputSystem;
using LastInputType = InputType.LastInputType;

public class ControlIconExchange : MonoBehaviour
{
    [SerializeField] GameObject xboxObject;
    [SerializeField] GameObject playStationObject;
    [SerializeField] GameObject switchObject;
    [SerializeField] GameObject mouseObject;

    void OnEnable()
    {
        InputType.Instance.OnLastInputChanged += HandleInputChanged;
    }

    void OnDisable()
    {
        InputType.Instance.OnLastInputChanged -= HandleInputChanged;
    }

    void HandleInputChanged(LastInputType inputType, InputDevice device)
    {
        HandleControlObjects(inputType);
    }


    void HandleControlObjects(LastInputType inputType)
    {
        xboxObject.SetActive(inputType == LastInputType.Xbox);
        playStationObject.SetActive(inputType == LastInputType.PlayStation);
        switchObject.SetActive(inputType == LastInputType.Switch);
        mouseObject.SetActive(inputType == LastInputType.KeyboardAndMouse);
    }
}
