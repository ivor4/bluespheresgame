using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlueSpheres.Editor
{
    public sealed class GeneratedSpriteSet
    {
        public Sprite BlueSphere;
        public Sprite RedSphere;
        public Sprite BumperSphere;
        public Sprite[] RingFrames;
        public Sprite[] RunnerRunFrames;
        public Sprite[] RunnerJumpFrames;
        public Sprite Shadow;
    }

    /// <summary>
    /// Procedurally generates crisp 64x64 16-bit style retro sprites with true alpha transparency
    /// for all Blue Spheres items, runner animation frames, and ground shadows.
    /// </summary>
    public static class SpriteAssetGenerator
    {
        public const string SpritesFolder = "Assets/BlueSpheres/Art/Sprites";
        private const int TexSize = 64;

        public static GeneratedSpriteSet GenerateAllSprites()
        {
            Directory.CreateDirectory(SpritesFolder);

            WritePng($"{SpritesFolder}/BlueSphere.png", CreateGlossySphere(
                new Color(0.05f, 0.20f, 0.85f),
                new Color(0.22f, 0.55f, 1.00f),
                new Color(0.75f, 0.93f, 1.00f),
                new Color(0.02f, 0.05f, 0.25f)));

            WritePng($"{SpritesFolder}/RedSphere.png", CreateGlossySphere(
                new Color(0.72f, 0.06f, 0.10f),
                new Color(0.98f, 0.20f, 0.22f),
                new Color(1.00f, 0.82f, 0.80f),
                new Color(0.28f, 0.02f, 0.04f)));

            WritePng($"{SpritesFolder}/BumperSphere.png", CreateBumperSphere());

            for (int i = 0; i < 4; i++)
            {
                WritePng($"{SpritesFolder}/Ring_{i}.png", CreateRingFrame(i));
            }

            for (int i = 0; i < 4; i++)
            {
                WritePng($"{SpritesFolder}/Runner_Run_{i}.png", CreateRunnerRunFrame(i));
            }

            for (int i = 0; i < 2; i++)
            {
                WritePng($"{SpritesFolder}/Runner_Jump_{i}.png", CreateRunnerJumpFrame(i));
            }

            WritePng($"{SpritesFolder}/Shadow.png", CreateShadowSprite());

            AssetDatabase.Refresh();

            ConfigureSpriteImport($"{SpritesFolder}/BlueSphere.png");
            ConfigureSpriteImport($"{SpritesFolder}/RedSphere.png");
            ConfigureSpriteImport($"{SpritesFolder}/BumperSphere.png");
            for (int i = 0; i < 4; i++) ConfigureSpriteImport($"{SpritesFolder}/Ring_{i}.png");
            for (int i = 0; i < 4; i++) ConfigureSpriteImport($"{SpritesFolder}/Runner_Run_{i}.png");
            for (int i = 0; i < 2; i++) ConfigureSpriteImport($"{SpritesFolder}/Runner_Jump_{i}.png");
            ConfigureSpriteImport($"{SpritesFolder}/Shadow.png", FilterMode.Bilinear);

            AssetDatabase.Refresh();

            var set = new GeneratedSpriteSet
            {
                BlueSphere = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/BlueSphere.png"),
                RedSphere = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/RedSphere.png"),
                BumperSphere = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/BumperSphere.png"),
                RingFrames = new Sprite[4],
                RunnerRunFrames = new Sprite[4],
                RunnerJumpFrames = new Sprite[2],
                Shadow = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/Shadow.png")
            };

            for (int i = 0; i < 4; i++)
            {
                set.RingFrames[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/Ring_{i}.png");
                set.RunnerRunFrames[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/Runner_Run_{i}.png");
            }

            for (int i = 0; i < 2; i++)
            {
                set.RunnerJumpFrames[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/Runner_Jump_{i}.png");
            }

            return set;
        }

        private static Texture2D CreateGlossySphere(Color baseCol, Color midCol, Color specCol, Color rimCol)
        {
            var tex = NewTransparentTexture();
            float cx = TexSize * 0.5f;
            float cy = TexSize * 0.5f;
            float radius = TexSize * 0.44f;
            Vector3 lightDir = new Vector3(-0.42f, 0.58f, 0.70f).normalized;

            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float nx = (x + 0.5f - cx) / radius;
                    float ny = (y + 0.5f - cy) / radius;
                    float r2 = nx * nx + ny * ny;
                    if (r2 > 1f) continue;

                    if (r2 > 0.87f)
                    {
                        tex.SetPixel(x, y, rimCol);
                        continue;
                    }

                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - r2));
                    Vector3 normal = new Vector3(nx, ny, nz);
                    float diff = Mathf.Clamp01(Vector3.Dot(normal, lightDir));
                    // Quantized retro shading bands
                    float band = Mathf.Floor(diff * 4.5f) / 4.5f;
                    Color col = Color.Lerp(baseCol, midCol, band);

                    Vector3 halfVec = (lightDir + Vector3.forward).normalized;
                    float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(normal, halfVec)), 18f);
                    if (spec > 0.45f)
                    {
                        col = Color.Lerp(col, specCol, 0.88f);
                    }
                    else if (spec > 0.18f)
                    {
                        col = Color.Lerp(col, specCol, 0.35f);
                    }

                    col.a = 1f;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D CreateBumperSphere()
        {
            Texture2D tex = CreateGlossySphere(
                new Color(0.68f, 0.72f, 0.80f),
                new Color(0.95f, 0.96f, 0.99f),
                Color.white,
                new Color(0.24f, 0.26f, 0.34f));

            float cx = TexSize * 0.5f;
            float cy = TexSize * 0.5f;
            Color starFill = new Color(0.98f, 0.48f, 0.06f, 1f);
            Color starOutline = new Color(0.62f, 0.16f, 0.02f, 1f);

            // Overlay a bold 5-pointed star emblem in the center
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > 19f) continue;

                    float angle = Mathf.Atan2(dy, dx) - Mathf.PI * 0.5f;
                    float sector = Mathf.Abs(Mathf.Repeat(angle + Mathf.PI / 5f, 2f * Mathf.PI / 5f) - Mathf.PI / 5f);
                    float starEdge = Mathf.Lerp(17.5f, 7.2f, sector / (Mathf.PI / 5f));

                    if (dist <= starEdge - 1.6f)
                    {
                        tex.SetPixel(x, y, starFill);
                    }
                    else if (dist <= starEdge)
                    {
                        tex.SetPixel(x, y, starOutline);
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRingFrame(int frameIndex)
        {
            var tex = NewTransparentTexture();
            float[] widthScales = { 1.00f, 0.68f, 0.28f, 0.68f };
            float xScale = widthScales[frameIndex % 4];
            float cx = TexSize * 0.5f;
            float cy = TexSize * 0.5f;
            float outerR = TexSize * 0.38f;
            float innerR = TexSize * 0.23f;

            Color goldDark = new Color(0.62f, 0.36f, 0.02f, 1f);
            Color goldMid = new Color(0.98f, 0.78f, 0.08f, 1f);
            Color goldBright = new Color(1.00f, 0.97f, 0.62f, 1f);

            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float dx = (x + 0.5f - cx) / xScale;
                    float dy = y + 0.5f - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > outerR || dist < innerR) continue;

                    float ringT = (dist - innerR) / (outerR - innerR);
                    if (ringT < 0.14f || ringT > 0.86f)
                    {
                        tex.SetPixel(x, y, goldDark);
                    }
                    else
                    {
                        float shine = Mathf.Clamp01((dy / outerR) * 0.6f + 0.5f - (dx / outerR) * 0.25f);
                        Color col = shine > 0.72f ? goldBright : (shine > 0.30f ? goldMid : goldDark);
                        tex.SetPixel(x, y, col);
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRunnerRunFrame(int frameIndex)
        {
            var tex = NewTransparentTexture();
            Color blueDark = new Color(0.05f, 0.14f, 0.58f, 1f);
            Color blueMain = new Color(0.10f, 0.36f, 0.96f, 1f);
            Color blueLight = new Color(0.36f, 0.64f, 1.00f, 1f);
            Color skin = new Color(0.98f, 0.78f, 0.58f, 1f);
            Color shoeRed = new Color(0.90f, 0.12f, 0.16f, 1f);
            Color shoeWhite = new Color(0.98f, 0.98f, 0.99f, 1f);
            Color outline = new Color(0.04f, 0.05f, 0.14f, 1f);

            // Stride offsets per frame for crisp rear-view running cycle
            float[] leftFootY = { 10f, 17f, 12f, 7f };
            float[] rightFootY = { 12f, 7f, 10f, 17f };
            float bodyBob = (frameIndex == 1 || frameIndex == 3) ? 2f : 0f;

            // Legs / red shoes (back view)
            DrawEllipse(tex, 24f, leftFootY[frameIndex], 7f, 5.5f, shoeRed, outline);
            DrawRect(tex, 19f, leftFootY[frameIndex] - 1f, 10f, 2f, shoeWhite);

            DrawEllipse(tex, 40f, rightFootY[frameIndex], 7f, 5.5f, shoeRed, outline);
            DrawRect(tex, 35f, rightFootY[frameIndex] - 1f, 10f, 2f, shoeWhite);

            // Torso
            DrawEllipse(tex, 32f, 26f + bodyBob, 11f, 10f, blueMain, outline);
            // Peach arms swinging at sides
            float leftArmY = 25f + bodyBob + (frameIndex == 1 ? 3f : -1f);
            float rightArmY = 25f + bodyBob + (frameIndex == 3 ? 3f : -1f);
            DrawEllipse(tex, 18f, leftArmY, 4f, 4f, skin, outline);
            DrawEllipse(tex, 46f, rightArmY, 4f, 4f, skin, outline);

            // Head & iconic rear quills
            DrawEllipse(tex, 32f, 43f + bodyBob, 15f, 14f, blueMain, outline);
            // Spiky top & side quills
            DrawEllipse(tex, 32f, 55f + bodyBob, 7f, 5f, blueLight, outline);
            DrawEllipse(tex, 19f, 47f + bodyBob, 7f, 5f, blueDark, outline);
            DrawEllipse(tex, 45f, 47f + bodyBob, 7f, 5f, blueDark, outline);
            DrawEllipse(tex, 22f, 36f + bodyBob, 6f, 5f, blueDark, outline);
            DrawEllipse(tex, 42f, 36f + bodyBob, 6f, 5f, blueDark, outline);
            // Crown highlight
            DrawEllipse(tex, 30f, 48f + bodyBob, 6f, 4f, blueLight, blueLight);

            // Ears
            DrawEllipse(tex, 21f, 54f + bodyBob, 4f, 4.5f, blueMain, outline);
            DrawEllipse(tex, 43f, 54f + bodyBob, 4f, 4.5f, blueMain, outline);

            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRunnerJumpFrame(int frameIndex)
        {
            var tex = NewTransparentTexture();
            Color blueDark = new Color(0.06f, 0.16f, 0.64f, 1f);
            Color blueMain = new Color(0.14f, 0.44f, 1.00f, 1f);
            Color streak = new Color(0.74f, 0.90f, 1.00f, 1f);
            Color outline = new Color(0.04f, 0.06f, 0.18f, 1f);

            float cx = 32f;
            float cy = 32f;
            float r = 21f;

            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > r) continue;

                    if (dist > r - 2.2f)
                    {
                        tex.SetPixel(x, y, outline);
                        continue;
                    }

                    float angle = Mathf.Atan2(dy, dx) + frameIndex * (Mathf.PI * 0.35f);
                    float swirl = Mathf.Sin(angle * 3f + dist * 0.22f);
                    Color col = swirl > 0.55f ? streak : (swirl > -0.25f ? blueMain : blueDark);
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D CreateShadowSprite()
        {
            var tex = NewTransparentTexture();
            float cx = TexSize * 0.5f;
            float cy = TexSize * 0.5f;
            float r = TexSize * 0.42f;

            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float dx = (x + 0.5f - cx) / r;
                    float dy = (y + 0.5f - cy) / r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= 1f) continue;

                    float alpha = Mathf.Pow(1f - d, 1.6f) * 0.55f;
                    tex.SetPixel(x, y, new Color(0.02f, 0.02f, 0.08f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }

        private static void DrawEllipse(Texture2D tex, float cx, float cy, float rx, float ry, Color fill, Color outline)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 1));
            int maxX = Mathf.Min(TexSize - 1, Mathf.CeilToInt(cx + rx + 1));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 1));
            int maxY = Mathf.Min(TexSize - 1, Mathf.CeilToInt(cy + ry + 1));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x + 0.5f - cx) / rx;
                    float ny = (y + 0.5f - cy) / ry;
                    float d2 = nx * nx + ny * ny;
                    if (d2 <= 0.74f) tex.SetPixel(x, y, fill);
                    else if (d2 <= 1.0f) tex.SetPixel(x, y, outline);
                }
            }
        }

        private static void DrawRect(Texture2D tex, float x0, float y0, float w, float h, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(x0));
            int maxX = Mathf.Min(TexSize - 1, Mathf.CeilToInt(x0 + w));
            int minY = Mathf.Max(0, Mathf.FloorToInt(y0));
            int maxY = Mathf.Min(TexSize - 1, Mathf.CeilToInt(y0 + h));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    tex.SetPixel(x, y, col);
                }
            }
        }

        private static Texture2D NewTransparentTexture()
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var clear = new Color32[TexSize * TexSize];
            tex.SetPixels32(clear);
            return tex;
        }

        private static void WritePng(string assetPath, Texture2D tex)
        {
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(assetPath, png);
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureSpriteImport(string assetPath, FilterMode filterMode = FilterMode.Point)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = TexSize;
            importer.filterMode = filterMode;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
