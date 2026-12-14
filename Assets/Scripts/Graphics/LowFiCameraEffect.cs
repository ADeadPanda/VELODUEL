using UnityEngine;

namespace LowFiArena
{
    public enum LowFiPreset
    {
        Retro_360p,
        Sharp_540p,
        Crisp_720p,
        Native
    }

    /// <summary>
    /// Downscales the 3D scene to a crisp retro buffer with optional 4x4 Bayer dithering,
    /// while leaving OnGUI HUD and crosshairs at native display resolution.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class LowFiCameraEffect : MonoBehaviour
    {
        public LowFiPreset preset = LowFiPreset.Sharp_540p;
        [Range(0f, 1f)] public float ditherStrength = 0.18f;
        [Range(4, 64)] public float colorSteps = 40f;

        private Material _blitMaterial;

        private void Awake()
        {
            Shader blitShader = Shader.Find("LowFiArena/LowFiDitherBlit");
            if (blitShader != null)
                _blitMaterial = new Material(blitShader);
        }

        public void CyclePreset()
        {
            preset = (LowFiPreset)(((int)preset + 1) % 4);
        }

        private int GetTargetHeight()
        {
            switch (preset)
            {
                case LowFiPreset.Retro_360p: return 360;
                case LowFiPreset.Sharp_540p: return 540;
                case LowFiPreset.Crisp_720p: return 720;
                default: return Screen.height;
            }
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dest)
        {
            if (preset == LowFiPreset.Native || _blitMaterial == null)
            {
                Graphics.Blit(src, dest);
                return;
            }

            int targetHeight = Mathf.Clamp(GetTargetHeight(), 120, Screen.height);
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            int targetWidth = Mathf.Max(160, Mathf.RoundToInt(targetHeight * aspect));

            _blitMaterial.SetFloat("_ColorSteps", colorSteps);
            _blitMaterial.SetFloat("_DitherAmount", ditherStrength);

            RenderTexture lowRes = RenderTexture.GetTemporary(targetWidth, targetHeight, 0, src.format);
            lowRes.filterMode = FilterMode.Point;

            Graphics.Blit(src, lowRes);
            Graphics.Blit(lowRes, dest, _blitMaterial);

            RenderTexture.ReleaseTemporary(lowRes);
        }

        private void OnDestroy()
        {
            if (_blitMaterial != null)
                Destroy(_blitMaterial);
        }
    }
}
