using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    public static class PlaylistPressInput
    {
        static RuntimeAnimatorController Controller()
        {
            string folder = PlaylistFactory.Root + "/Animations";
            string path = folder + "/PlaylistPress.controller";
            var existing = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
            if (existing != null) return existing;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(PlaylistFactory.Root, "Animations");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            string[] states = { "Normal", "Highlighted", "Pressed", "Selected", "Disabled" };
            string[] events = { "_PointerNormal", "_PointerHighlighted", "_PointerPressed", "_PointerSelected", "_PointerDisabled" };
            var machine = controller.layers[0].stateMachine;
            for (int i = 0; i < states.Length; i++)
            {
                controller.AddParameter(states[i], AnimatorControllerParameterType.Trigger);
                var clip = new AnimationClip { name = "Playlist " + states[i] };
                AnimationUtility.SetAnimationEvents(clip, new[] {
                    new AnimationEvent { time = 0, functionName = "SendCustomEvent", stringParameter = events[i] }
                });
                AssetDatabase.CreateAsset(clip, folder + "/Playlist" + states[i] + ".anim");
                var state = machine.AddState(states[i]);
                state.motion = clip;
                state.writeDefaultValues = false;
                var transition = machine.AddAnyStateTransition(state);
                transition.hasExitTime = false;
                transition.duration = 0;
                transition.canTransitionToSelf = false;
                transition.AddCondition(AnimatorConditionMode.If, 0, states[i]);
                if (i == 0) machine.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }
        public static void Ensure(PlaylistButton action)
        {
            if (action == null || action.isTab || action.enqueue || action.removeQueueSlot || action.historySlot || action.userSlot) return;
            var button = action.GetComponent<Button>();
            if (button == null) return;
            var controller = Controller();
            var animator = action.GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null && animator.runtimeAnimatorController != controller)
                throw new InvalidOperationException("Playlist row already has a custom Animator: " + action.name);
            if (animator == null) animator = PlaylistUndo.AddComponent<Animator>(action.gameObject);
            PlaylistUndo.RecordObject(animator, "Observe playlist button press");
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            PlaylistConnections.Save(animator);
            PlaylistUndo.RecordObject(button, "Enable native press state events");
            button.transition = Selectable.Transition.Animation;
            PlaylistConnections.Save(button);
        }
    }
}
