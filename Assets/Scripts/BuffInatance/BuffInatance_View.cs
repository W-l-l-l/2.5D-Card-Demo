using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuffInatance_View : MonoBehaviour
{
    [SerializeField] private BuffInatance buffInatance;

    public BuffSO buffSO;

    [SerializeField] private Image BuffBackground;
    [SerializeField] private Image IconImage;
    [SerializeField] private TextMeshProUGUI StackText;

    private void Awake()
    {
        buffSO = buffInatance.buffLibrary.Get(buffInatance.status.Id);
    }
    public void RefreshAllView()
    {
        if (buffSO == null)
        {
            gameObject.SetActive(false);
            return;
        }

        IconImage.sprite = buffSO.icon;
        StackText.text = buffInatance.status.Stacks.ToString();
    }
}
