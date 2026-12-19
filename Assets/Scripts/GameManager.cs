using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public bool isGameOver = false;
    public bool isPaused = false;
    public int parryCount = 0;
    public UIManager uiManager;

    public AudioSource music;
    public AudioClip phase2Music;
    public AudioSource audioSource;
    public AudioClip winSound;
    public AudioClip loseSound;

    float fightTime = 0f;

    void Update()
    {
        if (isGameOver == false && isPaused == false)
            fightTime += Time.deltaTime;

        if (Keyboard.current.escapeKey.wasPressedThisFrame && isGameOver == false)
        {
            if (isPaused)
                Resume();
            else
                Pause();
        }

        if ((uiManager.endScreen.activeSelf || isPaused) && Keyboard.current.rKey.wasPressedThisFrame)
            RestartTheGame();
    }

    void Pause()
    {
        isPaused = true;
        Time.timeScale = 0;
        music.Pause();
        uiManager.pauseScreen.SetActive(true);
    }

    void Resume()
    {
        isPaused = false;
        Time.timeScale = 1;
        music.UnPause();
        uiManager.pauseScreen.SetActive(false);
    }

    public void Win()
    {
        if (isGameOver == false)
            StartCoroutine(EndGame("YOU WIN", "The forest is quiet again.", winSound));
    }

    public void Lose()
    {
        if (isGameOver == false)
            StartCoroutine(EndGame("YOU LOSE", "The mist has taken you...", loseSound));
    }

    IEnumerator EndGame(string title, string message, AudioClip sound)
    {
        isGameOver = true;
        HitStop(0.5f);
        yield return new WaitForSeconds(1.8f);
        music.Stop();
        audioSource.PlayOneShot(sound, 0.9f);

        int seconds = (int)fightTime;
        string stats = "TIME " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "      PARRIES " + parryCount;
        uiManager.ShowEndScreen(title, message + "\n<size=27>" + stats + "</size>");
    }

    public void RestartTheGame()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void PlayPhase2Music()
    {
        music.clip = phase2Music;
        music.Play();
    }

    public void HitStop(float seconds)
    {
        StartCoroutine(SlowTime(seconds));
    }

    IEnumerator SlowTime(float seconds)
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(seconds);
        if (isPaused == false)
            Time.timeScale = 1;
    }
}
