using UnityEngine;

namespace Assets.Scripts.UI.Screens
{
    public partial class MainMenuScreen
    {
        private class RenderTextureCleanup : MonoBehaviour
        {
            public RenderTexture target;
            public UnityEngine.Video.VideoPlayer player;

            private void OnDestroy()
            {
                if (player != null)
                {
                    player.Stop();
                    player.targetTexture = null;
                }
                if (target != null)
                {
                    target.Release();
                    Destroy(target);
                }
            }
        }
    }
}
