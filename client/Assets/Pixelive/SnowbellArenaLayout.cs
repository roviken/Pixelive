using UnityEngine;

namespace Pixelive
{
    public sealed class SnowbellArenaLayout : MonoBehaviour
    {
        public const string ResourcePath = "Snowbell/SnowbellArena";
        public const string ScenePath = "Assets/Scenes/SnowbellArena.unity";

        [SerializeField] private string mapRevision;
        [SerializeField] private float arenaSize;

        public string MapRevision => mapRevision;
        public float ArenaSize => arenaSize;

        public void SetMap(string revision, float size)
        {
            mapRevision = revision;
            arenaSize = size;
        }

        public void Frame(Camera camera)
        {
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(arenaSize * 0.32f, arenaSize * 0.62f / camera.aspect);
            camera.transform.position = transform.position + new Vector3(0f, 0.35f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(18, 29, 52, 255);
        }
    }
}
