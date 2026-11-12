using UnityEditor;
using UnityEngine;

namespace LanJie.DataWorkshop
{
    /// <summary>
    /// 卡牌效果列表编辑: 按 EffectType 只画相关字段, 支持增删/复制/上下移.
    /// 只操作传入的 SerializedObject, 不改任何字段以外的状态.
    /// </summary>
    public static class EffectListDrawer
    {
        /// <summary>画完整的效果列表.</summary>
        public static void Draw(SerializedObject so)
        {
            SerializedProperty list = so.FindProperty("effectDatas");
            if (list == null)
            {
                EditorGUILayout.HelpBox("找不到 effectDatas 字段", MessageType.Error);
                return;
            }

            int removeAt = -1;
            int copyAt = -1;
            int moveFrom = -1;
            int moveTo = -1;

            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                SerializedProperty typeProp = element.FindPropertyRelative("effectType");

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();

                element.isExpanded = EditorGUILayout.Foldout(
                    element.isExpanded, (i + 1) + ". " + EffectName(typeProp), true);

                if (GUILayout.Button("↑", EditorStyles.miniButtonLeft, GUILayout.Width(24)))
                {
                    moveFrom = i;
                    moveTo = i - 1;
                }
                if (GUILayout.Button("↓", EditorStyles.miniButtonMid, GUILayout.Width(24)))
                {
                    moveFrom = i;
                    moveTo = i + 1;
                }
                if (GUILayout.Button("复制", EditorStyles.miniButtonMid, GUILayout.Width(40)))
                {
                    copyAt = i;
                }
                if (GUILayout.Button("删", EditorStyles.miniButtonRight, GUILayout.Width(26)))
                {
                    removeAt = i;
                }

                EditorGUILayout.EndHorizontal();

                if (element.isExpanded) DrawFields(element);

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.Space(2f);

            if (GUILayout.Button("＋ 新增效果", GUILayout.Height(22f)))
            {
                int index = list.arraySize;
                list.InsertArrayElementAtIndex(index);
                ResetElement(list.GetArrayElementAtIndex(index));
                list.GetArrayElementAtIndex(index).isExpanded = true;
            }

            if (removeAt >= 0)
            {
                list.DeleteArrayElementAtIndex(removeAt);
            }
            else if (copyAt >= 0)
            {
                list.InsertArrayElementAtIndex(copyAt);
                list.GetArrayElementAtIndex(copyAt + 1).isExpanded = true;
            }
            else if (moveFrom >= 0 && moveTo >= 0 && moveTo < list.arraySize)
            {
                list.MoveArrayElement(moveFrom, moveTo);
            }
        }

        /// <summary>按效果类型画该类型真正生效的字段.</summary>
        private static void DrawFields(SerializedProperty element)
        {
            SerializedProperty typeProp = element.FindPropertyRelative("effectType");
            if (typeProp == null) return;

            EditorGUILayout.PropertyField(typeProp, new GUIContent("效果类型"));

            EffectType type = (EffectType)typeProp.enumValueIndex;
            bool handled = true;

            switch (type)
            {
                case EffectType.DamageToTarget:
                case EffectType.DamageToSelf:
                    Field(element, "damageType");
                    Field(element, "damage_True");
                    Field(element, "damageMultiplier");
                    Field(element, "hitCount");
                    break;

                case EffectType.HealToTarget:
                case EffectType.HealToSelf:
                    Field(element, "healType");
                    Field(element, "heal_True");
                    Field(element, "healMultiplier");
                    break;

                case EffectType.AddShieldToTarget:
                case EffectType.AddShieldToSelf:
                case EffectType.RemoveShieldToTarget:
                case EffectType.RemoveShieldToSelf:
                    Field(element, "shieldType");
                    Field(element, "shield_True");
                    Field(element, "shieldMultiplier");
                    break;

                case EffectType.ApplyStatusToTarget:
                case EffectType.ApplyStatusToSelf:
                    Field(element, "buffSO");
                    Field(element, "AddBuffStackCount");
                    break;

                case EffectType.RemoveStatus:
                    Field(element, "removeStatusId");
                    Field(element, "removeBuffStackCount");
                    break;

                case EffectType.AddCardToHand_Self:
                case EffectType.AddCardToDraw_Self:
                case EffectType.AddCardToDiscard_Self:
                case EffectType.AddCardToHand_Target:
                case EffectType.AddCardToDraw_Target:
                case EffectType.AddCardToDiscard_Target:
                case EffectType.ExileCard:
                case EffectType.DestroyCard:
                    FieldNested(element, "cardRuntime", "cardItemSO");
                    break;

                default:
                    handled = false;
                    break;
            }

            if (!handled) Field(element, "value");
        }

        /// <summary>画直接子字段.</summary>
        private static void Field(SerializedProperty parent, string name)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p == null) return;

            EditorGUILayout.PropertyField(p, new GUIContent(WorkshopGUI.Label(name)), true);
        }

        /// <summary>画两级子字段, 例如 cardRuntime.cardItemSO.</summary>
        private static void FieldNested(SerializedProperty parent, string outer, string inner)
        {
            SerializedProperty o = parent.FindPropertyRelative(outer);
            if (o == null) return;

            SerializedProperty p = o.FindPropertyRelative(inner);
            if (p == null) return;

            EditorGUILayout.PropertyField(p, new GUIContent(WorkshopGUI.Label(inner)), true);
        }

        /// <summary>把新插入的元素恢复成默认值.</summary>
        private static void ResetElement(SerializedProperty element)
        {
            SetEnum(element, "effectType", (int)EffectType.DamageToTarget);
            SetFloat(element, "value", 0f);
            SetEnum(element, "damageType", 0);
            SetFloat(element, "damage_True", 0f);
            SetFloat(element, "damageMultiplier", 1f);
            SetInt(element, "hitCount", 1);
            SetEnum(element, "healType", 0);
            SetFloat(element, "heal_True", 0f);
            SetFloat(element, "healMultiplier", 0f);
            SetEnum(element, "shieldType", 0);
            SetFloat(element, "shield_True", 0f);
            SetFloat(element, "shieldMultiplier", 0f);
            SetObject(element, "buffSO", null);
            SetInt(element, "AddBuffStackCount", 0);
            SetEnum(element, "removeStatusId", 0);
            SetInt(element, "removeBuffStackCount", 0);

            SerializedProperty runtime = element.FindPropertyRelative("cardRuntime");
            if (runtime != null)
            {
                SerializedProperty inner = runtime.FindPropertyRelative("cardItemSO");
                if (inner != null) inner.objectReferenceValue = null;
            }
        }

        private static void SetEnum(SerializedProperty parent, string name, int value)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p != null) p.enumValueIndex = value;
        }

        private static void SetFloat(SerializedProperty parent, string name, float value)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p != null) p.floatValue = value;
        }

        private static void SetInt(SerializedProperty parent, string name, int value)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p != null) p.intValue = value;
        }

        private static void SetObject(SerializedProperty parent, string name, Object value)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p != null) p.objectReferenceValue = value;
        }

        /// <summary>取效果类型的显示名, 取不到时返回枚举下标.</summary>
        private static string EffectName(SerializedProperty typeProp)
        {
            if (typeProp == null) return "?";
            if (typeProp.enumDisplayNames != null &&
                typeProp.enumValueIndex >= 0 &&
                typeProp.enumValueIndex < typeProp.enumDisplayNames.Length)
            {
                return typeProp.enumDisplayNames[typeProp.enumValueIndex];
            }
            return typeProp.enumValueIndex.ToString();
        }
    }
}
