using UnityEditor;
using UnityEngine;

namespace LanJie.DataWorkshop
{
    /// <summary>
    /// 数据工坊主窗口: 卡牌 / 存档 / 角色 / 队伍 / 关卡 五页容器.
    /// 不进入 Play 模式, 不依赖运行时单例.
    /// </summary>
    public class DataWorkshopWindow : EditorWindow
    {
        private static readonly string[] Tabs = { "卡牌", "存档", "角色", "队伍", "关卡" };

        private int _tab;
        private WorkshopContext _ctx;
        private CardWorkbenchView _cardView;
        private SaveWorkbenchView _saveView;
        private CharacterWorkbenchView _charView;
        private TeamWorkbenchView _teamView;
        private MapStageWorkbenchView _mapView;

        [MenuItem("Tools/沧澜界/数据工坊 %#d", false, 1)]
        public static void Open()
        {
            DataWorkshopWindow window = GetWindow<DataWorkshopWindow>(false, "数据工坊", true);
            window.minSize = new Vector2(1060f, 620f);
            window.Show();
        }

        private void OnEnable()
        {
            if (_ctx == null)
            {
                _ctx = new WorkshopContext();
                _ctx.Refresh();
            }

            if (_cardView == null) _cardView = new CardWorkbenchView(this);
            if (_saveView == null) _saveView = new SaveWorkbenchView();
            if (_charView == null) _charView = new CharacterWorkbenchView(this, _ctx);
            if (_teamView == null) _teamView = new TeamWorkbenchView(this, _ctx, OpenCharacter);
            if (_mapView == null) _mapView = new MapStageWorkbenchView(this);
        }

        private void OnDisable()
        {
            if (_cardView != null) _cardView.Dispose();
            if (_saveView != null) _saveView.Dispose();
            if (_charView != null) _charView.Dispose();
            if (_teamView != null) _teamView.Dispose();
            if (_mapView != null) _mapView.Dispose();
        }

        /// <summary>队伍页跳转到角色页并选中该角色.</summary>
        private void OpenCharacter(int characterId)
        {
            _tab = 2;
            if (_charView != null) _charView.SelectCharacter(characterId);
            Repaint();
        }

        private void OnGUI()
        {
            GUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("刷新全部", EditorStyles.toolbarButton, GUILayout.Width(70f)))
            {
                if (_ctx != null) _ctx.Refresh();
                if (_cardView != null) _cardView.Refresh();
                if (_saveView != null) _saveView.Refresh();
                if (_charView != null) _charView.Reload();
                if (_teamView != null) _teamView.Reload();
                if (_mapView != null) _mapView.Refresh();
            }

            GUILayout.Label("  只改配表与存档, 不进 Play 模式", EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            _tab = GUILayout.Toolbar(_tab, Tabs, GUILayout.Height(24f));
            GUILayout.Space(2f);

            switch (_tab)
            {
                case 0: _cardView?.OnGUI(); break;
                case 1: _saveView?.OnGUI(); break;
                case 2: _charView?.OnGUI(); break;
                case 3: _teamView?.OnGUI(); break;
                default: _mapView?.OnGUI(); break;
            }
        }
    }
}
