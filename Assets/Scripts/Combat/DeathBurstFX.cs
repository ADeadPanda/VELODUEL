using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Spawns a crisp burst of low-poly voxel shards at the elimination point as a 3D death indicator.
    /// </summary>
    public class DeathBurstFX : MonoBehaviour
    {
        private struct Shard
        {
            public Transform tr;
            public Vector3 vel;
            public Vector3 rotVel;
        }

        private Shard[] _shards;
        private float _life;
        private const float Duration = 1.15f;

        public static void Spawn(Vector3 center, Color color)
        {
            GameObject root = new GameObject("DeathBurstFX");
            root.transform.position = center;
            DeathBurstFX fx = root.AddComponent<DeathBurstFX>();
            fx.Init(color);
        }

        private void Init(Color color)
        {
            const int count = 14;
            _shards = new Shard[count];

            Material mat = ProceduralTextures.CreateRetroMaterial(
                color,
                ProceduralTextures.SolidWhite,
                Vector2.one,
                color * 0.55f,
                0f);

            for (int i = 0; i < count; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.SetParent(transform, false);
                cube.transform.localPosition = Random.insideUnitSphere * 0.35f;
                cube.transform.localScale = Vector3.one * Random.Range(0.14f, 0.28f);

                Collider col = cube.GetComponent<Collider>();
                if (col != null) Destroy(col);

                Renderer r = cube.GetComponent<Renderer>();
                if (r != null) r.material = mat;

                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.35f;
                _shards[i] = new Shard
                {
                    tr = cube.transform,
                    vel = dir.normalized * Random.Range(4.5f, 10.5f),
                    rotVel = Random.insideUnitSphere * 320f
                };
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life += dt;
            float fade = 1f - Mathf.Clamp01(_life / Duration);

            for (int i = 0; i < _shards.Length; i++)
            {
                if (_shards[i].tr == null) continue;
                _shards[i].vel.y -= 18f * dt;
                _shards[i].tr.position += _shards[i].vel * dt;
                _shards[i].tr.Rotate(_shards[i].rotVel * dt, Space.Self);
                _shards[i].tr.localScale *= (1f - dt * 0.8f * (1f - fade));
            }

            if (_life >= Duration)
                Destroy(gameObject);
        }
    }
}
