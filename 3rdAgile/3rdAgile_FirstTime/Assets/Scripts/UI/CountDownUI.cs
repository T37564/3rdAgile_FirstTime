// -----------------------------------------------------------------------------------
// ゲーム開始前のカウントダウンをする処理
// CountDownUI.cs
// Create.by TakahashiSaya
//-----------------------------------------------------------------------------------
using DG.Tweening;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CountDownUI : MonoBehaviour
{
    // 説明文表示時間
    private readonly int GAME_DESCRIPTION_DISPLAY_TIME = 5;
    // カウントダウンの秒数
    private readonly int COUNTDOWN_START_VALUE = 3;

    // カウントダウンの秒感覚
    private readonly float COUNTDOWN_INTERVAL_SECONDS = 1.0f;
    private readonly float START_MESSAGE_DURATION_SECONDS = 0.3f;

    // 使用するフォントのサイズ
    private readonly float COUNTDOWN_MAX_FONT_SIZE = 380.0f;
    // 使用するフォントのサイズ
    private readonly float START_MESSAGE_FONT_SIZE = 100.0f;

    // カウントダウンが終了したかどうかのフラグ
    public static bool isCountDownFinished = false;

    public static event System.Action OnCountDownFinished;

    [Header("カウントダウン時に使用するテキスト")]
    [SerializeField] private TextMeshProUGUI countText = null;

    [Header("カウントダウン時に使用する背景")]
    [SerializeField] private Image countDownBackImage = null;

    [Header("カウントダウン時に使用する背景")]
    [SerializeField] private GameObject countDownCanvas = null;

    [Header("ゲーム説明文")]
    [SerializeField] private Image gameDescription = null;

    private void Awake()
    {
        countText.enabled = false;
    }

    /// <summary>
    /// カウントダウン開始処理
    /// </summary>
    private void Start()
    {
        StartCoroutine(PlayCountDown());
    }



    /// <summary>
    /// カウントダウン処理
    /// </summary>
    private IEnumerator PlayCountDown()
    {
        gameDescription.enabled = true;

        yield return new WaitForSeconds(GAME_DESCRIPTION_DISPLAY_TIME);

        gameDescription.enabled = false;

        countText.enabled = true;
        // テキストの初期化
        countText.text = COUNTDOWN_START_VALUE.ToString();
        // サイズの初期化
        countText.fontSize = COUNTDOWN_MAX_FONT_SIZE;

        // カウントダウンスタート
        for (int i = 0; i < COUNTDOWN_START_VALUE; i++)
        {
            countText.text = (COUNTDOWN_START_VALUE - i).ToString();
            countText.DOFade(0.0f, COUNTDOWN_INTERVAL_SECONDS);
            yield return new WaitForSeconds(COUNTDOWN_INTERVAL_SECONDS);
            countText.color = Color.white;
        }

        // 探検開始テキスト表示
        countText.fontSize = START_MESSAGE_FONT_SIZE;
        countText.text = "探検開始!!";
        yield return new WaitForSeconds(START_MESSAGE_DURATION_SECONDS);
        countText.DOFade(0.0f, START_MESSAGE_DURATION_SECONDS);
        countDownBackImage.DOFade(0.0f, START_MESSAGE_DURATION_SECONDS);

        countDownCanvas.SetActive(false);

        // カウントダウン終了フラグを立てる
        isCountDownFinished = true;
        OnCountDownFinished?.Invoke();
    }
}
