using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuffInatance_View : MonoBehaviour
{
    [SerializeField] private BuffInatance buffInatance;

    [Tooltip("底色，暂未参与渲染；保留引用以便后续按状态类别着色")]
    [SerializeField] private Image BuffBackground;

    [SerializeField] private Image IconImage;
    [SerializeField] private TextMeshProUGUI StackText;

    public void Refresh(StatusRuntime effect)
    {
        IconImage.sprite = effect.buffSO.icon;
        StackText.text = effect.Stacks.ToString();
    }
}
