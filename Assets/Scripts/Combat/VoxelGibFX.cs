using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Floor-bouncing low-fidelity voxel chunk gibs spawned on eliminations for tactile feedback.
    /// </summary>
    public class VoxelGibFX : MonoBehaviour
    {
        private struct GibChunk
        {
            public Transform tr;
            public Vector3 vel;
            public Vector3 rotVel;
        }

        private GibChunk[] _chunks;
        private float _life;
        private const float Duration = 2.4f;

        public static void Spawn(Vector3 center, Color bodyColor, Color visorColor, Vector3 blastDir)
        {
            GameObject root = new GameObject("VoxelGibFX");
            root.transform.position = center;
            VoxelGibFX fx = root.AddComponent<VoxelGibFX>();
            fx.Init(bodyColor, visorColor, blastDir);
        }

        private void Init(Color bodyColor, Color visorColor, Vector3 blastDir)
        {
            const int count = 16;
            _chunks = new GibChunk[count];

            Material bodyMat = ProceduralTextures.CreateRetroMaterial(bodyColor, ProceduralTextures.GridWall, Vector2.one, bodyColor * 0.25f, 0f);
            Material darkMat = ProceduralTextures.CreateRetroMaterial(new Color(0.18f, 0.20f, 0.24f), ProceduralTextures.SolidWhite, Vector2.one, Color.black, 0f);
            Material visorMat = ProceduralTextures.CreateRetroMaterial(visorColor, ProceduralTextures.SolidWhite, Vector2.one, visorColor * 0.8f, 0f);

            Vector3 dirBias = blastDir.sqrMagnitude > 0.01f ? blastDir.normalized * 4.5f : Vector3.zero;

            for (int i = 0; i < count; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.SetParent(transform, false);
                cube.transform.position = transform.position + Random.insideUnitSphere * 0.45f;
                cube.transform.localScale = new Vector3(
                    Random.Range(0.16f, 0.34f),
                    Random.Range(0.16f, 0.34f),
                    Random.Range(0.16f, 0.34f));

                Collider col = cube.GetComponent<Collider>();
                if (col != null) Destroy(col);

                Renderer r = cube.GetComponent<Renderer>();
                if (r != null)
                    r.material = i < 2 ? visorMat : (i % 3 == 0 ? darkMat : bodyMat);

                Vector3 vel = Random.onUnitSphere;
                vel.y = Mathf.Abs(vel.y) * 0.85f + 0.45f;
                _chunks[i] = new GibChunk
                {
                    tr = cube.transform,
                    vel = vel.normalized * Random.Range(5f, 12.5f) + dirBias,
                    rotVel = Random.insideUnitSphere * 420f
                };
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _life += dt;
            float fade = Mathf.Clamp01((_life - 1.5f) / (Duration - 1.5f));

            for (int i = 0; i < _chunks.Length; i++)
            {
                Transform tr = _chunks[i].tr;
                if (tr == null) continue;

                _chunks[i].vel.y -= 21f * dt;
                Vector3 move = _chunks[i].vel * dt;
                float dist = move.magnitude;
                if (dist > 0.001f && Physics.Raycast(tr.position, move / dist, out RaycastHit hit, dist + 0.14f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.GetComponentInParent<PlayerHealth>() == null)
                    {
                        tr.position = hit.point + hit.normal * 0.14f;
                        _chunks[i].vel = Vector3.Reflect(_chunks[i].vel, hit.normal) * 0.52f;
                        _chunks[i].vel.x *= 0.82f;
                        _chunks[i].vel.z *= 0.82f;
                        _chunks[i].rotVel *= 0.65f;
                    }
                    else
                    {
                        tr.position += move;
                    }
                }
                else
                {
                    tr.position += move;
                }

                tr.Rotate(_chunks[i].rotVel * dt, Space.Self);
                if (fade > 0f)
                    tr.localScale *= (1f - dt * 2.2f * fade);
            }

            if (_life >= Duration)
                Destroy(gameObject);
        }
    }
}
