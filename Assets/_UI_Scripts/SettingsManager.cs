using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SettingsManager : MonoBehaviour
{
    public Slider volumeSlider;
    public Toggle fullscreenToggle;

    // поля для сброса прогресса
    public Button resetProgressButton;
    public GameObject confirmationDialog;

    void Start()
    {
        volumeSlider.value = PlayerPrefs.GetFloat("Volume", 1f);
        fullscreenToggle.isOn = PlayerPrefs.GetInt("Fullscreen", 1) == 1;

        AudioListener.volume = volumeSlider.value;
        Screen.fullScreen = fullscreenToggle.isOn;

        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);

        // Настройка кнопки сброса
        if (resetProgressButton != null)
            resetProgressButton.onClick.AddListener(ShowResetConfirmation);

        // Скрываем диалог, после кнопки сброса, при старте
        if (confirmationDialog != null)
            confirmationDialog.SetActive(false);
    }

    void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("Volume", value);
        PlayerPrefs.Save();
    }

    void OnFullscreenChanged(bool isFull)
    {
        Screen.fullScreen = isFull;
        PlayerPrefs.SetInt("Fullscreen", isFull ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void BackToMenu()
    {
        SceneManager.LoadScene(0); // MainMenu индекс 0
    }

    //-------------Методы для работы со сбросом прогресса--------------------
    void ShowResetConfirmation()
    {
        if (confirmationDialog != null)
            confirmationDialog.SetActive(true);
    }

    public void ConfirmResetProgress()
    {
        ProgressManager.ResetGameProgress(); // сбрасываем звёзды, коды, блокировку уровней

        // Скрываем диалог
        if (confirmationDialog != null)
            confirmationDialog.SetActive(false);

        // Уведомление в Debug.Log
        Debug.Log("Прогресс сброшен! Возврат в главное меню...");

        // Возвращаемся в главное меню (чтобы изменения вступили в силу)
        SceneManager.LoadScene(0);
    }

    public void CancelResetProgress()
    {
        if (confirmationDialog != null)
            confirmationDialog.SetActive(false);
    }
}