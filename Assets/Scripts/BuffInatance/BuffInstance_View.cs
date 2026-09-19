using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuffInstance_View : MonoBehaviour
{
    [SerializeField] private BuffInstance buffInatance;

    [Tooltip("底色，暂未参与渲染；保留引用以便后续按状态类别着色")]
    [SerializeField] private Image BuffBackground;

    [SerializeField] private Image IconImage;
    [SerializeField] private TextMeshProUGUI StackText;

    public void Refresh(StatusRuntime effect)
    {
        if (effect == null)
            return;
        IconImage.sprite = effect.buffSO.icon;
        StackText.text = effect.Stacks.ToString();
    }
}
