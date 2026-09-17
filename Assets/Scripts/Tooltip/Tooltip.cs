using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Tooltip : MonoBehaviour
{
    [SerializeField] private Image tooltipIcon;
    [SerializeField] private TextMeshProUGUI tooltipName;
    [SerializeField] private TextMeshProUGUI tooltipDesc;

    [SerializeField] private Sprite defaultIcon;
    public void UpdateTooltip(BuffSO buffSO)
    {
        UpdateTooltip(buffSO.statusName,buffSO.description,buffSO.icon);
    }
    public void UpdateTooltip(string name,string desc)
    {
        if (tooltipName == null || tooltipDesc == null)
            return;

        tooltipName.text = name;
        tooltipDesc.text = desc;
        tooltipIcon.sprite = defaultIcon;
    }
    public void UpdateTooltip(string name,string desc, Sprite Icon)
    {
        UpdateTooltip(name, desc);

        tooltipIcon.sprite = Icon;
    }

    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible)
            gameObject.SetActive(visible);
    }
}
