using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Generates crisp point-filtered procedural textures for the low-fidelity arena.
    /// Avoids external image asset dependencies while keeping a sharp retro dev-grid aesthetic.
    /// </summary>
    public static class ProceduralTextures
    {
        private static Texture2D _gridFloor;
        private static Texture2D _gridWall;
        private static Texture2D _rampStripe;
        private static Texture2D _hazardStripe;
        private static Texture2D _solidWhite;

        public static Texture2D GridFloor
        {
            get
            {
                if (_gridFloor == null)
                    _gridFloor = CreateGridTexture(64, new Color32(34, 40, 52, 255), new Color32(46, 54, 70, 255), new Color32(82, 102, 130, 255));
                return _gridFloor;
            }
        }

        public static Texture2D GridWall
        {
            get
            {
                if (_gridWall == null)
                    _gridWall = CreateGridTexture(64, new Color32(50, 54, 64, 255), new Color32(66, 72, 86, 255), new Color32(110, 120, 140, 255));
                return _gridWall;
            }
        }

        public static Texture2D RampStripe
        {
            get
            {
                if (_rampStripe == null)
                    _rampStripe = CreateChevronTexture(64, new Color32(34, 42, 56, 255), new Color32(0, 215, 235, 255));
                return _rampStripe;
            }
        }

        public static Texture2D HazardStripe
        {
            get
            {
                if (_hazardStripe == null)
                    _hazardStripe = CreateDiagonalStripeTexture(32, new Color32(28, 28, 32, 255), new Color32(250, 180, 30, 255));
                return _hazardStripe;
            }
        }

        public static Texture2D SolidWhite
        {
            get
            {
                if (_solidWhite == null)
                {
                    _solidWhite = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        filterMode = FilterMode.Point
                    };
                    var cols = new Color32[] { Color.white, Color.white, Color.white, Color.white };
                    _solidWhite.SetPixels32(cols);
                    _solidWhite.Apply();
                }
                return _solidWhite;
            }
        }

        public static Material CreateRetroMaterial(Color tint, Texture2D tex, Vector2 tiling, Color? emission = null, float vertexSnap = 0f)
        {
            Shader shader = Shader.Find("LowFiArena/PSXRetroLit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            Material mat = new Material(shader);
            mat.color = tint;
            if (tex != null)
            {
                mat.mainTexture = tex;
                mat.mainTextureScale = tiling;
            }
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emission ?? Color.black);
            if (mat.HasProperty("_VertexSnap"))
                mat.SetFloat("_VertexSnap", vertexSnap);

            return mat;
        }

        public static Material CreateUnlitMaterial(Color tint)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");

            Material mat = shader != null ? new Material(shader) : new Material(Canvas.GetDefaultCanvasMaterial());
            mat.color = tint;
            return mat;
        }

        private static Texture2D CreateGridTexture(int size, Color32 baseCol, Color32 innerCol, Color32 borderCol)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    bool isSubGrid = x == size / 2 || y == size / 2;
                    bool checker = ((x / (size / 2)) + (y / (size / 2))) % 2 == 0;

                    if (isBorder)
                        pixels[y * size + x] = borderCol;
                    else if (isSubGrid)
                        pixels[y * size + x] = innerCol;
                    else
                        pixels[y * size + x] = checker ? baseCol : innerCol;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateChevronTexture(int size, Color32 bg, Color32 accent)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            var pixels = new Color32[size * size];
            int half = size / 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Abs(x - half);
                    int band = (y + dx) % size;
                    bool stripe = band >= 6 && band <= 10;
                    pixels[y * size + x] = stripe ? accent : bg;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateDiagonalStripeTexture(int size, Color32 a, Color32 b)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool useB = ((x + y) / 4) % 2 == 0;
                    pixels[y * size + x] = useB ? b : a;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }
    }
}
