using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameplayHUD : MonoBehaviour
{
    [Header("Health")]
    public Image healthFill;
    public TMP_Text healthText;

    [Header("Wave Info")]
    public TMP_Text waveText;
    public TMP_Text enemiesText;
    public TMP_Text statusText;

    [Header("Ammo")]
    public TMP_Text ammoText;

    [Header("Crosshair / Spectator")]
    public GameObject crosshair;
    public TMP_Text spectatorText;

    [Header("Game Over")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverTitle;
    public TMP_Text gameOverSubtitle;
    public Button returnToMenuButton;

    [Header("Revive")]
    public GameObject reviveButton;
    public TMP_Text reviveText;

    private PlayerHealth localHealth;
    private WaveManager waveManager;

    private void Start()
    {
        if (returnToMenuButton != null)
            returnToMenuButton.onClick.AddListener(ReturnToMenu);

        if (reviveButton != null)
        {
            reviveButton.GetComponent<Button>().onClick.AddListener(MockRevive);
            reviveButton.SetActive(false);
        }

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (spectatorText != null) spectatorText.gameObject.SetActive(false);

        EnsureAmmoText();
    }

    private void EnsureAmmoText()
    {
        if (ammoText != null)
            return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
            return;

        GameObject textObject = new GameObject("AmmoText", typeof(RectTransform));
        textObject.transform.SetParent(canvas.transform, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-30f, 26f);
        rect.sizeDelta = new Vector2(420f, 60f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();

        if (waveText != null)
        {
            text.font = waveText.font;
            text.fontSize = waveText.fontSize;
            text.fontStyle = waveText.fontStyle;
            text.color = waveText.color;
            text.alignment = TextAlignmentOptions.BottomRight;
        }
        else
        {
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 32f;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.BottomRight;
        }

        text.raycastTarget = false;
        text.text = string.Empty;
        textObject.AddComponent<TextBackground>();
        ammoText = text;
    }

    private void Update()
    {
        if (localHealth == null) localHealth = PlayerHealth.Local;
        if (waveManager == null) waveManager = WaveManager.Instance;

        bool dead = localHealth != null && localHealth.IsDead;
        if (reviveButton != null && reviveButton.activeSelf != dead)
            reviveButton.SetActive(dead);

        bool gameEnded = waveManager != null && (waveManager.GameOver || waveManager.Victory);

        if (gameOverPanel != null && gameOverPanel.activeSelf != gameEnded)
            gameOverPanel.SetActive(gameEnded);

        UpdateCursor(gameEnded);
        UpdateHealth();
        UpdateAmmo();
        UpdateWaveInfo();
        UpdateStatus(gameEnded);
        UpdateCrosshairAndSpectator(gameEnded);

        if (gameEnded)
            UpdateGameOverText();
    }

    private void UpdateCursor(bool gameEnded)
    {
        if (gameEnded)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void UpdateHealth()
    {
        if (localHealth == null)
            return;

        if (healthFill != null)
            healthFill.fillAmount = localHealth.Health01;

        if (healthText != null)
            healthText.text = Mathf.CeilToInt(localHealth.Health) + " / " + Mathf.CeilToInt(localHealth.MaxHealth);
    }

    private void UpdateAmmo()
    {
        if (ammoText == null)
            return;

        PlayerWeapon weapon = PlayerWeapon.Local;
        ammoText.text = weapon != null ? weapon.AmmoDisplay : string.Empty;
    }

    private void UpdateWaveInfo()
    {
        if (waveManager == null)
            return;

        if (waveText != null)
        {
            if (waveManager.CurrentWave <= 0)
                waveText.text = "GET READY";
            else
                waveText.text = "WAVE " + waveManager.CurrentWave + " / " + waveManager.TotalWaves;
        }

        if (enemiesText != null)
            enemiesText.text = "ENEMIES: " + waveManager.EnemiesRemaining;
    }

    private void UpdateStatus(bool gameEnded)
    {
        if (statusText == null)
            return;

        if (gameEnded)
        {
            statusText.text = "";
            return;
        }

        if (waveManager == null)
        {
            statusText.text = "WAITING FOR GAME...";
            return;
        }

        switch (waveManager.Phase)
        {
            case WavePhase.WaitingForPlayers:
                statusText.text = "WAITING FOR PLAYERS...";
                break;
            case WavePhase.Countdown:
                statusText.text = "FIRST WAVE IN " + Mathf.CeilToInt(waveManager.Countdown);
                break;
            case WavePhase.Spawning:
            case WavePhase.Fighting:
                statusText.text = "SURVIVE";
                break;
            case WavePhase.Intermission:
                statusText.text = "WAVE CLEARED - NEXT IN " + Mathf.CeilToInt(waveManager.Countdown);
                break;
            case WavePhase.Victory:
                statusText.text = "VICTORY";
                break;
            case WavePhase.GameOver:
                statusText.text = "GAME OVER";
                break;
        }
    }

    private void UpdateCrosshairAndSpectator(bool gameEnded)
    {
        bool dead = localHealth != null && localHealth.IsDead;

        if (spectatorText != null)
            spectatorText.gameObject.SetActive(dead && !gameEnded);

        if (crosshair != null)
            crosshair.SetActive(!dead && !gameEnded);

        if (SpectatorCamera.Instance != null && gameEnded)
            SpectatorCamera.Instance.controlsEnabled = false;
    }

    private void UpdateGameOverText()
    {
        if (waveManager == null)
            return;

        if (waveManager.Victory)
        {
            if (gameOverTitle != null) gameOverTitle.text = "VICTORY";
            if (gameOverSubtitle != null) gameOverSubtitle.text = "The desert blooms again. All waves survived.";
        }
        else if (waveManager.GameOver)
        {
            if (gameOverTitle != null) gameOverTitle.text = "GAME OVER";
            if (gameOverSubtitle != null) gameOverSubtitle.text = "Both players have fallen.";
        }
    }

    private void MockRevive()
    {
        if (reviveText != null)
            reviveText.text = "COMING SOON";

        if (reviveButton != null)
            reviveButton.GetComponent<Button>().interactable = false;
    }

    private void ReturnToMenu()
    {
        if (GameplayBootstrap.Instance != null)
            GameplayBootstrap.Instance.ReturnToMenu();
        else
            SceneManager.LoadScene(GameplayLauncher.MenuSceneName);
            // SceneManager.LoadScene("MainMenu");
    }
}
