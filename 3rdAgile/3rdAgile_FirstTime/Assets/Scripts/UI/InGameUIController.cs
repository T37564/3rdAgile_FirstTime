// -----------------------------------------------------------------------------------
// ゲーム内のUIを管理するクラス
// InGameUIController.cs
// Create.by TakahashiSaya
//-----------------------------------------------------------------------------------
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public class InGameUIController : MonoBehaviour
{
    [Header("スコアUI")]
    [SerializeField] private ScoreUI scoreUI = null;

    [Header("スコア表示用のUIDocument")]
    [SerializeField] private UIDocument uiDocument = null;

    [SerializeField] private GameTimer gameTimer = null;

    // HPのUI
    private VisualElement[] hartUIs = null;
    // MoneyManagerの参照
    private MoneyManager moneyManager = null;

    private bool isScoreUIShown = false;


    // 接続切断メッセージのUI
    public VisualElement message = null;
    public Label amountText = null;

    // ゲーム終了時のUI
    public VisualElement endGame = null;

    /// <summary>
    /// 使用するUIを取得する
    /// </summary>
    private void OnEnable()
    {
        // UXML内からHPのVisualElementを取得
        VisualElement root = uiDocument.rootVisualElement;
        VisualElement hp = root.Q<VisualElement>("HP");
        amountText = root.Q<Label>("AmountText");
        message = root.Q<VisualElement>("DisconnectedMessage");
        endGame = root.Q<VisualElement>("EndGame");

        // 取得したHPの子要素をすべて取得
        hartUIs = hp.Children().ToArray();

        // シーン内のMoneyManagerを取得
        moneyManager = FindAnyObjectByType<MoneyManager>();
    }

    private void Update()
    {
        // ゲーム終了時のUI表示処理
        if (gameTimer != null && gameTimer.isGameEnd)
        {
            StartCoroutine(EndGameUIDisplay());
        }
    }

    /// <summary>
    /// プレイヤーHP表示更新処理
    /// </summary>
    public void PlayerHPDisplay(int playerHP)
    {
        for (int i = 0; i < hartUIs.Length; i++)
        {
            // 現在のHP以内のUIは表示する
            if (i < playerHP)
            {
                // UIを表示
                hartUIs[i].style.display = DisplayStyle.Flex;
            }
            else
            {
                // UIを非表示にする
                hartUIs[i].style.display = DisplayStyle.None;
            }
        }
    }


    /// <summary>
    /// スコアUIを表示する
    /// </summary>
    public void ShowScoreUI()
    {
        scoreUI.enabled = true;
    }

    /// <summary>
    /// ホストからの接続が切断されたときに表示するメッセージ
    /// </summary>
    public void DisplayDisconnectedMessage()
    {
        message.style.display = DisplayStyle.Flex;
    }

    /// <summary>
    /// スコアUIのスコア表示を更新する
    /// </summary>
    public void UpdateAmountText()
    {
        if (amountText == null) return;
        amountText.text = moneyManager.totalMoney.ToString();
    }

    private IEnumerator EndGameUIDisplay()
    {
        float opacity = endGame.style.opacity.value;

        if (opacity < 1.0f)
        {
            endGame.style.opacity = Mathf.Min(opacity + 0.05f, 1.0f);
        }
        else if (!isScoreUIShown)
        {
            yield return new WaitForSeconds(1.0f);
            ShowScoreUI();
            isScoreUIShown = true;
        }
    }
}
