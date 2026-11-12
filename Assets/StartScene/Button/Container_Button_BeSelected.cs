using UnityEngine;

public class Container_Button_BeSelected : RectTweenBase
{
    [SerializeField] private Button_BeSelected leftImage;
    [SerializeField] private Button_BeSelected rightImage;

    [SerializeField] private float offset;

    /// <summary>buttonWorldPos 为按钮中心的世界坐标，两条高亮向左右分开。</summary>
    public void Animation_Selected_Enter(Vector3 buttonWorldPos)
    {
        if (leftImage == null || rightImage == null)
        {
            Debug.LogError("[Container_Button_BeSelected] leftImage/rightImage 未赋值：" + name, this);
            return;
        }

        leftImage.Animation_Alpha(0, 1);
        rightImage.Animation_Alpha(0, 1);

        leftImage.Animation_Move(buttonWorldPos, -offset);
        rightImage.Animation_Move(buttonWorldPos, offset);
    }

    /// <summary>鼠标离开：两条高亮淡出。</summary>
    public void Animation_Selected_Exit()
    {
        if (leftImage == null || rightImage == null)
        {
            Debug.LogError("[Container_Button_BeSelected] leftImage/rightImage 未赋值：" + name, this);
            return;
        }

        leftImage.Animation_Hide();
        rightImage.Animation_Hide();
    }

    private void Start()
    {
        // 所有 Awake 已跑完，CanvasGroup 一定就绪；开局不显示高亮
        if (leftImage != null) leftImage.SetAlphaImmediate(0f);
        if (rightImage != null) rightImage.SetAlphaImmediate(0f);
    }
}
