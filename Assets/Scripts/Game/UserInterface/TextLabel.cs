// Project:         Daggerfall Unity
// Copyright:       Copyright (C) 2009-2023 Daggerfall Workshop
// Web Site:        http://www.dfworkshop.net
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Source Code:     https://github.com/Interkarma/daggerfall-unity
// Original Author: Gavin Clayton (interkarma@dfworkshop.net)
// Contributors:    Michael Rauter (Nystul)
// 
// Notes:
//

using UnityEngine;
using System;
using System.Collections.Generic;
using System.Text;
#if !UNITY_PSP2
using TMPro;
#endif

namespace DaggerfallWorkshop.Game.UserInterface
{
    /// <summary>
    /// A simple single-line text label using a pixel font.
    /// </summary>
    public class TextLabel : BaseScreenComponent
    {
        #region Fields

        const float totalWidthPadding = 1f;

        public const int limitMinTextureDim = 8; // the smallest possible value for minTextureDim (used to enforce minimum texture dimensions of 8x8 to avoid "degenerate image" error in Unity 5.2)

        int minTextureDim = limitMinTextureDim; // set this with property MinTextureDim to higher values if you experience scaling issues with small texts (e.g. inventory infopanel)
        int maxCharacters = -1;
        int startCharacterIndex = 0; // can be used to offset start character of textlabel's text (used by listbox's entry-wise horizontal scroll mode)
        DaggerfallFont font;
        string text = string.Empty;
        float totalWidth;
        float totalHeight;
        int numTextLines = 1; // 1 in unwrapped, n in wrapped
        Texture2D singleLineLabelTexture;
        Vector2 shadowPosition = DaggerfallUI.DaggerfallDefaultShadowPos;
        Color textColor = DaggerfallUI.DaggerfallDefaultTextColor;
        Color shadowColor = DaggerfallUI.DaggerfallDefaultShadowColor;
        HorizontalTextAlignmentSetting horizontalTextAlignment;
        int maxWidth = -1;
        bool wrapText = false; // wrap text - but will tear words that are reaching
        bool wrapWords = false; // wrap words - no word tearing
        float textScale = 1.0f; // scale text
        List<GlyphLayoutData> glyphLayout = new List<GlyphLayoutData>();
        bool previousSDFState;
        Vector2 previousLocalScale;

        #endregion

        #region Structs & Enums

        public enum HorizontalTextAlignmentSetting
        {
            None,
            Left,
            Center,
            Right,
            Justify
        }

        struct GlyphLayoutData
        {
            public float x;                                     // X position of glyph in label layout area
            public float y;                                     // Y position of glyph in label layout area
            public int code;                                    // Glyph code for dictionary lookup
            public float width;                                 // Width of glyph character
        }

        #endregion

        #region Properties

        /// <summary>
        /// used to set min texture dims of textlabel to higher values if there would be aspect or scaling issues with small texts otherwise (e.g. some single-lined textlabels in inventory infopanel)
        /// </summary>
        public int MinTextureDim
        {
            get { return minTextureDim; }
            set { minTextureDim = Math.Max(limitMinTextureDim, value); RefreshLayout(); }
        }

        /// <summary>
        /// Maximum length of label string.
        /// Setting to -1 allows for any length.
        /// </summary>
        public int MaxCharacters
        {
            get { return maxCharacters; }
            set { maxCharacters = value; }
        }

        /// <summary>
        /// specify character index inside textlabel's text as new starting index
        /// </summary>
        public int StartCharacterIndex
        {
            get { return startCharacterIndex; }
            set { startCharacterIndex = Math.Max(0, value); }
        }    

        public DaggerfallFont Font
        {
            get { return font; }
#if UNITY_PSP2
            set { font = value; VitaApplyScale(); RefreshLayout(); }
#else
            set { font = value; RefreshLayout(); }
#endif
        }

        public string Text
        {
            get { return text; }
            set { SetText(value); }
        }

        public Vector2 ShadowPosition
        {
            get { return shadowPosition; }
            set { shadowPosition = value; }
        }

        public Color TextColor
        {
            get { return textColor; }
            set { textColor = value; }
        }

        public Color ShadowColor
        {
            get { return shadowColor; }
            set { shadowColor = value; }
        }
        
        public HorizontalTextAlignmentSetting HorizontalTextAlignment
        {
            get { return horizontalTextAlignment; }
            set { horizontalTextAlignment = value; RefreshLayout(); }
        }

        public int TextWidth
        {
            get { return (int)(totalWidth * textScale); }
        }

        public int TextHeight
        {
            get { return (int)(totalHeight * textScale); }
        }

        public int NumTextLines
        {
            get { return numTextLines; }
        }

        /// <summary>
        /// Set the maximum allowed width of the textlabel in pixels
        /// </summary>
        public int MaxWidth
        {
            get { return maxWidth; }
            set { maxWidth = value; RefreshLayout(); }
        }

        /// <summary>
        /// Enable text wrapping - use MaxWidth property to set maximum allowed width of the textlabel
        /// </summary>
        public bool WrapText
        {
            get { return wrapText; }
            set { wrapText = value; RefreshLayout(); }
        }

        /// <summary>
        /// Enable word wrapping - words will no longer get tear apart if possible - make sure to enable property WrapText to make this property to have an effect
        /// </summary>
        public bool WrapWords
        {
            get { return wrapWords; }
            set { wrapWords = value; RefreshLayout(); }
        }

        // Small hack to help horizontal scrolling work with SDF font rendering and pixel-wise list box
        // Don't want to change how this fundamentally works right now so as not to break classic font layouts
        public float HorzPixelScrollOffset { get; set; }

        /// <summary>
        /// Set text scale factor - 1.0f is default value, 0.5f is half sized text, 2.0f double sized text and so on
        /// </summary>
        public float TextScale
        {
            get { return textScale; }
            set
            {
#if UNITY_PSP2
                vitaRequestedScale = value;
                VitaApplyScale();
#else
                textScale = Math.Max(0.1f, value); // Math.Min(2.0f, value));
#endif
                RefreshLayout();
            }
        }

#if UNITY_PSP2
        // The Chinese glyph pack is a point-filtered 1-bit atlas: drawn under one screen pixel per font pixel, sampling drops strokes.
        // A label in it keeps at least that scale for its glyphs, layout, wrapping and line height, so its text can come out larger than asked.
        float vitaRequestedScale = 1.0f;
        void VitaApplyScale()
        {
            float scale = vitaRequestedScale;
            if (font != null && font.IsSDFCapable)
                // LocalScale is the label's screen pixels per UI unit (less in windows drawn below the screen scale). It stays (1, 1) until the
                // first draw, so use the screen scale until then; otherwise text laid out in Setup gets rows spaced for 2.72x glyphs
                scale = Math.Max(scale, font.SDFInfo.pointSize / (font.GlyphHeight * (LocalScale.y > 1 ? LocalScale.y : Screen.height / 200f)));
            textScale = Math.Max(0.1f, scale);
        }
#endif

        public TextLabel(DaggerfallFont font = null)
        {
            if (font != null)
                Font = font;
        }

        #endregion

        #region Overrides

        public override void Update()
        {
            base.Update();
        }

#if UNITY_PSP2 && VITA_PROBES
        // Test builds only: logs every label's text as it is drawn, to check which language shows
        public static System.Action<string> VitaDrawn;

#endif
        public override void Draw()
        {
            base.Draw();

            if (font == null || string.IsNullOrEmpty(text))
                return;
#if UNITY_PSP2 && VITA_PROBES
            if (VitaDrawn != null)
                VitaDrawn(text);
#endif

            // Need to recalculate layout if SDF state or scale changes (e.g. window resized)
            // Do this before drawing so that even unparented label get a chance to recalibrate if needed
            if (font.IsSDFCapable != previousSDFState || previousLocalScale != LocalScale)
            {
#if UNITY_PSP2
                VitaApplyScale();
#endif
                RefreshLayout();
                previousSDFState = font.IsSDFCapable;
                previousLocalScale = LocalScale;
            }

            DrawLabel();
        }

        void DrawLabelSingleCallSDF(Color color, Vector2 offset)
        {
            if (glyphLayout.Count == 0)
                return;

            Material material = font.GetMaterial();
            Vector4 scissorRect = (UseRestrictedRenderArea) ? GetRestrictedRenderScissorRect() : new Vector4(0, 1, 0, 1);
            material.SetVector("_ScissorRect", scissorRect);
            material.SetTexture("_MainTex", font.SDFInfo.atlasTexture);
            material.SetColor(UIShaderParam._Color, color);
            material.SetPass(0);

            Rect totalRect = Rectangle;
            float scaleX = LocalScale.x * textScale;
            float scaleY = LocalScale.y * textScale;
            float glyphHeight = font.GlyphHeight * scaleY;
            float baseline = font.SDFInfo.baseline - 2 * scaleY;

            GL.PushMatrix();
            GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0);
            GL.Begin(GL.QUADS);
            GL.Color(color);

            for (int i = 0; i < glyphLayout.Count; i++)
            {
                GlyphLayoutData glyph = glyphLayout[i];
                if (glyph.code == DaggerfallFont.SpaceCode)
                    continue;

#if UNITY_PSP2
                DaggerfallFont.SDFGlyphInfo glyphInfo;
                if (!font.SDFInfo.glyphs.TryGetValue(glyph.code, out glyphInfo))
#else
                if (!font.SDFInfo.glyphs.TryGetValue(glyph.code, out DaggerfallFont.SDFGlyphInfo glyphInfo))
#endif
                    continue;

                if (glyphInfo.size.x <= 0 || glyphInfo.size.y <= 0)
                    continue;

                float sdfScale = font.GetSDFGlyphScalingRatio(scaleY);
                float w = glyphInfo.size.x * sdfScale;
                float h = glyphInfo.size.y * sdfScale;
                float baseX = (int)(totalRect.x + glyph.x * scaleX + HorzPixelScrollOffset * scaleX + offset.x);
                float baseY = (int)(totalRect.y + glyph.y * scaleY + offset.y);
                float x = baseX + glyphInfo.offset.x * sdfScale;
                float y = baseY + glyphHeight + baseline - glyphInfo.offset.y * sdfScale;

                Rect uv = glyphInfo.rect;
                float u0 = uv.xMin;
                float u1 = uv.xMax;
                float v0 = uv.yMax;
                float v1 = uv.yMin;

                GL.TexCoord2(u0, v0); GL.Vertex3(x, y, 0);
                GL.TexCoord2(u1, v0); GL.Vertex3(x + w, y, 0);
                GL.TexCoord2(u1, v1); GL.Vertex3(x + w, y + h, 0);
                GL.TexCoord2(u0, v1); GL.Vertex3(x, y + h, 0);
            }

            GL.End();
            GL.PopMatrix();
        }

        void DrawLabelSingleCallClassic(Color color, Vector2 offset)
        {
            if (glyphLayout.Count == 0)
                return;

            Material material = DaggerfallUI.Instance.PixelFontMaterial;
            Vector4 scissorRect = (UseRestrictedRenderArea) ? GetRestrictedRenderScissorRect() : new Vector4(0, 1, 0, 1);
            material.SetVector("_ScissorRect", scissorRect);
            material.SetTexture("_MainTex", font.AtlasTexture);
            material.SetColor(UIShaderParam._Color, color);
            material.SetPass(0);

            Rect totalRect = Rectangle;
            float scaleX = LocalScale.x * textScale;
            float scaleY = LocalScale.y * textScale;
            float h = Mathf.Round(font.GlyphHeight * scaleY);

            GL.PushMatrix();
            GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0);
            GL.Begin(GL.QUADS);
            GL.Color(color);

            for (int i = 0; i < glyphLayout.Count; i++)
            {
                GlyphLayoutData glyph = glyphLayout[i];
                if (glyph.code == DaggerfallFont.SpaceCode)
                    continue;

                int glyphIndex = glyph.code - font.AsciiStart;
                if (glyphIndex < 0 || glyphIndex >= font.AtlasRects.Length)
                    continue;

                Rect uv = font.AtlasRects[glyphIndex];
                float w = (int)(glyph.width * scaleX);
                float x = (int)(totalRect.x + glyph.x * scaleX + HorzPixelScrollOffset * scaleX + offset.x);
                float y = (int)(totalRect.y + glyph.y * scaleY + offset.y);

                float u0 = uv.xMin;
                float u1 = uv.xMax;
                float v0 = uv.yMax;
                float v1 = uv.yMin;

                GL.TexCoord2(u0, v0); GL.Vertex3(x, y, 0);
                GL.TexCoord2(u1, v0); GL.Vertex3(x + w, y, 0);
                GL.TexCoord2(u1, v1); GL.Vertex3(x + w, y + h, 0);
                GL.TexCoord2(u0, v1); GL.Vertex3(x, y + h, 0);
            }

            GL.End();
            GL.PopMatrix();
        }

        void DrawLabel()
        {
            // Exit if no layout
            if (glyphLayout.Count == 0)
                return;

            try
            {
                if (!font.IsSDFCapable)
                {
                    if (shadowPosition != Vector2.zero && shadowColor != Color.clear)
#if UNITY_PSP2
                        DrawLabelSingleCallClassic(shadowColor, Vector2.Scale(shadowPosition, LocalScale));
#else
                        DrawLabelSingleCallClassic(shadowColor, shadowPosition * LocalScale);
#endif

                    DrawLabelSingleCallClassic(textColor, Vector2.zero);
                }
                else
                {
                    if (shadowPosition != Vector2.zero && shadowColor != Color.clear)
#if UNITY_PSP2
                        DrawLabelSingleCallSDF(shadowColor, Vector2.Scale(shadowPosition, LocalScale) * 0.4f);
#else
                        DrawLabelSingleCallSDF(shadowColor, shadowPosition * LocalScale * 0.4f);
#endif

                    DrawLabelSingleCallSDF(textColor, Vector2.zero);
                }
            }
            catch (Exception e)
            {
                Debug.LogError(e);
                DrawLabelMultiCall();
            }
        }

        void DrawLabelMultiCall()
        {
            // Set render area
            Material material = font.GetMaterial();
            Vector4 scissorRect = (UseRestrictedRenderArea) ? GetRestrictedRenderScissorRect() : new Vector4(0, 1, 0, 1);
            material.SetVector("_ScissorRect", scissorRect);

            // Draw glyphs with classic layout
            if (!font.IsSDFCapable)
            {
                Rect totalRect = Rectangle;
                for (int i = 0; i < glyphLayout.Count; i++)
                {
                    GlyphLayoutData glyph = glyphLayout[i];

                    Rect targetRect = new Rect(
                        (int)(totalRect.x + glyph.x * LocalScale.x * textScale + HorzPixelScrollOffset * LocalScale.x * textScale),
                        (int)(totalRect.y + glyph.y * LocalScale.y * textScale),
                        (int)(glyph.width * LocalScale.x * textScale),
                        (int)(font.GlyphHeight * LocalScale.y * textScale));

#if UNITY_PSP2
                    font.DrawClassicGlyph((byte)glyph.code, targetRect, textColor, Vector2.Scale(shadowPosition, LocalScale), shadowColor);
#else
                    font.DrawClassicGlyph((byte)glyph.code, targetRect, textColor, shadowPosition * LocalScale, shadowColor);
#endif
                }
            }
            else
            {
                Rect totalRect = Rectangle;
                for (int i = 0; i < glyphLayout.Count; i++)
                {
                    GlyphLayoutData glyph = glyphLayout[i];

                    Vector2 position = new Vector2(
                        (int)(totalRect.x + glyph.x * LocalScale.x * textScale + HorzPixelScrollOffset * LocalScale.x * textScale),
                        (int)(totalRect.y + glyph.y * LocalScale.y * textScale));

#if UNITY_PSP2
                    font.DrawSDFGlyph(glyph.code, position, LocalScale * textScale, textColor, Vector2.Scale(shadowPosition, LocalScale), shadowColor);
#else
                    font.DrawSDFGlyph(glyph.code, position, LocalScale * textScale, textColor, shadowPosition * LocalScale, shadowColor);
#endif
                }
            }
        }

        #endregion

        #region Public Methods

        public virtual void RefreshLayout()
        {
            // Use default UI font if none set
            if (font == null)
                font = DaggerfallUI.DefaultFont;

            if (!wrapText)
                CreateNewLabelLayoutSingleLine();
            else
                CreateNewLabelLayoutWrapped();
        }

        #endregion

        #region Protected Methods

        protected virtual void SetText(string value)
        {
            if (value == null)
                value = string.Empty;

            // Truncate string to max characters
            if (maxCharacters != -1)
                value = value.Substring(0, Math.Min(value.Length, maxCharacters));

            this.text = value;
            RefreshLayout();
        }

        protected Vector4 GetRestrictedRenderScissorRect()
        {
            float xMinScreen = 0.0f, xMaxScreen = 0.0f, yMinScreen = 0.0f, yMaxScreen = 0.0f;
            if (restrictedRenderAreaCoordinateType == RestrictedRenderArea_CoordinateType.ScreenCoordinates)
            {
                xMinScreen = rectRestrictedRenderArea.xMin;
                xMaxScreen = rectRestrictedRenderArea.xMax;
                yMinScreen = rectRestrictedRenderArea.yMin;
                yMaxScreen = rectRestrictedRenderArea.yMax;
            }
            else if (restrictedRenderAreaCoordinateType == RestrictedRenderArea_CoordinateType.ParentCoordinates && Parent != null)
            {
                Rect parentRect = Parent.Rectangle;
                xMinScreen = parentRect.xMin;
                xMaxScreen = parentRect.xMax;
                yMinScreen = parentRect.yMin;
                yMaxScreen = parentRect.yMax;
            }
            else if (restrictedRenderAreaCoordinateType == RestrictedRenderArea_CoordinateType.CustomParent && restrictedRenderAreaCustomParent != null)
            {
                Rect customParentRect = restrictedRenderAreaCustomParent.Rectangle;
                xMinScreen = customParentRect.xMin;
                xMaxScreen = customParentRect.xMax;
                yMinScreen = customParentRect.yMin;
                yMaxScreen = customParentRect.yMax;
            }

            Vector4 scissorRect;
            Rect myRect = this.Rectangle;
            Rect screenRect = new Rect(0, 0, Screen.width, Screen.height);
            scissorRect.x = xMinScreen / screenRect.width;
            scissorRect.y = xMaxScreen / screenRect.width;
            scissorRect.z = 1.0f - yMaxScreen / screenRect.height;
            scissorRect.w = 1.0f - yMinScreen / screenRect.height;

            return scissorRect;
        }

        #endregion

        #region Label Layout Methods

        int[] GetCodes(int startCharacterIndex)
        {
            int[] codes = new int[text.Length];

            if (!font.IsSDFCapable)
            {
#if UNITY_PSP2
                byte[] asciiBytes = DaggerfallFont.VitaGlyphCodes(text);
#else
                byte[] asciiBytes = Encoding.Convert(Encoding.UTF8, Encoding.GetEncoding("ISO-8859-1"), Encoding.Default.GetBytes(text));
#endif
                for (int i = startCharacterIndex; i < asciiBytes.Length; i++)
                {
                    int code = asciiBytes[i];
                    codes[i] = font.HasGlyph(code) ? code : DaggerfallFont.ErrorCode;
                }
            }
            else
            {
                byte[] utf32Bytes = Encoding.UTF32.GetBytes(text);
                for (int i = startCharacterIndex * sizeof(int); i < utf32Bytes.Length; i += sizeof(int))
                {
                    int code = BitConverter.ToInt32(utf32Bytes, i);
                    codes[i / sizeof(int)] = font.HasSDFGlyph(code) ? code : DaggerfallFont.ErrorCode;
                }
            }

            return codes;
        }

        void CreateNewLabelLayoutSingleLine()
        {
            //
            // Stage 1 - Encode glyphs and calculate final dimensions
            //

            // Start a new layout
            glyphLayout.Clear();

            // Set a local maxWidth that compensates for textScale
            int maxWidth = (int)(this.maxWidth / textScale);

            // First pass calculates final dimensions
            float width = 0;
            float spacing = font.GlyphSpacing;
            int[] codes = GetCodes(startCharacterIndex);
            for (int i = 0; i < codes.Length; i++)
            {
                width += font.GetGlyphWidth(codes[i], LocalScale, spacing);
            }

            // Trim width
            if (maxWidth > 0 && width > maxWidth)
                width = maxWidth;

            // Create virtual layout area
            totalWidth = width;
#if UNITY_PSP2
            totalHeight = font.RowHeight;    // GlyphHeight, plus the Chinese glyph pack's extra rows
#else
            totalHeight = font.GlyphHeight;
#endif
            numTextLines = 1;

            //
            // Stage 2 - Add glyphs to layout
            //

            // Determine horizontal alignment offset
            float alignmentOffset;
            switch (horizontalTextAlignment)
            {
                default:
                case HorizontalTextAlignmentSetting.None:
                case HorizontalTextAlignmentSetting.Left:
                case HorizontalTextAlignmentSetting.Justify:
                    alignmentOffset = 0.0f;
                    break;
                case HorizontalTextAlignmentSetting.Center:
                    alignmentOffset = (totalWidth - width) * 0.5f;
                    break;
                case HorizontalTextAlignmentSetting.Right:
                    alignmentOffset = totalWidth - width;
                    break;
            }

            // Second pass adds glyphs to layout
            float xpos = (int)alignmentOffset;
            for (int i = 0; i < codes.Length; i++)
            {
                float glyphWidth = font.GetGlyphWidth(codes[i], LocalScale);
                if (xpos + glyphWidth > totalWidth + totalWidthPadding)
                    break;

                GlyphLayoutData glyphPos = new GlyphLayoutData()
                {
                    x = xpos,
                    y = 0,
                    code = codes[i],
                    width = glyphWidth,
                };

                glyphLayout.Add(glyphPos);
                xpos += glyphWidth + spacing;
            }

            Size = new Vector2(totalWidth * textScale, totalHeight * textScale);
        }

        void CreateNewLabelLayoutWrapped()
        {
            //
            // Stage 1 - Encode glyphs and calculate final dimensions
            //

            // Start a new layout
            glyphLayout.Clear();

            if (Parent != null)
#if UNITY_PSP2
                { Rect discard = Rectangle; } //Calling GetRectangle() to establish LocalScale; discarding return value
#else
                _ = Rectangle; //Calling GetRectangle() to establish LocalScale; discarding return value
#endif

            // Set a local maxWidth that compensates for textScale
            int maxWidth = (int)(this.maxWidth / textScale);

            // First pass encodes ASCII and calculates final dimensions
            float width = 0;
            float greatestWidthFound = 0;
            int lastEndOfRowByte = 0;
            float spacing = font.GlyphSpacing;
            int[] codes = GetCodes(startCharacterIndex);
            List<int[]> rows = new List<int[]>();
            List<float> rowWidth = new List<float>();

            for (int i = 0; i < codes.Length; i++)
            {
                // Calculate total width
                float glyphWidth = font.GetGlyphWidth(codes[i], LocalScale, spacing);

                // If maxWidth is set, don't allow the label texture to exceed it
                if ((maxWidth <= 0) || ((width + glyphWidth + font.GlyphSpacing) <= maxWidth))
                {
                    width += glyphWidth;
                }
                else
                {
#if UNITY_PSP2
                    // Break before the glyph that overflowed (i): at the nearest space (dropped) or, for Chinese, between two glyphs
                    // where a line may break (VitaCanBreakBefore); with neither, right before glyph i. Upstream's hard break dropped
                    // glyph i and measured that row as 0 wide, and Chinese has no spaces, so every one of its lines took that path.
                    int rowEnd = i, next = i;
                    if (wrapWords)
                    {
                        for (int j = i; j > lastEndOfRowByte; j--)
                        {
                            if (codes[j] == DaggerfallFont.SpaceCode) { rowEnd = j; next = j + 1; break; }
                            if (VitaCanBreakBefore(codes, j)) { rowEnd = j; next = j; break; }
                        }
                    }
                    if (rowEnd == lastEndOfRowByte)
                        rowEnd = next = i + 1;    // a single glyph wider than maxWidth: give it a row of its own
                    List<int> vitaRow = new List<int>(codes).GetRange(lastEndOfRowByte, rowEnd - lastEndOfRowByte);
                    while (vitaRow.Count > 1 && vitaRow[vitaRow.Count - 1] == DaggerfallFont.SpaceCode)
                        vitaRow.RemoveAt(vitaRow.Count - 1);
                    width = 0;
                    for (int k = 0; k < vitaRow.Count; k++)
                        width += font.GetGlyphWidth(vitaRow[k], LocalScale, spacing);
                    rows.Add(vitaRow.ToArray());
                    rowWidth.Add(width);
                    if (greatestWidthFound < width)
                        greatestWidthFound = width;
                    width = 0;
                    lastEndOfRowByte = next;
                    i = next - 1;    // the loop's i++ moves on to the first glyph of the next row
#else
                    int rowLength;
                    if (wrapWords)
                    {
                        int j;
                        for (j = i; j >= lastEndOfRowByte; j--)
                        {
                            glyphWidth = font.GetGlyphWidth(codes[j], LocalScale, spacing);
                            if (j < i) // glyph i has not been added to width
                            {
                                width -= glyphWidth;
                                if (width <= maxWidth && codes[j] == DaggerfallFont.SpaceCode)
                                    break;
                            }
                        }

                        if (j > lastEndOfRowByte) // space found in row at position that is not exceeding maxWidth for all summed glyph's widths before this position
                        {
                            i = j; // set new processing position (j is the space position, i will be increased on next loop iteration to point to next chat after the space char)
                            rowLength = j - lastEndOfRowByte; // set length from row start to position before space
                        }
                        else
                        {
                            rowLength = i - lastEndOfRowByte;
                        }

                        // compute width of text-wrapped line
                        width = 0;
                        for (int k = lastEndOfRowByte; k < j; k++)
                        {
                            if (k < j - 1 || (k == j - 1 && codes[k] != DaggerfallFont.SpaceCode)) // all expect last character if it is a space
                            {
                                glyphWidth = font.GetGlyphWidth(codes[k], LocalScale, spacing);
                                width += glyphWidth;
                            }
                        }
                    }
                    else
                    {
                        rowLength = i - lastEndOfRowByte;
                    }
                    // The row of glyphs exceeded maxWidth. Add it to the list of rows and start
                    // counting width again with the remainder of the ASCII bytes.
                    List<int> content = new List<int>(codes).GetRange(lastEndOfRowByte, rowLength);
                    if (content[content.Count - 1] == DaggerfallFont.SpaceCode)
                        content.RemoveAt(content.Count - 1);
                    int[] trimmed = content.ToArray();

                    rows.Add(trimmed);
                    rowWidth.Add(width);

                    // update greatest width found so far
                    if (greatestWidthFound < width)
                        greatestWidthFound = width;

                    // reset width for next line
                    width = 0;

                    lastEndOfRowByte = i + 1; // position after space for next line, note: i will be increased on next loop iteration anyway - so no need to increase i
#endif
                }
            }

            if (lastEndOfRowByte > 0)
                codes = new List<int>(codes).GetRange(lastEndOfRowByte, codes.Length - lastEndOfRowByte).ToArray();

            // also get width of last line
            width = 0;
            for (int i = 0; i < codes.Length; i++)
            {
                float glyphWidth = font.GetGlyphWidth(codes[i], LocalScale, spacing);
                width += glyphWidth;
            }

            // update greatest width found so far
            if (width <= maxWidth && greatestWidthFound < width) // width should always be <= maxWidth here
                greatestWidthFound = width;

            rows.Add(codes);
            rowWidth.Add(width);

            // Create virtual layout area
            totalWidth = maxWidth;
#if UNITY_PSP2
            totalHeight = rows.Count * font.RowHeight;
#else
            totalHeight = (int)(rows.Count * font.GlyphHeight);
#endif
            numTextLines = rows.Count;

            //
            // Stage 2 - Add glyphs to layout
            //

            // Second pass adds glyphs to label texture
            float xpos = 0;
#if UNITY_PSP2
            float ypos = totalHeight - font.RowHeight;
#else
            float ypos = totalHeight - font.GlyphHeight;
#endif

            //foreach (byte[] row in rows)
            for (int r = 0; r < rows.Count; r++)
            {
                int[] row = rows[r];
                float alignmentOffset;
                switch (horizontalTextAlignment)
                {
                    default:
                    case HorizontalTextAlignmentSetting.None:
                    case HorizontalTextAlignmentSetting.Left:
                    case HorizontalTextAlignmentSetting.Justify:
                        alignmentOffset = 0.0f;
                        break;
                    case HorizontalTextAlignmentSetting.Center:
                        alignmentOffset = (totalWidth - rowWidth[r]) * 0.5f;
                        break;
                    case HorizontalTextAlignmentSetting.Right:
                        alignmentOffset = totalWidth - rowWidth[r];
                        break;
                }

                int numSpaces = 0; // needed to compute extra offset between words for HorizontalTextAlignmentSetting.Justify
                float extraSpaceToDistribute = 0;  // needed to compute extra offset between words for HorizontalTextAlignmentSetting.Justify
                if (horizontalTextAlignment == HorizontalTextAlignmentSetting.Justify)
                {
                    for (int i = 0; i < row.Length; i++)
                    {
                        if (row[i] == DaggerfallFont.SpaceCode)
                            numSpaces++;
                    }

                    extraSpaceToDistribute = maxWidth - rowWidth[r];
                }

                xpos = (int)alignmentOffset;
                for (int i = 0; i < row.Length; i++)
                {
                    float glyphWidth = font.GetGlyphWidth(row[i], LocalScale);
                    if (xpos + glyphWidth > totalWidth + totalWidthPadding)
                        break;

                    if (row[i] == DaggerfallFont.SpaceCode)
                    {
                        if (numSpaces > 1)
                        {
                            int currentPortionExtraSpaceToDistribute = (int)Mathf.Round((float)extraSpaceToDistribute / (float)numSpaces);
                            xpos += currentPortionExtraSpaceToDistribute;
                            extraSpaceToDistribute -= currentPortionExtraSpaceToDistribute;
                            numSpaces--;
                        }
                        else if (numSpaces == 1)
                        {
                            xpos += extraSpaceToDistribute;
                        }
                    }

                    GlyphLayoutData glyphPos = new GlyphLayoutData()
                    {
                        x = xpos,
#if UNITY_PSP2
                        y = totalHeight - font.RowHeight - ypos,
#else
                        y = totalHeight - font.GlyphHeight - ypos,
#endif
                        code = row[i],
                        width = glyphWidth,
                    };

                    glyphLayout.Add(glyphPos);
                    xpos += glyphWidth + font.GlyphSpacing;
                }
#if UNITY_PSP2
                ypos -= font.RowHeight;
#else
                ypos -= font.GlyphHeight;
#endif
            }

            Size = new Vector2(totalWidth * textScale, totalHeight * textScale);
        }

#if UNITY_PSP2
        static bool VitaIsCJK(int c)
        {
            return (c >= 0x2E80 && c <= 0x9FFF) || (c >= 0xF900 && c <= 0xFAFF) || (c >= 0xFF00 && c <= 0xFFEF);
        }

        /// <summary>Chinese line breaking: a line may break before codes[j] when either side is a CJK glyph, unless codes[j] is
        /// punctuation that must not start a line or codes[j - 1] one that must not end it.</summary>
        static bool VitaCanBreakBefore(int[] codes, int j)
        {
            int a = codes[j - 1], b = codes[j];
            if (!VitaIsCJK(a) && !VitaIsCJK(b))
                return false;
            const string noStart = "\u3002\uFF0C\u3001\uFF01\uFF1F\uFF1A\uFF1B\uFF09\u300D\u300F\u300B\u3011\u3009\u2026\u00B7\u2014\u201D\u2019\uFF5E.,!?:;)]}%";
            const string noEnd = "\uFF08\u300C\u300E\u300A\u3010\u3008\u201C\u2018([{";
            return noStart.IndexOf((char)b) < 0 && noEnd.IndexOf((char)a) < 0;
        }
#endif

        #endregion
    }
}
