using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace aki_lua87.AVEC.Connectors.Editor
{
    // Shared implementation for the shipped connector definitions, not for feature packages.
    // Every connector package except KineL V3 ships this file, so updating one connector package
    // replaces it for the others too. Keep all player-specific code here (not in the connector
    // folders) and keep the int-kind entry points: definitions from older connector packages call them.
    public static class ConnectorWiring
    {
        static Type Resolve(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).FirstOrDefault(t=>t!=null);
        static UnityEngine.Object Ref(Component c,string field) => c == null ? null : new SerializedObject(c).FindProperty(field)?.objectReferenceValue;

        // Entry points used by connector definitions up to v1.1.0. Kinds: 0 iwaSync3, 1 KineL V2, 2 VizVid, 3 YamaPlayer.
        public static void ConfigurePlaylist(Component adapter,Component player,int kind)
        {
            if (kind == 1) KineLAudio(adapter, player);
            else if (kind == 3) YamaPlayerController(adapter, player);
        }
        public static string ValidatePlaylist(Component adapter,Component player,int kind) => kind == 3 ? ValidateYamaPlayer(adapter, player) : null;
        public static void ConfigureRemote(Component target,Component player,int kind)
        {
            if (kind == 3) YamaPlayerController(target, player);
        }
        public static void DetectOutputs(Component target, Component player, int kind)
        {
            if (kind == 0) IwaSyncOutputs(target, player);
            else if (kind == 1) KineLOutputs(target, player);
            else if (kind == 2) VizVidOutputs(target, player);
            else if (kind == 3) YamaPlayerOutputs(target, player);
            else SetOutputs(target, new List<Renderer>(), new List<Graphic>());
        }

        // iwaSync3
        public static void IwaSyncOutputs(Component target, Component player)
        {
            var renderers = new List<Renderer>();
            var screenType = Resolve("HoshinoLabs.IwaSync3.Udon.VideoScreen");
            if (screenType != null)
                foreach (Component screen in UnityEngine.Object.FindObjectsOfType(screenType, true))
                {
                    Component owner = Ref(screen, "core") as Component;
                    // iwaSync keeps runtime references empty until its authoring/build bake.
                    // Resolve its authored controller without modifying the native player.
                    if (owner == null)
                    {
                        var mainType = Resolve("HoshinoLabs.IwaSync3.IwaSync3");
                        var authorType = Resolve("HoshinoLabs.IwaSync3.Screen");
                        var author = authorType == null ? null : screen.GetComponentsInParent(authorType, true).OfType<Component>().FirstOrDefault();
                        var main = Ref(author, "iwaSync3") as Component;
                        if (main == null && mainType != null) main = screen.GetComponentsInParent(mainType, true).OfType<Component>().FirstOrDefault();
                        for (int i = 0; main != null && i < 16; i++)
                        {
                            var next = Ref(main, "iwaSync3") as Component;
                            if (next == null || next == main) break;
                            main = next;
                        }
                        owner = main == null ? null : main.GetComponentsInChildren(player.GetType(), true).OfType<Component>().FirstOrDefault();
                    }
                    if (owner == player && Ref(screen, "screen") is Renderer renderer) renderers.Add(renderer);
                }
            SetOutputs(target, renderers, new List<Graphic>());
        }

        // KineL V2: the playlist adapter and the remote target share the audio fields.
        public static void KineLAudio(Component component, Component player)
        {
            var type = component.GetType();
            var audios = player.GetComponentsInChildren<AudioSource>(true);
            type.GetField("audioSources").SetValue(component, audios);
            var sliders = UnityEngine.Object.FindObjectsOfType<Slider>(true).Where(s => s.gameObject.scene == player.gameObject.scene &&
                Enumerable.Range(0, s.onValueChanged.GetPersistentEventCount()).Any(i => s.onValueChanged.GetPersistentMethodName(i) == "set_volume" && audios.Contains(s.onValueChanged.GetPersistentTarget(i) as AudioSource))).ToArray();
            type.GetField("volumeSliders").SetValue(component, sliders);
            var moduleType = Resolve("Kinel.VideoPlayer.Udon.Module.AudioModule");
            if (moduleType == null) return;
            var modules = UnityEngine.Object.FindObjectsOfType(moduleType, true).OfType<Component>().Where(m =>
            {
                var sources = moduleType.GetField("sources").GetValue(m) as AudioSource[];
                return m.gameObject.scene == player.gameObject.scene && sources != null && sources.Length > 0 && sources.All(a => a != null && audios.Contains(a));
            }).ToArray();
            var array = Array.CreateInstance(moduleType, modules.Length);
            for (int i = 0; i < modules.Length; i++) array.SetValue(modules[i], i);
            type.GetField("muteModules").SetValue(component, array);
        }
        public static void KineLOutputs(Component target, Component player)
        {
            var renderers = new List<Renderer>();
            var screenType = Resolve("Kinel.VideoPlayer.Udon.Module.KinelScreenModule");
            if (screenType != null)
                foreach (Component screen in UnityEngine.Object.FindObjectsOfType(screenType, true))
                    if (Ref(screen, "videoPlayer") == player && screen.transform.childCount > 0)
                    { var r = screen.transform.GetChild(0).GetComponent<Renderer>(); if (r != null) renderers.Add(r); }
            KineLAudio(target, player);
            SetOutputs(target, renderers, new List<Graphic>());
        }

        // VizVid
        public static void VizVidOutputs(Component target, Component player)
        {
            var renderers = new List<Renderer>();
            var graphics = new List<Graphic>();
            var core = Ref(player, "core") as Component;
            if (core != null)
            {
                var configType = Resolve("JLChnToZ.VRC.VVMW.Designer.ScreenConfigurator");
                if (configType != null)
                    foreach (Component config in UnityEngine.Object.FindObjectsOfType(configType, true))
                    {
                        var owner = Ref(config, "core") as Component ?? Nearby(config, core.GetType());
                        if (owner == core && configType.GetProperty("Renderer").GetValue(config) is Renderer r) renderers.Add(r);
                    }
                CoreScreens(core, "screenTargets", player, renderers, graphics);
            }
            SetOutputs(target, renderers, graphics);
        }

        // YamaPlayer: the playlist adapter and the remote target both reference the UI's controller.
        public static void YamaPlayerController(Component component, Component player)
        {
            component.GetType().GetField("controller").SetValue(component, Ref(player, "_controller"));
        }
        public static string ValidateYamaPlayer(Component adapter, Component player)
        {
            var controller = adapter.GetType().GetField("controller").GetValue(adapter) as UnityEngine.Object;
            if (controller == null) return "YamaPlayer UIのControllerが未設定です。プレイヤーの設定を確認してください。";
            if (controller != Ref(player, "_controller")) return "YamaPlayerのController参照が変更されています。「接続設定を修復」で更新してください。";
            return null;
        }
        public static void YamaPlayerOutputs(Component target, Component player)
        {
            var renderers = new List<Renderer>();
            var graphics = new List<Graphic>();
            var core = Ref(player, "_controller") as Component;
            if (core != null)
            {
                var screenType = Resolve("Yamadev.YamaStream.YamaPlayerScreen");
                if (screenType != null)
                    foreach (Component screen in UnityEngine.Object.FindObjectsOfType(screenType, true))
                    {
                        var owner = Ref(screen, "controller") as Component ?? Nearby(screen, core.GetType());
                        if (owner != core) continue;
                        var output = screenType.GetProperty("Reference").GetValue(screen);
                        if (output is Renderer r) renderers.Add(r);
                        else if (output is Graphic g) graphics.Add(g);
                    }
                CoreScreens(core, "_screens", player, renderers, graphics);
            }
            SetOutputs(target, renderers, graphics);
        }

        // Screens listed on the player's core (VizVid screenTargets, YamaPlayer _screens).
        static void CoreScreens(Component core, string property, Component player, List<Renderer> renderers, List<Graphic> graphics)
        {
            var screens = new SerializedObject(core).FindProperty(property);
            if (screens == null || !screens.isArray) return;
            for (int i = 0; i < screens.arraySize; i++)
            {
                var output = screens.GetArrayElementAtIndex(i).objectReferenceValue;
                if (output is Renderer renderer) renderers.Add(renderer);
                else if (output is Graphic graphic) graphics.Add(graphic);
                // Material targets may feed multiple screens; discover their actual consumers.
                else if (output is Material material)
                {
                    renderers.AddRange(UnityEngine.Object.FindObjectsOfType<Renderer>(true).Where(r => r.gameObject.scene == player.gameObject.scene && r.sharedMaterials.Contains(material)));
                    graphics.AddRange(UnityEngine.Object.FindObjectsOfType<Graphic>(true).Where(g => g.gameObject.scene == player.gameObject.scene && g.material == material));
                }
            }
        }
        static void SetOutputs(Component target, List<Renderer> renderers, List<Graphic> graphics)
        {
            target.GetType().GetField("screens").SetValue(target, renderers.Distinct().ToArray());
            target.GetType().GetField("screenGraphics").SetValue(target, graphics.Distinct().ToArray());
        }

        private static Component Nearby(Component component, Type type)
        {
            for (Transform t = component.transform; t != null; t = t.parent)
            {
                var candidates = t.GetComponentsInChildren(type, true).OfType<Component>().ToArray();
                if (candidates.Length == 1) return candidates[0];
                if (candidates.Length > 1) return null;
            }
            return null;
        }
    }
}
