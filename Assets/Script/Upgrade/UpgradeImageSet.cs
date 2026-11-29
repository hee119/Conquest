using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(UpgradeUiInfo))]
public class UpgradeImageSet : MonoBehaviour, IPointerClickHandler
{
    public event System.Action SelectionChanged;
    public int id;
    public UpgradeCombineResult result;
    public UpgradeImageSet selected;
    public UpgradeCombine collection;
    public GameObject text;

    public void OnEnable()
    {
        text.SetActive(true);
    }

    /// <summary>PointerClick 이벤트가 발생했을 때 필요한 처리를 수행한다.</summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;
        OpenCollection();
    }

    /// <summary>OpenCollection 동작을 처리한다.</summary>
    public void OpenCollection()
    {
        var fusion = GetComponentInParent<UpgradeFusionController>();
        if (fusion != null && (fusion.IsBusy || fusion.IsComplete))
            return;
        if (collection == null)
            return;
        collection.upgradeImageSet = this;
        collection.gameObject.SetActive(true);
        collection.UpgradeCombineInit();
        collection.transform.SetAsLastSibling();
    }

    public bool IsAlreadySelected(int upgradeId)
    {
        if (upgradeId <= 0) return false;
        var fusion = GetComponentInParent<UpgradeFusionController>();
        if (fusion != null)
            return (fusion.first != null && fusion.first.id == upgradeId) ||
                   (fusion.second != null && fusion.second.id == upgradeId);
        return id == upgradeId ||
            (selected != null && selected != this && selected.id == upgradeId);
    }

    /// <summary>Upgrade 관련 상태를 설정한다.</summary>
    public bool SetUpgrade(int upgradeId)
    {
        var fusion = GetComponentInParent<UpgradeFusionController>();
        if (fusion != null && (fusion.IsBusy || fusion.IsComplete))
            return false;
        if (IsAlreadySelected(upgradeId) || DataManager.Instance == null ||
            !DataManager.Instance.upgradeDatasDic.TryGetValue(upgradeId, out UpgradeData data))
            return false;

        id = upgradeId;
        text.SetActive(false);
        GetComponent<UpgradeUiInfo>().ShowUpgrade(data);
        UpgradeCombineStart();
        SelectionChanged?.Invoke();
        return true;
    }

    /// <summary>UpgradeCombineStart 동작을 처리한다.</summary>
    public void UpgradeCombineStart()
    {
        if (result != null && selected != null)
            result.SetResult();
    }
}
