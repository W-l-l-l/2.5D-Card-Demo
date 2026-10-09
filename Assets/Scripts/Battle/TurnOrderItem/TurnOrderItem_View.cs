using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TurnOrderItem_View : MonoBehaviour
{
    [SerializeField] private TurnOrderItem item;
    private Character_Battle owner;

    [SerializeField] private Image frameImage;
    [SerializeField] private Image avatarImage;
    [SerializeField] private Image buffInatanceContainer;
    [SerializeField] private TextMeshProUGUI initiativeNumText;
    [SerializeField] private TextMeshProUGUI nameText;

    private void Awake()
    {
    }
    public void Init(Character_Battle character)
    {
        this.owner = character;
        Refresh();
    }
    public void Refresh()
    {
        avatarImage.sprite = owner.AvatarSprite;
        nameText.text = owner.CharacterName;
        initiativeNumText.text = item.container.characterOrderDic[owner].ToString();
    }
}
