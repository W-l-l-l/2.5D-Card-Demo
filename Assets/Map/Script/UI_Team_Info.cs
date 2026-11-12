using UnityEngine;
using UnityEngine.UI;

/// <summary>休息面板的单行队员信息: 头像 + 血条 + 蓝条.</summary>
public class UI_Team_Info : MonoBehaviour
{
    [SerializeField] private Image avatar;

    [SerializeField] private UI_Bar healthBar;

    [SerializeField] private UI_Bar manaBar;

    private int characterId;

    private float maxHp;

    private float maxMana;

    private void Awake()
    {
        EnsureRefs();
    }

    /// <summary>绑定一名队员; battle 可为 null, 此时只显示库里的数值.</summary>
    public void Bind(Character_Battle battle, int id)
    {
        EnsureRefs();

        characterId = id;

        if (battle != null && avatar != null) avatar.sprite = battle.AllSprite;

        // 地图里 stats 没走过 Setup, 数值只能信仓库
        CharacterStatSave stat = StatRepository.GetOrCreate(id);
        maxHp = stat != null && stat.maxHp > 0f ? stat.maxHp : 100f;
        maxMana = stat != null && stat.maxMana > 0f ? stat.maxMana : 100f;

        if (healthBar != null) healthBar.Init_Max(maxHp, ResolveHealth());
        if (manaBar != null) manaBar.Init_Max(maxMana, maxMana);
    }

    /// <summary>按仓库当前血量重刷血条, 回血后由容器统一调用.</summary>
    public void RefreshHealth()
    {
        if (healthBar == null) return;
        healthBar.ChangeToValue_Max(ResolveHealth());
    }

    /// <summary>取仓库血量, 0 视为满血并夹在 [1, maxHp].</summary>
    private float ResolveHealth()
    {
        float stored = StatRepository.GetHealth(characterId);
        return stored <= 0f ? maxHp : Mathf.Clamp(stored, 1f, maxHp);
    }

    /// <summary>Inspector 没拖时按子物体名兜底, 免得整行空白.</summary>
    private void EnsureRefs()
    {
        if (avatar == null) avatar = FindImage("Image_Avatar");
        if (healthBar == null) healthBar = FindBar("UI_HealthBar");
        if (manaBar == null) manaBar = FindBar("UI_ManaBar");
    }

    private Image FindImage(string nodeName)
    {
        Image[] all = GetComponentsInChildren<Image>(true);

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == nodeName) return all[i];
        }

        return null;
    }

    private UI_Bar FindBar(string nodeName)
    {
        UI_Bar[] all = GetComponentsInChildren<UI_Bar>(true);

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == nodeName) return all[i];
        }

        return null;
    }
}
