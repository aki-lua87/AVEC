using UnityEditor;
using aki_lua87.AVEC.Editor;
namespace aki_lua87.AVEC.Connectors.Editor
{
    [InitializeOnLoad]
    public static class YamaPlayerConnector
    {
        static YamaPlayerConnector() => ConnectorRegistry.Register(new ConnectorDefinition {
            Id = "YamaPlayer", DisplayName = "YamaPlayer", Order = 3,
            PlayerType = "Yamadev.YamaStream.UI.UIController", PlaylistAdapterType = "aki_lua87.CommonVideoPlaylist.YamaPlayerAdapter",
            RemoteTargetType = "aki_lua87.CommonGestureRemote.YamaPlayerRemoteTarget", AuthorityField = "_controller",
            ConfigurePlaylist = ConnectorWiring.YamaPlayerController,
            ValidatePlaylist = ConnectorWiring.ValidateYamaPlayer,
            ConfigureRemote = ConnectorWiring.YamaPlayerController,
            DiscoverRemoteOutputs = ConnectorWiring.YamaPlayerOutputs,
        });
    }
}
