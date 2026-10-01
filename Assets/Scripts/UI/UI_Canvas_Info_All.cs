using UnityEngine;

public class UI_Canvas_Info_All : UI_Canvas
{
    [SerializeField] private Character_Battle owner;

    [SerializeField] private Inventory inventory;

    private void OnEnable()
    {
        EventCenter.ChangeCharacterEvent += OnCharacterChanged;
    }
    private void OnDisable()
    {
        EventCenter.ChangeCharacterEvent -= OnCharacterChanged;
    }
    public void Init(Character_Battle owner)
    {
        this.owner = owner;
        inventory.Init(owner);
    }
    public void SwitchActive_Owner()
    {
        if (isActive == false)
            inventory.Init(owner);
        base.SwitchActive();
    }
    private void OnCharacterChanged(Character_Battle c)
    {
        owner = c;
        if(isActive)
        {
            Init(owner);
        }
    }
}
