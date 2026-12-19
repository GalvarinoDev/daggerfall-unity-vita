// Project:         Daggerfall Unity
// Copyright:       Copyright (C) 2009-2023 Daggerfall Workshop
// Web Site:        http://www.dfworkshop.net
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Source Code:     https://github.com/Interkarma/daggerfall-unity
// Original Author: Hazelnut

using UnityEngine;
using DaggerfallConnect.Utility;
using DaggerfallWorkshop.Utility;
using DaggerfallWorkshop.Game.UserInterface;
using DaggerfallWorkshop.Game.Items;

namespace DaggerfallWorkshop.Game.UserInterfaceWindows
{
#if UNITY_PSP2 && VITA_TRAVELOPTIONS
    /// <summary>Vita: Travel Options' follow key (F on the PC) as one more row of the transport window, Dragon Rider's included. Grey off the
    /// roads and tracks; not there without Travel Options and Basic Roads. Dragon Rider's window in a translated game adds its dragon here too:
    /// the mod's own picture is English, so that window draws the language's picture and these rows.</summary>
    public static class VitaFollowRoadRow
    {
        const int RowHeight = 9;
        static Texture2D emptyRow, letteredRows;

        /// <summary>Call after setting the panel's size and before adding its buttons. rowTop = first pixel row under the last option.
        /// dragonRow: a Dragon row first, grey without a rideDragon. Returns how far what is below them (Exit) moves down.</summary>
        public static int Add(Panel panel, Texture2D texture, int rowTop, System.Action close, bool dragonRow = false, System.Action rideDragon = null)
        {
            TravelOptions.TravelOptionsMod travel = TravelOptions.TravelOptionsMod.Instance;
            bool roadRow = travel != null && travel.RoadsIntegration;
            int height = (dragonRow ? RowHeight : 0) + (roadRow ? RowHeight : 0);
            if (height == 0)
                return 0;

            // The window's picture in two parts with the rows between them
            Vector2 size = panel.Size;
            panel.BackgroundTexture = null;
            panel.Size = new Vector2(size.x, size.y + height);
            AddStrip(panel, texture, size, 0, rowTop, 0);
            AddStrip(panel, texture, size, rowTop, (int)size.y - rowTop, rowTop + height);
            if (dragonRow)
            {
                AddRow(panel, rowTop, 0, "vitaDragonRow", rideDragon);
                rowTop += RowHeight;
            }
            if (roadRow)
            {
                System.Action follow = () =>
                {
                    TravelOptions.TravelOptionsMod.VitaFollowRequested = true;
                    close();
                };
                AddRow(panel, rowTop, 2, "vitaFollowRoad", travel.VitaOnPath ? follow : null);
            }
            return height;
        }

        // letteredRow: the row in the translation's own pictures of these rows (dragon, dragon grey, road, road grey), if it has them.
        // Otherwise a guild window's empty service row (no words in any language) and a label. Without a pick the row is grey.
        static void AddRow(Panel panel, int top, int letteredRow, string key, System.Action pick)
        {
            if (!letteredRows)
                VitaHiImages.TryLoad("vita_transport_rows", true, out letteredRows);
            if (!letteredRows && !emptyRow)
                emptyRow = ImageReader.GetTexture("GILD00I0.IMG");
            if (letteredRows)
                AddStrip(panel, letteredRows, new Vector2(130, 4 * RowHeight), (letteredRow + (pick != null ? 0 : 1)) * RowHeight, RowHeight, top);
            else
                AddStrip(panel, emptyRow, new Vector2(130, 51), 22, RowHeight, top);

            Button button = DaggerfallUI.AddButton(new Rect(5, top + 1, 120, 9), panel);     // 9 high: the label lines up with the pictures' words
            button.Tag = key;
            if (!letteredRows)
            {
                button.Label.Text = TextManager.Instance.GetLocalizedText(key);
                button.Label.TextColor = pick != null ? new Color32(226, 220, 0, 255) : new Color32(147, 147, 147, 255);     // the pictures' letters
                button.Label.ShadowColor = new Color32(67, 67, 67, 255);
            }
            if (pick != null)
                button.OnMouseClick += (sender, position) => pick();
        }

        // A replacement picture can be larger than the classic one, so the cut is scaled to it; texture rows count from the bottom
        static void AddStrip(Panel panel, Texture2D texture, Vector2 size, int top, int height, int at)
        {
            Panel strip = DaggerfallUI.AddPanel(new Rect(0, at, size.x, height), panel);
            strip.BackgroundTexture = texture;
            strip.BackgroundTextureLayout = BackgroundLayout.Cropped;
            float scale = texture.height / size.y;
            strip.BackgroundCroppedRect = new Rect(0, (size.y - top - height) * scale, texture.width, height * scale);
        }
    }

#endif
    public class DaggerfallTransportWindow : DaggerfallPopupWindow
    {
        #region UI Rects

        protected Rect footButtonRect = new Rect(5, 5, 120, 7);
        protected Rect horseButtonRect = new Rect(5, 14, 120, 7);
        protected Rect cartButtonRect = new Rect(5, 23, 120, 7);
        protected Rect shipButtonRect = new Rect(5, 32, 120, 7);
        protected Rect exitButtonRect = new Rect(44, 42, 43, 15);

//		Rect footDisabledRect = new Rect(1, 1, 120, 7);     // Can foot option ever be disabled?
        protected Rect horseDisabledRect = new Rect(1, 10, 120, 7);
        protected Rect cartDisabledRect = new Rect(1, 19, 120, 7);
        protected Rect shipDisabledRect = new Rect(1, 28, 120, 7);

        #endregion

        #region UI Controls

        protected Panel mainPanel = new Panel();
        protected Button footButton;
        protected Button horseButton;
        protected Button cartButton;
        protected Button shipButton;
        protected Button exitButton;

        #endregion

        #region UI Textures

        Texture2D baseTexture;
        Texture2D disabledTexture;

        #endregion

        #region Fields

        const string baseTextureName = "MOVE00I0.IMG";
        const string disabledTextureName = "MOVE01I0.IMG";

        Vector2 baseSize;

        KeyCode toggleClosedBinding;
        bool isCloseWindowDeferred = false;

        #endregion

        #region Constructors

        public DaggerfallTransportWindow(IUserInterfaceManager uiManager)
            : base(uiManager)
        {
            // Clear background
            ParentPanel.BackgroundColor = Color.clear;
            // Prevent duplicate close calls with base class's exitKey (Escape)
            AllowCancel = false;
        }

        #endregion

        #region Setup Methods

        protected override void Setup()
        {
            // What transport options does the player have?
            ItemCollection inventory = GameManager.Instance.PlayerEntity.Items;
            bool hasHorse = GameManager.Instance.TransportManager.HasHorse();
            bool hasCart = GameManager.Instance.TransportManager.HasCart();
            bool hasShip = GameManager.Instance.TransportManager.ShipAvailiable();

            // Load all textures
            LoadTextures();

            // Create interface panel
            mainPanel.HorizontalAlignment = HorizontalAlignment.Center;
            mainPanel.VerticalAlignment = VerticalAlignment.Middle;
            mainPanel.BackgroundTexture = baseTexture;
            mainPanel.Position = new Vector2(0, 50);
            mainPanel.Size = baseSize;
            DFSize disabledTextureSize = new DFSize(122, 36);
#if UNITY_PSP2 && VITA_TRAVELOPTIONS
            exitButtonRect.y += VitaFollowRoadRow.Add(mainPanel, baseTexture, 40, CloseWindow);
#endif

            // Foot button
            footButton = DaggerfallUI.AddButton(footButtonRect, mainPanel);
            footButton.OnMouseClick += FootButton_OnMouseClick;
            footButton.Hotkey = DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.TransportFoot);
            footButton.OnKeyboardEvent += FootButton_OnKeyboardEvent;

            // Horse button
            horseButton = DaggerfallUI.AddButton(horseButtonRect, mainPanel);
            if (hasHorse) {
                horseButton.OnMouseClick += HorseButton_OnMouseClick;
                horseButton.Hotkey = DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.TransportHorse);
                horseButton.OnKeyboardEvent += HorseButton_OnKeyboardEvent;
            }
            else {
                horseButton.BackgroundTexture = ImageReader.GetSubTexture(disabledTexture, horseDisabledRect, disabledTextureSize);
            }
            // Cart button
            cartButton = DaggerfallUI.AddButton(cartButtonRect, mainPanel);
            if (hasCart) {
                cartButton.OnMouseClick += CartButton_OnMouseClick;
                cartButton.Hotkey = DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.TransportCart);
                cartButton.OnKeyboardEvent += CartButton_OnKeyboardEvent;
            }
            else {
                cartButton.BackgroundTexture = ImageReader.GetSubTexture(disabledTexture, cartDisabledRect, disabledTextureSize);
            }
            // Ship button
            shipButton = DaggerfallUI.AddButton(shipButtonRect, mainPanel);
            if (hasShip) {
                shipButton.OnMouseClick += ShipButton_OnMouseClick;
                shipButton.Hotkey = DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.TransportShip);
                shipButton.OnKeyboardEvent += ShipButton_OnKeyboardEvent;
            }
            else {
                shipButton.BackgroundTexture = ImageReader.GetSubTexture(disabledTexture, shipDisabledRect, disabledTextureSize);
            }

            // Exit button
            exitButton = DaggerfallUI.AddButton(exitButtonRect, mainPanel);
            exitButton.OnMouseClick += ExitButton_OnMouseClick;
            exitButton.Hotkey = DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.TransportExit);
            exitButton.OnKeyboardEvent += ExitButton_OnKeyboardEvent;

            NativePanel.Components.Add(mainPanel);

            // Store toggle closed binding for this window
            toggleClosedBinding = InputManager.Instance.GetBinding(InputManager.Actions.Transport);
        }

        #endregion

        #region Overrides

        public override void Update()
        {
            base.Update();

            if (DaggerfallUI.Instance.HotkeySequenceProcessed == HotkeySequence.HotkeySequenceProcessStatus.NotFound)
            {
                // Toggle window closed with same hotkey used to open it
                if (InputManager.Instance.GetKeyUp(toggleClosedBinding) || InputManager.Instance.GetBackButtonUp())
                    CloseWindow();
            }
        }

        #endregion

        #region Private Methods

        void LoadTextures()
        {
            ImageData baseData = ImageReader.GetImageData(baseTextureName);
            baseTexture = baseData.texture;
            baseSize = new Vector2(baseData.width, baseData.height);
            disabledTexture = ImageReader.GetTexture(disabledTextureName);
        }

        #endregion

        #region Event Handlers

        private void ExitButton_OnMouseClick(BaseScreenComponent sender, Vector2 position)
        {
            CloseWindow();
        }

        protected void ExitButton_OnKeyboardEvent(BaseScreenComponent sender, Event keyboardEvent)
        {
            if (keyboardEvent.type == EventType.KeyDown)
            {
                DaggerfallUI.Instance.PlayOneShot(SoundClips.ButtonClick);
                isCloseWindowDeferred = true;
            }
            else if (keyboardEvent.type == EventType.KeyUp && isCloseWindowDeferred)
            {
                isCloseWindowDeferred = false;
                CloseWindow();
            }
        }

        private void FootButton_OnMouseClick(BaseScreenComponent sender, Vector2 position)
        {
            // Reset to normal on foot walking.
            GameManager.Instance.TransportManager.TransportMode = TransportModes.Foot;
            CloseWindow();
        }

        private void FootButton_OnKeyboardEvent(BaseScreenComponent sender, Event keyboardEvent)
        {
            if (keyboardEvent.type == EventType.KeyUp)
            {
                // Reset to normal on foot walking.
                GameManager.Instance.TransportManager.TransportMode = TransportModes.Foot;
                CloseWindow();
            }
        }

        private void HorseButton_OnMouseClick(BaseScreenComponent sender, Vector2 position)
        {
            // Change to riding a horse.
            GameManager.Instance.TransportManager.TransportMode = TransportModes.Horse;
            CloseWindow();
        }

        private void HorseButton_OnKeyboardEvent(BaseScreenComponent sender, Event keyboardEvent)
        {
            if (keyboardEvent.type == EventType.KeyUp)
            {
                // Change to riding a horse.
                GameManager.Instance.TransportManager.TransportMode = TransportModes.Horse;
                CloseWindow();
            }
        }

        private void CartButton_OnMouseClick(BaseScreenComponent sender, Vector2 position) {
            // Change to riding a cart.
            GameManager.Instance.TransportManager.TransportMode = TransportModes.Cart;
            CloseWindow();
        }

        private void CartButton_OnKeyboardEvent(BaseScreenComponent sender, Event keyboardEvent)
        {
            if (keyboardEvent.type == EventType.KeyUp)
            {
                // Change to riding a cart.
                GameManager.Instance.TransportManager.TransportMode = TransportModes.Cart;
                CloseWindow();
            }
        }

        private void ShipButton_OnMouseClick(BaseScreenComponent sender, Vector2 position) {
            // Teleport to your ship, or back.
            GameManager.Instance.TransportManager.TransportMode = TransportModes.Ship;
            CloseWindow();
        }

        private void ShipButton_OnKeyboardEvent(BaseScreenComponent sender, Event keyboardEvent)
        {
            if (keyboardEvent.type == EventType.KeyUp)
            {
                // Teleport to your ship, or back.
                GameManager.Instance.TransportManager.TransportMode = TransportModes.Ship;
                CloseWindow();
            }
        }

        #endregion
    }
}