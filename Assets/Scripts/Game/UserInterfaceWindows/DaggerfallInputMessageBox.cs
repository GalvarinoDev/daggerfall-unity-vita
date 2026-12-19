// Project:         Daggerfall Unity
// Copyright:       Copyright (C) 2009-2023 Daggerfall Workshop
// Web Site:        http://www.dfworkshop.net
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Source Code:     https://github.com/Interkarma/daggerfall-unity
// Original Author: Lypyl (lypyl@dfworkshop.net)
// Contributors:
//
// Notes:
// Format:
//
//     Multiline Text Label (optional)
//      :::                 :::
//      :::TextPanelDistance:::
//      :::                 :::
//     Text Label (prompt):::InputDistance:::Text Input Box

using DaggerfallConnect.Arena2;
using DaggerfallWorkshop.Game.UserInterface;
using UnityEngine;
using System;
using DaggerfallWorkshop.Utility;

namespace DaggerfallWorkshop.Game.UserInterfaceWindows
{
    /// <summary>
    /// General purpose pop-up window for displaying a message with an input text box.
    /// </summary>
    public class DaggerfallInputMessageBox : DaggerfallPopupWindow
    {
        private Panel messagePanel = new Panel();
        private Panel textPanel = new Panel();
        private MultiFormatTextLabel multiLineLabel = new MultiFormatTextLabel();
        private TextBox textBox = new TextBox();
        private TextLabel textBoxLabel = new TextLabel();
        private Color parentPanelColor = Color.clear;

        private int textPanelDistanceX = 0;             //horizontal distance between the text prompt / input & the multiline label
        private int textPanelDistanceY = 12;            //vertical distance between the text prompt / input & the multiline label  
        private int inputDistanceX = 0;                 //horizontal distance between the input label & input box
        private int inputDistanceY = 0;                 //vertical distance between the input label & input box
        private bool useParchmentStyle = true;          //if true, box will use PopupStyle Parchment background
        private bool clickAnywhereToClose = false;
        private bool showAtTopOfScreen = false;
        private bool allowIME = true;

        IMECompositionMode prevIME;
#if UNITY_PSP2
        TextLabel vitaHint;
        Panel vitaHintButton;
        TextFile.Token[] vitaTokens;
#endif

        public bool ClickAnywhereToClose
        {
            get { return clickAnywhereToClose; }
            set { clickAnywhereToClose = value; }
        }

        public int TextPanelDistanceY
        {
            get { return textPanelDistanceY; }
            set { textPanelDistanceY = value; }
        }

        public int TextPanelDistanceX
        {
            get { return textPanelDistanceX; }
            set { textPanelDistanceX = value; }
        }

        public int InputDistanceX
        {
            get { return inputDistanceX; }
            set { inputDistanceX = value; }
        }

        public int InputDistanceY
        {
            get { return inputDistanceY; }
            set { inputDistanceY = value; }
        }

        public TextBox TextBox
        {
            get { return textBox; }
        }

        public bool AllowIME
        {
#if UNITY_PSP2
            get { return allowIME; }
            set { allowIME = value; }
#else
            get => allowIME;
            set => allowIME = value;
#endif
        }

        //public int MinWidth
        //{
        //    get { return minWidth; }
        //    set { minWidth = value; }
        //}

#if UNITY_PSP2
        /// <summary>Vita: something to read before typing (riddles, guards; set on its own for any box with a message or a map behind it).
        /// The keyboard waits for Triangle (button picture and words below the answer); otherwise it opens at once and covers the screen.</summary>
        public bool VitaReadFirst
        {
            get { return textBox.VitaKeyboardOnTriangle; }
            set { textBox.VitaKeyboardOnTriangle = value; }
        }
#endif

        public Color ParentPanelColor
        {
            get { return parentPanelColor; }
            set { parentPanelColor = value; this.ParentPanel.BackgroundColor = value; }
        }

        public DaggerfallInputMessageBox(IUserInterfaceManager uiManager, DaggerfallBaseWindow previous = null)
            : base(uiManager, previous)
        {
        }

        public DaggerfallInputMessageBox(
            IUserInterfaceManager uiManager,
            int textId,
            int maxCharacters = 31,
            string textBoxLabel = null,
            bool useParchmentBackGround = true,
            bool showAtTopOfScreen = false,
            UserInterfaceWindow previous = null)
            : base(uiManager, previous)
        {
            this.textBox.MaxCharacters = maxCharacters;
            this.useParchmentStyle = useParchmentBackGround;
            this.SetTextBoxLabel(textBoxLabel);
            this.showAtTopOfScreen = showAtTopOfScreen;
            SetupBox(textId);
        }

        public DaggerfallInputMessageBox(
            IUserInterfaceManager uiManager,
            TextFile.Token[] textTokens,
            int maxCharacters = 31,
            string textBoxLabel = null,
            bool useParchmentBackGround = true,
            UserInterfaceWindow previous = null)
            : base(uiManager, previous)
        {
            this.textBox.MaxCharacters = maxCharacters;
            this.useParchmentStyle = useParchmentBackGround;
            this.SetTextBoxLabel(textBoxLabel);
            SetupBox(textTokens);
        }

        protected override void Setup()
        {
            base.Setup();

            allowFreeScaling = false;

            if (useParchmentStyle)
                DaggerfallUI.Instance.SetDaggerfallPopupStyle(DaggerfallUI.PopupStyle.Parchment, messagePanel);

            messagePanel.HorizontalAlignment = HorizontalAlignment.Center;
            if (showAtTopOfScreen)
                messagePanel.VerticalAlignment = VerticalAlignment.Top;
            else
                messagePanel.VerticalAlignment = VerticalAlignment.Middle;
            messagePanel.OnMouseClick += MessagePanel_OnMouseClick;
            NativePanel.Components.Add(messagePanel);

            multiLineLabel.HorizontalAlignment = HorizontalAlignment.Center;
            if (showAtTopOfScreen)
                multiLineLabel.VerticalAlignment = VerticalAlignment.Top;
            else
                multiLineLabel.VerticalAlignment = VerticalAlignment.Middle;
            messagePanel.Components.Add(multiLineLabel);

            messagePanel.Components.Add(textPanel);
            textPanel.Components.Add(textBoxLabel);
            textPanel.Components.Add(textBox);
#if UNITY_PSP2
            // The keyboard covers the whole screen. A box with something to read (a message, or a map behind it to look at) waits for
            // Triangle; a box that only asks for a name or a number opens the keyboard at once. Either way the keyboard's title says what
            // is asked: the message's question or the box's label
            IUserInterfaceWindow behind = PreviousWindow;
            if (vitaTokens != null || behind is DaggerfallTravelMapWindow || behind is DaggerfallAutomapWindow || behind is DaggerfallExteriorAutomapWindow)
                VitaReadFirst = true;
            if (string.IsNullOrEmpty(textBox.VitaKeyboardTitle))
                textBox.VitaKeyboardTitle = vitaTokens != null ? VitaRiddleAnswers.Question(vitaTokens) : textBoxLabel.Text.Trim().TrimEnd(':', '>').Trim();
            if (VitaReadFirst)
            {
                multiLineLabel.VerticalAlignment = VerticalAlignment.Top;   // the answer line and the hint go right below the question
                VitaQuickMenuWindow.MakeGlyphs();
                vitaHintButton = VitaQuickMenuWindow.GlyphPanel(VitaQuickMenuWindow.Glyph.Triangle, Vector2.zero, textPanel);
                vitaHint = new TextLabel();
                vitaHint.Text = TextManager.Instance.GetLocalizedText(vitaTokens != null ? "vitaTypeAnswer" : "vitaOpenKeyboard");
                textPanel.Components.Add(vitaHint);
            }
#endif
            ParentPanel.BackgroundColor = ParentPanelColor;
            UpdatePanelSizes();
        }

        public override void OnPush()
        {
            base.OnPush();

            if (allowIME)
            {
                // Enable IME composition during input
                prevIME = Input.imeCompositionMode;
                Input.imeCompositionMode = IMECompositionMode.On;
            }
        }

        public override void OnPop()
        {
            base.OnPop();

            if (allowIME)
            {
                // Restore previous IME composition mode
                Input.imeCompositionMode = prevIME;
            }
        }

        public void Show()
        {
            uiManager.PushWindow(this);
        }

        public override void Update()
        {
            base.Update();

#if UNITY_PSP2 && !UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || VitaKeyboard.Submitted)
#else
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
#endif
            {
                ReturnPlayerInputEvent(this, textBox.Text);
            }
            //else if (Input.GetKeyDown(exitKey))
            // {
            //  ReturnPlayerInputEvent(this, string.Empty);
            //}
        }

        private void SetupBox(int textId)
        {
            SetTextTokens(textId);
        }

        private void SetupBox(TextFile.Token[] tokens)
        {
            if (tokens != null)
                SetTextTokens(tokens);
        }

        public void SetTextTokens(TextFile.Token[] tokens, IMacroContextProvider mcp = null)
        {
            MacroHelper.ExpandMacros(ref tokens, mcp);
            multiLineLabel.SetText(tokens);
#if UNITY_PSP2
            vitaTokens = tokens;
#endif
        }

        public void SetTextTokens(int id, IMacroContextProvider mcp = null)
        {

            TextFile.Token[] tokens = DaggerfallUnity.Instance.TextProvider.GetRSCTokens(id);
            SetTextTokens(tokens, mcp);
        }

        public void SetTextBoxLabel(string label)
        {
            if (label == null)
                return;
            textBoxLabel.Text = label;
        }

        private void UpdatePanelSizes()
        {
            int minimum = 44;

            float width = textBox.WidthOverride;
            if (width <= 0)
                width = (Mathf.Max(multiLineLabel.Size.x + messagePanel.LeftMargin + messagePanel.RightMargin, (textBoxLabel.Size.x + inputDistanceX + textBox.MaxSize.x)));
#if UNITY_PSP2
            if (vitaHint != null)
                width = Mathf.Max(width, vitaHintButton.Size.x + vitaHintSpace + vitaHint.Size.x + messagePanel.LeftMargin + messagePanel.RightMargin);
#endif

            if (width > minimum)
                width = (float)Math.Ceiling(width / 22) * 22;
            else
                width = minimum;

            float height = (messagePanel.TopMargin + multiLineLabel.Size.y + textPanelDistanceY + messagePanel.BottomMargin);
#if UNITY_PSP2
            if (vitaHint != null)
                height += vitaHintGap + vitaHint.Size.y;
#endif

            if (height > minimum)
                height = (float)Math.Ceiling(height / 22) * 22;
            else
                height = minimum;

            messagePanel.Size = new Vector2(width, height);
            textBoxLabel.Position = new Vector2(textPanelDistanceX, multiLineLabel.Position.y + multiLineLabel.Size.y + textPanelDistanceY);
            textBox.Position = new Vector2(textBoxLabel.Position.x + textBoxLabel.Size.x + inputDistanceX, textBoxLabel.Position.y + inputDistanceY);
#if UNITY_PSP2
            if (vitaHint != null)
            {
                float hintY = textBoxLabel.Position.y + vitaHintGap;
                vitaHintButton.Position = new Vector2(textPanelDistanceX, hintY + (vitaHint.Size.y - vitaHintButton.Size.y) / 2);
                vitaHint.Position = new Vector2(textPanelDistanceX + vitaHintButton.Size.x + vitaHintSpace, hintY);
            }
#endif
        }
#if UNITY_PSP2
        const int vitaHintGap = 12, vitaHintSpace = 3;
#endif

        private void MessagePanel_OnMouseClick(BaseScreenComponent sender, Vector2 position)
        {
            if (clickAnywhereToClose)
            {
                ReturnPlayerInputEvent(this, textBox.Text);
            }
        }

        /// <summary>
        /// Handles event from textbox on user finishing entering input.
        /// </summary>
        /// <param name="textBox"></param>
        /// <param name="text"></param>
        public void textBox_OnAcceptUserInputHandler(TextBox textBox, string text)
        {
            ReturnPlayerInputEvent(this, text);
        }

        /// <summary>
        /// Signature for listening to the input received by a <see cref="DaggerfallInputMessageBox"/>.
        /// </summary>
        /// <param name="sender">The instance that received the input.</param>
        /// <param name="input">Content of the input text box.</param>
        public delegate void OnReturnPlayerInputHandler(DaggerfallInputMessageBox sender, string input);

        /// <summary>
        /// Raised when the <see cref="DaggerfallInputMessageBox"/> window is closed.
        /// </summary>
        public event OnReturnPlayerInputHandler OnGotUserInput;

        private void ReturnPlayerInputEvent(DaggerfallInputMessageBox sender, string userInput)
        {
            CloseWindow();
            DaggerfallUI.Instance.timeClosedInputMessageBox = Time.realtimeSinceStartup;
            if (OnGotUserInput != null)
                OnGotUserInput(sender, userInput);
        }
    }
}