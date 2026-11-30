using System;
using System.Collections.Generic;
using System.Linq;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VRC.Udon;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    public static class PlaylistTabletBuilder
    {



        public static void RefreshBindings(PlaylistSetup setup)
        {
            if (setup == null) return;
            var touch = setup.GetComponentInParent<PlaylistTabletTouch>();
            if (touch == null) return;
            var buttons = new List<Button>();
            var targets = new List<UdonBehaviour>();
            var names = new List<string>();
            foreach (var button in setup.GetComponentsInChildren<Button>(true))
            {
                var serialized = new SerializedObject(button);
                var calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                for (int i = 0; i < calls.arraySize; i++)
                {
                    var call = calls.GetArrayElementAtIndex(i);
                    if (call.FindPropertyRelative("m_CallState").enumValueIndex == 0) continue;
                    var target = call.FindPropertyRelative("m_Target").objectReferenceValue as UdonBehaviour;
                    string method = call.FindPropertyRelative("m_MethodName").stringValue;
                    if (target == null || method != "SendCustomEvent" || call.FindPropertyRelative("m_Mode").enumValueIndex != 5)
                    {
                        Debug.LogWarning("[CVP] Finger touch requires SendCustomEvent(string): " + button.name, button); continue;
                    }
                    buttons.Add(button); targets.Add(target);
                    names.Add(call.FindPropertyRelative("m_Arguments.m_StringArgument").stringValue);
                }
            }
            PlaylistUndo.RecordObject(touch, "Refresh tablet touch bindings");
            touch.eventButtons = buttons.ToArray(); touch.eventTargets = targets.ToArray(); touch.eventNames = names.ToArray();
            UdonSharpEditorUtility.CopyProxyToUdon(touch);
            EditorUtility.SetDirty(touch);
        }
    }
}
