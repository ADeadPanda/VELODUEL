using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Vertical wind tunnel / updraft column that smoothly floats players, bots, and grenades upward.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class UpdraftVent : MonoBehaviour
    {
        public float liftSpeed = 13.5f;
        public float accel = 42f;

        private Transform _rings;

        public void InitializeVisuals(float height, float width)
        {
            GetComponent<Collider>().isTrigger = true;

            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = "VentBase";
            pad.transform.SetParent(transform, false);
            pad.transform.localPosition = new Vector3(0f, -height * 0.5f + 0.12f, 0f);
            pad.transform.localScale = new Vector3(width, 0.22f, width);
            Destroy(pad.GetComponent<Collider>());
            Renderer pr = pad.GetComponent<Renderer>();
            if (pr != null)
            {
                pr.material = ProceduralTextures.CreateRetroMaterial(
                    new Color(0.35f, 0.95f, 0.90f),
                    ProceduralTextures.HazardStripe,
                    new Vector2(2f, 2f),
                    new Color(0.25f, 0.85f, 0.85f) * 0.5f,
                    0f);
            }

            GameObject rRoot = new GameObject("WindStrips");
            rRoot.transform.SetParent(transform, false);
            _rings = rRoot.transform;
            Material windMat = ProceduralTextures.CreateRetroMaterial(
                new Color(0.45f, 0.98f, 1f),
                ProceduralTextures.SolidWhite,
                Vector2.one,
                new Color(0.45f, 0.98f, 1f) * 0.7f,
                0f);

            for (int i = 0; i < 3; i++)
            {
                GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = $"WindBar_{i}";
                bar.transform.SetParent(_rings, false);
                float angle = i * 120f * Mathf.Deg2Rad;
                bar.transform.localPosition = new Vector3(Mathf.Cos(angle) * width * 0.34f, 0f, Mathf.Sin(angle) * width * 0.34f);
                bar.transform.localScale = new Vector3(0.08f, height * 0.72f, 0.08f);
                Destroy(bar.GetComponent<Collider>());
                Renderer br = bar.GetComponent<Renderer>();
                if (br != null) br.material = windMat;
            }
        }

        private void Update()
        {
            if (_rings != null)
                _rings.Rotate(Vector3.up, 160f * Time.deltaTime, Space.Self);
        }

        public void ApplyToPlayer(QuakeMovement qm, float dt)
        {
            if (qm == null) return;
            if (qm.velocity.y < liftSpeed)
            {
                qm.velocity.y = Mathf.MoveTowards(qm.velocity.y, liftSpeed, accel * dt);
                qm.isGrounded = false;
            }
        }
    }
}
