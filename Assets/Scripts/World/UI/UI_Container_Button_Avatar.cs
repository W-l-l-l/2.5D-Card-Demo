using System.Collections.Generic;
using UnityEngine;

public class UI_Container_Button_Avatar : MonoBehaviour
{
    private Character owner;

    private UI_Canvas_Info_All canvas;

    [SerializeField] private GameObject avatarPre;

    public UI_Button_Avatar BeChoosenAvatar;

    private void Awake()
    {
        canvas = GetComponentInParent<UI_Canvas_Info_All>();
    }

    public void Init(Character owner)
    {
        this.owner = owner;
        refresh();
    }
    public void refresh()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
        for (int i = 0; i < owner.team.members.Count; i++)
        {
            AddButton(owner.team.members[i].GetComponent<Character_Battle>());
        }
    }
    public void AddButton(Character_Battle owner_Battle)
    {
        GameObject _button = Instantiate(avatarPre, transform);
        UI_Button_Avatar _avatar = _button.GetComponent<UI_Button_Avatar>();
        _avatar.Init(owner_Battle);
    }
    public UI_Button_Avatar GetFirstAvatarButton()
    {
        UI_Button_Avatar avatarButton = transform.GetChild(0).GetComponent<UI_Button_Avatar>();
        return avatarButton;
    }
}
