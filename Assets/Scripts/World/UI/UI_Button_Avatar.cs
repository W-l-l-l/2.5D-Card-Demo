using UnityEngine;
using UnityEngine.UI;

public class UI_Button_Avatar : MonoBehaviour 
{
    private Image buttonImage;
    [SerializeField] private Image avatar;
    private Button button; 

    private UI_Canvas_Info_All canvas;
    private Character_Battle owner_Battle;

    private UI_Container_Button_Avatar container;

    private Color originalColor;
    [SerializeField] private Color BeChoosenColor;

    private void Awake()
    {
        button = GetComponent<Button>();
        canvas = GetComponentInParent<UI_Canvas_Info_All>();
        container = GetComponentInParent<UI_Container_Button_Avatar>();

        buttonImage = GetComponent<Image>();
        originalColor = buttonImage.color;
    }
    private void Update()
    {
        
    }
    public void Init(Character_Battle owner_Battle)
    {
        this.owner_Battle = owner_Battle;

        if (owner_Battle == null || avatar == null) return; 
        avatar.sprite = owner_Battle.AvatarSprite;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnClicked);
    }
    private void OnClicked()
    {
        if (canvas == null || owner_Battle == null) return;
        // Route through the canvas gate: it confirms unsaved edit-mode changes
        // (and ignores re-clicks on the current character) before broadcasting.
        // Highlight is applied by the gate only after the user confirms.
        canvas.TryChangeOwner(owner_Battle, this);
    }
    public void BeChoosen()
    {
        container.BeChoosenAvatar.SetColor(originalColor);
        container.BeChoosenAvatar = this;
        container.BeChoosenAvatar.SetColor(BeChoosenColor);
    }
    private void SetColor(Color color)
    {
        buttonImage.color = color;
    }
}
