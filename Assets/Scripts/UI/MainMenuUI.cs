using UnityEngine;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject freePlayPanel;

    [Header("Main Buttons")]
    [SerializeField] private Button testModeButton;
    [SerializeField] private Button freePlayButton;
    [SerializeField] private Button openStatsFolderButton;

    [Header("Free Play Buttons")]
    [SerializeField] private Button baselineButton;
    [SerializeField] private Button mimicButton;
    [SerializeField] private Button complementButton;
    [SerializeField] private Button noCompanionButton;
    [SerializeField] private Button backButton;

    private void Start()
    {
        testModeButton.onClick.AddListener(OnTestModeClicked);
        freePlayButton.onClick.AddListener(OnFreePlayClicked);
        openStatsFolderButton.onClick.AddListener(OnOpenStatsFolderClicked);

        baselineButton.onClick.AddListener(() => StartFreePlay(CooperationMode.Baseline));
        mimicButton.onClick.AddListener(() => StartFreePlay(CooperationMode.Mimic));
        complementButton.onClick.AddListener(() => StartFreePlay(CooperationMode.Complement));
        noCompanionButton.onClick.AddListener(() => StartFreePlay(null));
        backButton.onClick.AddListener(OnBackClicked);

        mainPanel.SetActive(true);
        freePlayPanel.SetActive(false);
    }

    private void OnTestModeClicked()
    {
        mainPanel.SetActive(false);
        GameModeManager.Instance.StartTestMode();
    }

    private void OnFreePlayClicked()
    {
        mainPanel.SetActive(false);
        freePlayPanel.SetActive(true);
    }

    private void StartFreePlay(CooperationMode? mode)
    {
        freePlayPanel.SetActive(false);
        GameModeManager.Instance.StartFreePlay(mode);
    }

    private void OnBackClicked()
    {
        freePlayPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    private void OnOpenStatsFolderClicked()
    {
        Application.OpenURL("file://" + Application.persistentDataPath);
    }

    public void Show()
    {
        freePlayPanel.SetActive(false);
        mainPanel.SetActive(true);
    }
}
