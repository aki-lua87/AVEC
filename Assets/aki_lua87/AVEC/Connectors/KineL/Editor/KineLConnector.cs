using UnityEditor;
using aki_lua87.AVEC.Editor;
namespace aki_lua87.AVEC.Connectors.Editor
{
    [InitializeOnLoad]
    public static class KineLConnector
    {
        static KineLConnector() => ConnectorRegistry.Register(new ConnectorDefinition {
            Id = "KineL", DisplayName = "KineL V2", SupportedMajorVersion = "2", Order = 1,
            PlayerType = "Kinel.VideoPlayer.Udon.KinelVideoPlayer", PlaylistAdapterType = "aki_lua87.CommonVideoPlaylist.KinelAdapter",
            RemoteTargetType = "aki_lua87.CommonGestureRemote.KinelRemoteTarget", AuthorityField = "",
            ConfigurePlaylist = ConnectorWiring.KineLAudio,
            DiscoverRemoteOutputs = ConnectorWiring.KineLOutputs,
        });
    }
}
