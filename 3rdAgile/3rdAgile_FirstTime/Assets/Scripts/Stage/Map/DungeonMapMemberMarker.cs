using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Network.Player;

public class DungeonMapMemberMarker : MonoBehaviour
{
    [Header("Map References")]
    [SerializeField]
    private DungeonMapGenerater mapGenerator;

    [SerializeField]
    private Image memberMarkerPrefab;

    [Header("Marker Colors")]
    [SerializeField]
    private Color normalColor = Color.white;

    [SerializeField]
    private Color deadColor = Color.red;

    [SerializeField]
    private Color holdingColor = Color.cyan;

    // プレイヤーとマーカーの紐づけ
    private readonly Dictionary<PlayerController, Image> memberMarkers = new();

    // 削除対象を一時的に保存
    private readonly List<PlayerController> removedMembers = new();

    private void Start()
    {
        PlayerController[] controllers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);

        foreach (PlayerController controller in controllers)
        {
            RegisterMember(controller);
        }
    }

    /// <summary>
    /// 仲間をマップに登録する
    /// </summary>
    public void RegisterMember(PlayerController member)
    {
        if (member == null) return;
        if (member.Object == null || !member.Object.IsValid) return;
        // 自分自身は登録しない
        if (member.Object.HasInputAuthority) return;
        if (memberMarkers.ContainsKey(member)) return;

        Image marker = Instantiate(memberMarkerPrefab, mapGenerator.MapRect);

        marker.gameObject.SetActive(false);

        memberMarkers.Add(member, marker);
    }

    /// <summary>
    /// 仲間の登録を解除する
    /// </summary>
    public void UnregisterMember(PlayerController member)
    {
        if (!memberMarkers.TryGetValue(member, out var marker)) return;

        if (marker != null)
        {
            Destroy(marker.gameObject);
        }

        memberMarkers.Remove(member);
    }

    private void LateUpdate()
    {
        removedMembers.Clear();

        foreach (var pair in memberMarkers)
        {
            PlayerController member = pair.Key;
            Image marker = pair.Value;

            // Despawn・破棄されたプレイヤーの検出
            if (member == null ||
                marker == null ||
                member.Object == null ||
                !member.Object.IsValid)
            {
                removedMembers.Add(member);
                continue;
            }

            if (!mapGenerator.IsGenerated) continue;

            if (!marker.gameObject.activeSelf)
            {
                marker.gameObject.SetActive(true);
            }

            // マーカーの位置更新
            marker.rectTransform.anchoredPosition = mapGenerator.WorldToMapPosition(member.transform.position);

            // プレイヤーの状態に応じた色の更新
            UpdateMarkerColor(member, marker);
        }

        foreach (PlayerController member in removedMembers)
        {
            UnregisterMember(member);
        }
    }

    /// <summary>
    /// プレイヤーの状態に応じて色を変更する
    /// </summary>
    private void UpdateMarkerColor(PlayerController member, Image marker)
    {
        Color targetColor;

        if (!member.IsAlive)
        {
            targetColor = deadColor;
        }
        else if (member.IsHoldingItem)
        {
            targetColor = holdingColor;
        }
        else
        {
            targetColor = normalColor;
        }

        // 色が変化した場合だけ更新
        if (marker.color != targetColor)
        {
            marker.color = targetColor;
        }
    }
}