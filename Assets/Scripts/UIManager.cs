using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public TMP_Text bannerText;
    public Image flashImage;
    public GameObject controlsHint;

    public GameObject endScreen;
    public TMP_Text titleText;
    public TMP_Text messageText;
    public GameObject pauseScreen;

    void Start()
    {
        endScreen.SetActive(false);
        pauseScreen.SetActive(false);

        flashImage.color = new Color(0.02f, 0.04f, 0.03f, 1);

        bannerText.text = "<size=36>GUARDIAN OF THE MISTY WOODS</size>\nWOODEN ARAKOCRA";
        Invoke("HideBanner", 2.6f);
        Invoke("HideHint", 10f);
    }

    void Update()
    {
        Color color = flashImage.color;
        color.a = Mathf.Lerp(color.a, 0, Mathf.Min(3 * Time.deltaTime, 0.1f));
        flashImage.color = color;
    }

    public void ShowBanner(string text)
    {
        CancelInvoke("HideBanner");
        bannerText.text = text;
        Invoke("HideBanner", 1.2f);
    }

    void HideBanner()
    {
        bannerText.text = "";
    }

    void HideHint()
    {
        controlsHint.SetActive(false);
    }

    public void Flash(Color color)
    {
        flashImage.color = color;
    }

    public void ShowEndScreen(string title, string message)
    {
        titleText.text = title;
        messageText.text = message;
        controlsHint.SetActive(false);
        endScreen.SetActive(true);
    }
}
