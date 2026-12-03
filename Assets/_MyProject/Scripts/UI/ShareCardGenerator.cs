using System;
using System.IO;
using UnityEngine;

namespace MyProject.UI
{
    /// <summary>
    /// Renders a crisp 540x720 cozy pixel-art brag poster PNG for any run (cat breed + hat + sky theme + altitude + stats),
    /// saves it to Application.persistentDataPath, and invokes a crash-safe Android/desktop share flow.
    /// </summary>
    public static class ShareCardGenerator
    {
        public const int POSTER_WIDTH = 540;
        public const int POSTER_HEIGHT = 720;

        /// <summary>
        /// Renders a cozy pixel-art 540x720 poster Texture2D for the given run stats and cosmetics.
        /// Caller owns the returned Texture2D and should destroy it when no longer displayed.
        /// </summary>
        public static Texture2D GeneratePosterTexture(
            int finalMeters,
            int bestMeters,
            bool isNewBest,
            int runCoins,
            int maxCombo,
            string playerName,
            string skinId,
            string hatId,
            string skyId)
        {
            Texture2D tex = new Texture2D(POSTER_WIDTH, POSTER_HEIGHT, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[POSTER_WIDTH * POSTER_HEIGHT];

            // 1. Sky backdrop gradient + celestials
            PaintSkyBackdrop(pixels, skyId);

            // 2. Bottom pedestal ledge & cozy grass/stone shelf behind the cat
            PaintPedestal(pixels);

            // 3. Cream summary card behind bottom stats
            FillRectOutlined(pixels, 36, 42, POSTER_WIDTH - 72, 168, 4, UIStyleKit.PixelOutline, UIStyleKit.CreamCardBg);
            FillRect(pixels, 48, 126, POSTER_WIDTH - 96, 68, UIStyleKit.CreamSecondaryBg);

            // 4. Crisp logo banner near top
            Sprite logoSp = UIStyleKit.GetMainMenuTitleLogoSprite();
            if (logoSp != null && logoSp.texture != null && logoSp.texture.isReadable)
            {
                BlitSpriteScaled(pixels, logoSp, POSTER_WIDTH / 2, 608, 1);
            }
            else
            {
                DrawPixelTextCentered(pixels, "CAT CLIMB", POSTER_WIDTH / 2, 610, 6, UIStyleKit.AccentGold, UIStyleKit.PixelOutline);
            }

            // 5. NEW BEST! gold ribbon badge or BEST badge above score
            if (isNewBest)
            {
                FillRectOutlined(pixels, 150, 496, 240, 42, 3, UIStyleKit.PixelOutline, UIStyleKit.AccentGold);
                DrawPixelTextCentered(pixels, "NEW BEST!", POSTER_WIDTH / 2, 517, 3, UIStyleKit.TextDarkBrown, Color.clear);
            }
            else
            {
                string subTag = $"BEST {Mathf.Max(0, bestMeters)}M";
                FillRectOutlined(pixels, 165, 498, 210, 38, 3, UIStyleKit.PixelOutline, UIStyleKit.WoodFrameBase);
                DrawPixelTextCentered(pixels, subTag, POSTER_WIDTH / 2, 517, 3, UIStyleKit.TextOnDark, UIStyleKit.PixelOutline);
            }

            // 6. Hero Altitude Readout ("245M")
            string scoreStr = $"{Mathf.Max(0, finalMeters)}M";
            int scoreScale = scoreStr.Length >= 5 ? 8 : 10;
            DrawPixelTextCentered(pixels, scoreStr, POSTER_WIDTH / 2, 434, scoreScale, UIStyleKit.TextOnDark, UIStyleKit.PixelOutline);

            // 7. Equipped Cat Breed Sprite + Optional Hat composite on the pedestal
            string safeSkin = string.IsNullOrEmpty(skinId) ? "orange" : skinId;
            Sprite catSp = PlayerController.GetOrCreateRuntimeBreedPreviewSprite(safeSkin);
            int catCenterX = POSTER_WIDTH / 2;
            int catCenterY = 286;
            int catBlitH = 128;
            if (catSp != null && catSp.texture != null && catSp.texture.isReadable)
            {
                int scale = ComputeNearestScale(catSp, 128);
                catBlitH = Mathf.RoundToInt(catSp.rect.height) * scale;
                BlitSpriteScaled(pixels, catSp, catCenterX, catCenterY, scale);
            }

            if (!string.IsNullOrEmpty(hatId) && hatId != "none")
            {
                Sprite hatSp = PlayerController.GetOrCreateRuntimeHatSprite(hatId);
                if (hatSp != null && hatSp.texture != null && hatSp.texture.isReadable)
                {
                    int hatScale = ComputeNearestScale(hatSp, 64);
                    int hatY = catCenterY + Mathf.RoundToInt(catBlitH * 0.42f);
                    BlitSpriteScaled(pixels, hatSp, catCenterX, hatY, hatScale);
                }
            }

            // 8. Sanitized Climber Name & Run Stats on Cream Card
            string cleanName = SanitizeAsciiName(playerName);
            DrawPixelTextCentered(pixels, cleanName, POSTER_WIDTH / 2, 160, 4, UIStyleKit.TextDarkBrown, Color.clear);

            string statsLine = $"BEST {Mathf.Max(0, bestMeters)}M  FISH +{Mathf.Max(0, runCoins)}  COMBO {Mathf.Max(0, maxCombo)}X";
            int statsScale = statsLine.Length > 30 ? 2 : 3;
            DrawPixelTextCentered(pixels, statsLine, POSTER_WIDTH / 2, 92, statsScale, UIStyleKit.TextMutedBrown, Color.clear);

            string footer = isNewBest ? "RECORD CLIMBER!" : "CAN YOU BEAT THIS?";
            DrawPixelTextCentered(pixels, footer, POSTER_WIDTH / 2, 58, 2, UIStyleKit.AccentCoral, Color.clear);

            // 9. Cozy outer warm-wood pixel frame border
            PaintOuterWoodFrame(pixels);

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>
        /// Encodes a poster Texture2D to PNG and saves it under Application.persistentDataPath.
        /// Returns the absolute file path or null on failure.
        /// </summary>
        public static string SavePosterPng(Texture2D posterTex, string fileName = "cat_climb_record.png")
        {
            if (posterTex == null) return null;

            string safeName = string.IsNullOrEmpty(fileName) ? "cat_climb_record.png" : fileName;
            string outPath = Path.Combine(Application.persistentDataPath, safeName);
            try
            {
                string dir = Path.GetDirectoryName(outPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                byte[] pngBytes = posterTex.EncodeToPNG();
                if (pngBytes == null || pngBytes.Length == 0) return null;
                File.WriteAllBytes(outPath, pngBytes);
                return outPath;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ShareCardGenerator] Failed to save poster PNG: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Saves the share card PNG, copies localized brag copy to clipboard, and launches Android ACTION_SEND safely.
        /// Uses FileProvider when configured on Android and falls back cleanly to text/plain on missing FileProvider.
        /// </summary>
        public static string ShareRecordCard(Texture2D posterTex, int finalMeters, bool isNewBest)
        {
            string pngPath = SavePosterPng(posterTex);
            string shareText = Loc.Format("share_card_text", Mathf.Max(0, finalMeters));
            if (isNewBest)
            {
                shareText = $"{Loc.Get("share_card_new_best")} {shareText}";
            }

            GUIUtility.systemCopyBuffer = shareText;

#if UNITY_ANDROID && !UNITY_EDITOR
            LaunchAndroidShareSheet(pngPath, shareText);
#endif
            return pngPath;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void LaunchAndroidShareSheet(string pngPath, string shareText)
        {
            try
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity == null) return;

                    using (AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent"))
                    using (AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent"))
                    {
                        string actionSend = intentClass.GetStatic<string>("ACTION_SEND");
                        string extraText = intentClass.GetStatic<string>("EXTRA_TEXT");
                        string extraSubject = intentClass.GetStatic<string>("EXTRA_SUBJECT");
                        string extraStream = intentClass.GetStatic<string>("EXTRA_STREAM");
                        int flagGrantRead = intentClass.GetStatic<int>("FLAG_GRANT_READ_URI_PERMISSION");

                        intent.Call<AndroidJavaObject>("setAction", actionSend);
                        intent.Call<AndroidJavaObject>("putExtra", extraSubject, "Cat Climb!");
                        intent.Call<AndroidJavaObject>("putExtra", extraText, shareText);

                        bool attachedImage = false;
                        if (!string.IsNullOrEmpty(pngPath) && File.Exists(pngPath))
                        {
                            try
                            {
                                string pkg = activity.Call<string>("getPackageName");
                                using (AndroidJavaObject javaFile = new AndroidJavaObject("java.io.File", pngPath))
                                using (AndroidJavaClass fileProvider = new AndroidJavaClass("androidx.core.content.FileProvider"))
                                using (AndroidJavaObject uri = fileProvider.CallStatic<AndroidJavaObject>(
                                    "getUriForFile", activity, pkg + ".fileprovider", javaFile))
                                {
                                    if (uri != null)
                                    {
                                        intent.Call<AndroidJavaObject>("setType", "image/png");
                                        intent.Call<AndroidJavaObject>("putExtra", extraStream, uri);
                                        intent.Call<AndroidJavaObject>("addFlags", flagGrantRead);
                                        attachedImage = true;
                                    }
                                }
                            }
                            catch (Exception fpEx)
                            {
                                Debug.LogWarning($"[ShareCardGenerator] FileProvider unavailable, using text/plain share fallback: {fpEx.Message}");
                            }
                        }

                        if (!attachedImage)
                        {
                            intent.Call<AndroidJavaObject>("setType", "text/plain");
                        }

                        using (AndroidJavaObject chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Share Record"))
                        {
                            activity.Call("startActivity", chooser);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ShareCardGenerator] Android share sheet skipped: {ex.Message}");
            }
        }
#endif

        private static void PaintSkyBackdrop(Color[] pixels, string skyId)
        {
            Color botCol;
            Color topCol;
            bool drawStars = false;
            bool drawClouds = false;

            if (skyId == "day")
            {
                topCol = new Color(0.28f, 0.62f, 0.94f, 1f);
                botCol = new Color(0.68f, 0.89f, 0.98f, 1f);
                drawClouds = true;
            }
            else if (skyId == "sunset")
            {
                topCol = new Color(0.38f, 0.22f, 0.56f, 1f);
                botCol = new Color(0.96f, 0.62f, 0.42f, 1f);
                drawClouds = true;
            }
            else
            {
                topCol = new Color(0.10f, 0.13f, 0.30f, 1f);
                botCol = new Color(0.24f, 0.30f, 0.56f, 1f);
                drawStars = true;
            }

            // Stepped pixel sky bands for crisp retro pixel art feel
            const int bands = 14;
            for (int y = 0; y < POSTER_HEIGHT; y++)
            {
                float tRaw = (float)y / (POSTER_HEIGHT - 1);
                float tStepped = Mathf.Floor(tRaw * bands) / (bands - 1);
                Color rowCol = Color.Lerp(botCol, topCol, Mathf.Clamp01(tStepped));
                int rowOffset = y * POSTER_WIDTH;
                for (int x = 0; x < POSTER_WIDTH; x++)
                {
                    pixels[rowOffset + x] = rowCol;
                }
            }

            if (drawStars)
            {
                int[,] stars =
                {
                    { 76, 650, 4 }, { 464, 654, 4 }, { 120, 560, 4 }, { 420, 568, 4 },
                    { 72, 464, 4 }, { 468, 476, 4 }, { 104, 376, 3 }, { 442, 360, 3 },
                    { 66, 300, 3 }, { 476, 304, 3 }, { 164, 330, 3 }, { 378, 338, 3 }
                };
                for (int i = 0; i < stars.GetLength(0); i++)
                {
                    Color c = (i % 3 == 0) ? UIStyleKit.AccentGold : new Color(0.98f, 0.96f, 0.88f, 1f);
                    FillRect(pixels, stars[i, 0], stars[i, 1], stars[i, 2], stars[i, 2], c);
                }
            }

            if (drawClouds)
            {
                Color cloudCol = skyId == "sunset"
                    ? new Color(1.0f, 0.84f, 0.72f, 1f)
                    : new Color(0.96f, 0.98f, 1.0f, 1f);
                PaintPixelCloud(pixels, 76, 480, cloudCol);
                PaintPixelCloud(pixels, 392, 540, cloudCol);
                PaintPixelCloud(pixels, 384, 340, cloudCol);
            }
        }

        private static void PaintPixelCloud(Color[] pixels, int x, int y, Color col)
        {
            FillRect(pixels, x, y, 64, 16, col);
            FillRect(pixels, x + 12, y + 12, 36, 12, col);
        }

        private static void PaintPedestal(Color[] pixels)
        {
            // Warm cozy timber/turf shelf below the cat (Y = 200..236)
            FillRectOutlined(pixels, 140, 198, 260, 34, 3, UIStyleKit.PixelOutline, UIStyleKit.WoodFrameBase);
            FillRect(pixels, 146, 222, 248, 8, UIStyleKit.AccentMint);
        }

        private static void PaintOuterWoodFrame(Color[] pixels)
        {
            const int b = 18;
            // Left/Right/Top/Bottom wood frame
            FillRect(pixels, 0, 0, POSTER_WIDTH, b, UIStyleKit.WoodFrameBase);
            FillRect(pixels, 0, POSTER_HEIGHT - b, POSTER_WIDTH, b, UIStyleKit.WoodFrameBase);
            FillRect(pixels, 0, 0, b, POSTER_HEIGHT, UIStyleKit.WoodFrameBase);
            FillRect(pixels, POSTER_WIDTH - b, 0, b, POSTER_HEIGHT, UIStyleKit.WoodFrameBase);

            // Inner highlight & outer outline
            FillRect(pixels, b, b, POSTER_WIDTH - b * 2, 4, UIStyleKit.PixelOutline);
            FillRect(pixels, b, POSTER_HEIGHT - b - 4, POSTER_WIDTH - b * 2, 4, UIStyleKit.PixelOutline);
            FillRect(pixels, b, b, 4, POSTER_HEIGHT - b * 2, UIStyleKit.PixelOutline);
            FillRect(pixels, POSTER_WIDTH - b - 4, b, 4, POSTER_HEIGHT - b * 2, UIStyleKit.PixelOutline);

            FillRect(pixels, 4, POSTER_HEIGHT - 8, POSTER_WIDTH - 8, 4, UIStyleKit.WoodHighlight);
            FillRect(pixels, 4, 4, POSTER_WIDTH - 8, 4, UIStyleKit.WoodShadow);

            // Outer 4px dark chocolate rim
            FillRect(pixels, 0, 0, POSTER_WIDTH, 4, UIStyleKit.PixelOutline);
            FillRect(pixels, 0, POSTER_HEIGHT - 4, POSTER_WIDTH, 4, UIStyleKit.PixelOutline);
            FillRect(pixels, 0, 0, 4, POSTER_HEIGHT, UIStyleKit.PixelOutline);
            FillRect(pixels, POSTER_WIDTH - 4, 0, 4, POSTER_HEIGHT, UIStyleKit.PixelOutline);

            // Decorative gold corner studs
            FillRectOutlined(pixels, 10, 10, 16, 16, 2, UIStyleKit.PixelOutline, UIStyleKit.AccentGold);
            FillRectOutlined(pixels, POSTER_WIDTH - 26, 10, 16, 16, 2, UIStyleKit.PixelOutline, UIStyleKit.AccentGold);
            FillRectOutlined(pixels, 10, POSTER_HEIGHT - 26, 16, 16, 2, UIStyleKit.PixelOutline, UIStyleKit.AccentGold);
            FillRectOutlined(pixels, POSTER_WIDTH - 26, POSTER_HEIGHT - 26, 16, 16, 2, UIStyleKit.PixelOutline, UIStyleKit.AccentGold);
        }

        private static int ComputeNearestScale(Sprite sp, int targetMaxPixels)
        {
            float maxDim = Mathf.Max(sp.rect.width, sp.rect.height);
            if (maxDim <= 1f) return 1;
            return Mathf.Max(1, Mathf.FloorToInt(targetMaxPixels / maxDim));
        }

        private static void BlitSpriteScaled(Color[] dst, Sprite sp, int centerX, int centerY, int scale)
        {
            if (sp == null || sp.texture == null || !sp.texture.isReadable) return;

            Rect r = sp.rect;
            int sx = Mathf.FloorToInt(r.x);
            int sy = Mathf.FloorToInt(r.y);
            int sw = Mathf.FloorToInt(r.width);
            int sh = Mathf.FloorToInt(r.height);
            if (sw <= 0 || sh <= 0) return;

            Color[] src = sp.texture.GetPixels(sx, sy, sw, sh);
            int outW = sw * scale;
            int outH = sh * scale;
            int startX = centerX - outW / 2;
            int startY = centerY - outH / 2;

            for (int py = 0; py < sh; py++)
            {
                for (int px = 0; px < sw; px++)
                {
                    Color sc = src[py * sw + px];
                    if (sc.a <= 0.02f) continue;

                    for (int dy = 0; dy < scale; dy++)
                    {
                        int ty = startY + py * scale + dy;
                        if (ty < 0 || ty >= POSTER_HEIGHT) continue;
                        int rowOffset = ty * POSTER_WIDTH;

                        for (int dx = 0; dx < scale; dx++)
                        {
                            int tx = startX + px * scale + dx;
                            if (tx < 0 || tx >= POSTER_WIDTH) continue;

                            if (sc.a >= 0.98f)
                            {
                                dst[rowOffset + tx] = sc;
                            }
                            else
                            {
                                Color bg = dst[rowOffset + tx];
                                dst[rowOffset + tx] = Color.Lerp(bg, new Color(sc.r, sc.g, sc.b, 1f), sc.a);
                            }
                        }
                    }
                }
            }
        }

        private static void FillRectOutlined(Color[] dst, int x, int y, int w, int h, int border, Color borderCol, Color fillCol)
        {
            FillRect(dst, x, y, w, h, borderCol);
            FillRect(dst, x + border, y + border, Mathf.Max(0, w - border * 2), Mathf.Max(0, h - border * 2), fillCol);
        }

        private static void FillRect(Color[] dst, int x, int y, int w, int h, Color col)
        {
            int x0 = Mathf.Max(0, x);
            int y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(POSTER_WIDTH, x + w);
            int y1 = Mathf.Min(POSTER_HEIGHT, y + h);
            for (int py = y0; py < y1; py++)
            {
                int row = py * POSTER_WIDTH;
                for (int px = x0; px < x1; px++)
                {
                    dst[row + px] = col;
                }
            }
        }

        private static string SanitizeAsciiName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "CLIMBER";

            char[] buf = new char[Mathf.Min(14, raw.Length)];
            int len = 0;
            string upper = raw.Trim().ToUpperInvariant();
            for (int i = 0; i < upper.Length && len < buf.Length; i++)
            {
                char ch = upper[i];
                if ((ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') ||
                    ch == ' ' || ch == '_' || ch == '-' || ch == '.' || ch == '!' || ch == '#')
                {
                    buf[len++] = ch;
                }
            }

            if (len == 0) return "CLIMBER";
            string cleaned = new string(buf, 0, len).Trim();
            return string.IsNullOrEmpty(cleaned) ? "CLIMBER" : cleaned;
        }

        private static void DrawPixelTextCentered(Color[] dst, string text, int centerX, int centerY, int scale, Color fillCol, Color shadowCol)
        {
            if (string.IsNullOrEmpty(text)) return;
            string upper = text.ToUpperInvariant();
            int advance = 6 * scale;
            int totalW = upper.Length * advance - scale;
            int startX = centerX - totalW / 2;
            int startY = centerY - (7 * scale) / 2;

            if (shadowCol.a > 0.01f)
            {
                DrawPixelText(dst, upper, startX + scale, startY - scale, scale, shadowCol);
                DrawPixelText(dst, upper, startX - 1, startY, scale, shadowCol);
                DrawPixelText(dst, upper, startX + 1, startY, scale, shadowCol);
                DrawPixelText(dst, upper, startX, startY + 1, scale, shadowCol);
                DrawPixelText(dst, upper, startX, startY - 1, scale, shadowCol);
            }
            DrawPixelText(dst, upper, startX, startY, scale, fillCol);
        }

        private static void DrawPixelText(Color[] dst, string text, int startX, int startY, int scale, Color col)
        {
            int curX = startX;
            for (int i = 0; i < text.Length; i++)
            {
                byte[] rows = GetGlyph5x7(text[i]);
                for (int r = 0; r < 7; r++)
                {
                    byte bits = rows[r];
                    int py = startY + (6 - r) * scale;
                    for (int c = 0; c < 5; c++)
                    {
                        if ((bits & (1 << (4 - c))) != 0)
                        {
                            FillRect(dst, curX + c * scale, py, scale, scale, col);
                        }
                    }
                }
                curX += 6 * scale;
            }
        }

        private static byte[] GetGlyph5x7(char ch)
        {
            return ch switch
            {
                '0' => new byte[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E },
                '1' => new byte[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E },
                '2' => new byte[] { 0x0E, 0x11, 0x01, 0x06, 0x08, 0x10, 0x1F },
                '3' => new byte[] { 0x1E, 0x01, 0x01, 0x0E, 0x01, 0x01, 0x1E },
                '4' => new byte[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 },
                '5' => new byte[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E },
                '6' => new byte[] { 0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E },
                '7' => new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 },
                '8' => new byte[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E },
                '9' => new byte[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C },
                'A' => new byte[] { 0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 },
                'B' => new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E },
                'C' => new byte[] { 0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E },
                'D' => new byte[] { 0x1E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x1E },
                'E' => new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F },
                'F' => new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10 },
                'G' => new byte[] { 0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F },
                'H' => new byte[] { 0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 },
                'I' => new byte[] { 0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E },
                'J' => new byte[] { 0x07, 0x02, 0x02, 0x02, 0x12, 0x12, 0x0C },
                'K' => new byte[] { 0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11 },
                'L' => new byte[] { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F },
                'M' => new byte[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 },
                'N' => new byte[] { 0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11 },
                'O' => new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
                'P' => new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 },
                'Q' => new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D },
                'R' => new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 },
                'S' => new byte[] { 0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E },
                'T' => new byte[] { 0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 },
                'U' => new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
                'V' => new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04 },
                'W' => new byte[] { 0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11 },
                'X' => new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11 },
                'Y' => new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04 },
                'Z' => new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F },
                '!' => new byte[] { 0x04, 0x04, 0x04, 0x04, 0x04, 0x00, 0x04 },
                '?' => new byte[] { 0x0E, 0x11, 0x01, 0x06, 0x04, 0x00, 0x04 },
                ':' => new byte[] { 0x00, 0x04, 0x04, 0x00, 0x04, 0x04, 0x00 },
                '.' => new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x04, 0x04 },
                '-' => new byte[] { 0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00 },
                '+' => new byte[] { 0x00, 0x04, 0x04, 0x1F, 0x04, 0x04, 0x00 },
                '/' => new byte[] { 0x01, 0x02, 0x02, 0x04, 0x08, 0x08, 0x10 },
                '#' => new byte[] { 0x0A, 0x1F, 0x0A, 0x0A, 0x1F, 0x0A, 0x00 },
                '_' => new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1F },
                _ => new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 }
            };
        }
    }
}
