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

        BeChoosenAvatar = null;

        if (owner == null || owner.team == null) return;

        for (int i = 0; i < owner.team.members.Count; i++)
        {
            UI_Button_Avatar button = AddButton(owner.team.members[i].GetComponent<Character_Battle>());
            if (BeChoosenAvatar == null) BeChoosenAvatar = button;
        }
    }
    public UI_Button_Avatar AddButton(Character_Battle owner_Battle)
    {
        if (avatarPre == null) return null;

        GameObject _button = Instantiate(avatarPre, transform);
        UI_Button_Avatar _avatar = _button.GetComponent<UI_Button_Avatar>();
        _avatar.Init(owner_Battle);
        return _avatar;
    }
    public UI_Button_Avatar GetFirstAvatarButton()
    {
        // 子物体要等 refresh 才生成, Init 之前的 Start 会先调用到这里
        if (transform.childCount == 0) return null;
        return transform.GetChild(0).GetComponent<UI_Button_Avatar>();
    }
}
