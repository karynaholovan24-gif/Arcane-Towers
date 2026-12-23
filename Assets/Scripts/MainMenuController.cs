using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    public GameObject mainButtons;
    public GameObject howToPlayPanel;
    public GameObject settingsPanel;
    public Slider volumeSlider;

    void Awake()
    {
        if (mainButtons == null) return;

        foreach (Image image in mainButtons.GetComponentsInChildren<Image>(true))
        {
            if (image.gameObject.name == "Artwork")
                image.alphaHitTestMinimumThreshold = 0.1f;
        }
    }

    void Start()
    {
        if (mainButtons != null) mainButtons.SetActive(true);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(AudioListener.volume);
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("SampleScene");
    }

    public void ShowHowToPlay()
    {
        if (mainButtons != null) mainButtons.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
    }

    public void ShowSettings()
    {
        if (mainButtons != null) mainButtons.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void ClosePanels()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (mainButtons != null) mainButtons.SetActive(true);
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
    }

    public void ExitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
