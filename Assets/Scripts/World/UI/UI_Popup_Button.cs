using UnityEngine;
using UnityEngine.Events;

public class UI_Popup_Button
{
    public string label;
    public UnityAction onClick; 
    public bool closeOnClick; 

    public UI_Popup_Button(string label, UnityAction onClick, bool closeOnClick = true)
    {
        this.label = label;
        this.onClick = onClick;
        this.closeOnClick = closeOnClick;
    }
}
