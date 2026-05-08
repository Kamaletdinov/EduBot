using UnityEngine;
using UnityEngine.InputSystem;

public class HatController : MonoBehaviour
{
    [Header("Объекты шляп")]
    [Tooltip("Объект короны")]
    public GameObject crownHat;
    
    [Tooltip("Объект ковбойской шляпы")]
    public GameObject cowboyHat;

    [Header("Текущее состояние")]
    [Tooltip("0 - без шляпы, 1 - корона, 2 - ковбой")]
    public int currentState = 0;

    void Start()
    {
        UpdateHats();
    }

    public void NextHat()
    {
        currentState = (currentState + 1) % 3;
        UpdateHats();
    }

    public void SetHatState(int state)
    {
        currentState = Mathf.Clamp(state, 0, 2);
        UpdateHats();
    }

    void UpdateHats()
    {

        if (crownHat != null)
            crownHat.SetActive(false);
        if (cowboyHat != null)
            cowboyHat.SetActive(false);

        if (currentState == 1 && crownHat != null)
        {
            crownHat.SetActive(true);
        }

        else if (currentState == 2 && cowboyHat != null)
        {
            cowboyHat.SetActive(true);
        }

        Debug.Log("Текущее состояние шляпы: " + GetStateName());
    }


    string GetStateName()
    {
        switch (currentState)
        {
            case 0: return "Без шляпы";
            case 1: return "Корона";
            case 2: return "Ковбой";
            default: return "Неизвестно";
        }
    }
    void Update()
    {
        if (Keyboard.current[Key.Digit1].wasPressedThisFrame || 
            Keyboard.current[Key.Numpad1].wasPressedThisFrame)
        {
            SetHatState(0);
        }
        else if (Keyboard.current[Key.Digit2].wasPressedThisFrame || 
                Keyboard.current[Key.Numpad2].wasPressedThisFrame)
        {
            SetHatState(1);
        }
        else if (Keyboard.current[Key.Digit3].wasPressedThisFrame || 
                Keyboard.current[Key.Numpad3].wasPressedThisFrame)
        {
            SetHatState(2);
        }
    }


}