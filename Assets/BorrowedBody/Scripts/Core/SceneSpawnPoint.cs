using UnityEngine;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Named spawn anchor placed in a world scene for safe cross-scene Spirit entry.
    /// </summary>
    public sealed class SceneSpawnPoint : MonoBehaviour
    {
        [SerializeField] private string spawnId = "Default";
        [SerializeField] private bool isDefault;

        public string SpawnId => spawnId;
        public bool IsDefault => isDefault;
        public Vector3 SpawnPosition => transform.position;
        public Quaternion SpawnRotation => transform.rotation;

        public void Configure(string id, bool defaultSpawn = false)
        {
            spawnId = id;
            isDefault = defaultSpawn;
        }
    }
}
