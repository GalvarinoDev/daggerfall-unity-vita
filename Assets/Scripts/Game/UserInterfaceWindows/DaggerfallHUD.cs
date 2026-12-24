// Project:         Daggerfall Unity
// Copyright:       Copyright (C) 2009-2023 Daggerfall Workshop
// Web Site:        http://www.dfworkshop.net
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Source Code:     https://github.com/Interkarma/daggerfall-unity
// Original Author: Gavin Clayton (interkarma@dfworkshop.net)
// Contributors:    
// 
// Notes:
//

using UnityEngine;
using DaggerfallWorkshop.Game.UserInterface;
using DaggerfallWorkshop.Game.Items;
using DaggerfallWorkshop.Utility;

namespace DaggerfallWorkshop.Game.UserInterfaceWindows
{
    /// <summary>
    /// Implements heads-up-display for default view mode.
    /// TODO: Migrate to full DaggerfallBaseWindow setup
    /// </summary>
    public class DaggerfallHUD : DaggerfallBaseWindow
    {
        const int midScreenTextDefaultY = 146;

        Color realArrowsColor = new Color(0.6f, 0.6f, 0.6f);
        Color conjuredArrowsColor = new Color(0.18f, 0.32f, 0.48f, 0.5f);

        float crosshairScale = 0.75f;

        PopupText popupText = new PopupText();
        TextLabel midScreenTextLabel = new TextLabel();
        TextLabel arrowCountTextLabel = new TextLabel();
        HUDCrosshair crosshair = new HUDCrosshair();
        HUDVitals vitals = new HUDVitals();
        HUDBreathBar breathBar = new HUDBreathBar();
        HUDCompass compass = new HUDCompass();
        HUDFlickerController flickerController = new HUDFlickerController();
        HUDInteractionModeIcon interactionModeIcon;
        HUDPlaceMarker placeMarker = new HUDPlaceMarker();
        EscortingNPCFacePanel escortingFaces = new EscortingNPCFacePanel();
        HUDQuestDebugger questDebugger = new HUDQuestDebugger();
        HUDActiveSpells activeSpells = new HUDActiveSpells();
        HUDLarge largeHUD = new HUDLarge();
        Panel debugPanel = null;
        bool renderHUD = true;
#if UNITY_PSP2
        // Vita: the HUD style (Select hold box): 0 = none (vitals still come up in combat or at
        // low health), 1 = full (large HUD), 2 = minimal (vitals + compass); tapping Select opens the spellbook
        const float vitaSelectHoldSeconds = 0.5f;
        // Kept in settings.ini (VitaHudMode): the Select hold box sets it and saves (VitaHudStyleWindow)
        public int VitaHudMode { get { return DaggerfallUnity.Settings.VitaHudMode; } set { DaggerfallUnity.Settings.VitaHudMode = value; } }
        // Pad buttons with a tap and a hold (VitaTapHold), by joystick button number. Rear touch pad: a quick tap on the left half toggles
        // sneak, both halves held (two fingers) crouch until released
        readonly float[] vitaDownTime = new float[12];
        readonly bool[] vitaHeld = new bool[12];
        bool vitaRearActive, vitaRearMulti;
        Vector2 vitaRearStart, vitaRearLast;
        float vitaRearStartTime;
#endif
        bool startupComplete = false;

        float midScreenTextTimer = -1;
        float midScreenTextDelay = 1.5f;

        public bool ShowPopupText { get; set; }
        public bool ShowMidScreenText { get; set; }
        public bool ShowCrosshair { get; set; }
        public bool ShowVitals { get; set; }
        public bool ShowBreathBar { get; set; }
        public bool ShowCompass { get; set; }
        public bool ShowInteractionModeIcon { get; set; }
        public bool ShowLocalQuestPlaces { get; set; }
        public bool ShowEscortingFaces { get; set; }
        public bool ShowActiveSpells { get; set; }
        public bool ShowArrowCount { get; set; }

        public HUDLarge LargeHUD
        {
            get { return largeHUD; }
        }

        public PopupText PopupText
        {
            get { return popupText; }
        }

        public float CrosshairScale
        {
            get { return crosshairScale; }
            set { crosshairScale = value; }
        }

        public HUDVitals HUDVitals
        {
            get { return vitals; }
        }

        public HUDBreathBar HUDBreathBar
        {
            get { return breathBar; }
        }

        public HUDCompass HUDCompass
        {
            get { return compass; }
        }

        public EscortingNPCFacePanel EscortingFaces
        {
            get { return escortingFaces; }
        }

        public HUDPlaceMarker PlaceMarker
        {
            get { return placeMarker; }
        }

        public HUDQuestDebugger QuestDebugger
        {
            get { return questDebugger; }
        }

        public HUDActiveSpells ActiveSpells
        {
            get { return activeSpells; }
        }

        // Extra debug panel used by random systems. Only one active at a time
        public Panel DebugPanel
        {
            get
            {
                return debugPanel;
            }

            set
            {
                if(debugPanel != null)
                {
                    ParentPanel.Components.Remove(debugPanel);
                }

                debugPanel = value;

                if(debugPanel != null)
                {
                    ParentPanel.Components.Add(debugPanel);
                }
            }
        }

        public DaggerfallHUD(IUserInterfaceManager uiManager)
            :base(uiManager)
        {
            interactionModeIcon = new HUDInteractionModeIcon(crosshair);
            parentPanel.BackgroundColor = Color.clear;
            ShowPopupText = true;
            ShowMidScreenText = true;
            ShowCrosshair = DaggerfallUnity.Settings.Crosshair;
            ShowVitals = true;
            ShowBreathBar = true;
            ShowCompass = true;
            ShowInteractionModeIcon = DaggerfallUnity.Settings.InteractionModeIcon.ToLower() != "none";
            ShowEscortingFaces = true;
            ShowLocalQuestPlaces = true;
            ShowActiveSpells = true;
            ShowArrowCount = DaggerfallUnity.Settings.EnableArrowCounter;

            ParentPanel.Components.Add(largeHUD);
            ParentPanel.Components.Add(crosshair);
            ParentPanel.Components.Add(vitals);
            ParentPanel.Components.Add(breathBar);
            ParentPanel.Components.Add(compass);
            ParentPanel.Components.Add(interactionModeIcon);
            ParentPanel.Components.Add(flickerController);
        }

        protected override void Setup()
        {
            activeSpells.Size = NativePanel.Size;
            activeSpells.HorizontalAlignment = HorizontalAlignment.Center;
            NativePanel.Components.Add(activeSpells);

            popupText.Size = NativePanel.Size;
            NativePanel.Components.Add(popupText);

            midScreenTextLabel.HorizontalAlignment = HorizontalAlignment.Center;
            midScreenTextLabel.Position = new Vector2(0, midScreenTextDefaultY);
            NativePanel.Components.Add(midScreenTextLabel);

            placeMarker.Size = new Vector2(640, 400);
            placeMarker.AutoSize = AutoSizeModes.ScaleFreely;
            ParentPanel.Components.Add(placeMarker);

            escortingFaces.Size = NativePanel.Size;
            escortingFaces.AutoSize = AutoSizeModes.ScaleToFit;
            ParentPanel.Components.Add(escortingFaces);

            questDebugger.Size = new Vector2(640, 400);
            questDebugger.AutoSize = AutoSizeModes.ScaleToFit;
            ParentPanel.Components.Add(questDebugger);

            arrowCountTextLabel.TextColor = realArrowsColor;
            arrowCountTextLabel.ShadowPosition = Vector2.zero;
            ParentPanel.Components.Add(arrowCountTextLabel);
        }

#if UNITY_PSP2
        // Vita: while the large HUD is hidden, the small bars show once the player is hit (health drops while a hostile
        // enemy targets the player) and stay until no hostile enemy targets the player (+3 s), or while health is low. Being stalked
        // shows nothing, so the bars don't give the stalker away.
        const float vitaCombatCheckInterval = 0.5f, vitaCombatLinger = 3f, vitaLowHealth = 0.35f;
        float vitaNextCombatCheck, vitaCombatUntil;
        TextLabel vitaConsoleHint;
        Panel vitaConsoleGlyph;
        bool vitaHunted, vitaInCombat;
        int vitaLastHealth = -1;

        bool VitaWantVitals()
        {
            if (!GameManager.Instance.IsPlayingGame())
                return false;

            int health = GameManager.Instance.PlayerEntity.CurrentHealth;
            bool hit = vitaLastHealth >= 0 && health < vitaLastHealth;
            vitaLastHealth = health;
            if (hit || Time.time >= vitaNextCombatCheck)
            {
                vitaNextCombatCheck = Time.time + vitaCombatCheckInterval;
                vitaHunted = VitaHostileTargetsPlayer();
            }
            if (hit && vitaHunted)
                vitaInCombat = true;
            if (vitaInCombat && vitaHunted)
                vitaCombatUntil = Time.time + vitaCombatLinger;
            else if (Time.time >= vitaCombatUntil)
                vitaInCombat = false;

            return vitaInCombat || GameManager.Instance.PlayerEntity.CurrentHealthPercent < vitaLowHealth;
        }

        static bool VitaHostileTargetsPlayer()
        {
            foreach (Entity.DaggerfallEntityBehaviour enemy in ActiveGameObjectDatabase.GetActiveEnemyBehaviours())
            {
                EnemySenses senses = enemy.GetComponent<EnemySenses>();
                EnemyMotor motor = enemy.GetComponent<EnemyMotor>();
                if (senses && motor && motor.IsHostile && senses.Target == GameManager.Instance.PlayerEntityBehaviour)
                    return true;
            }
            return false;
        }

#endif
        public override void Update()
        {
            // Update HUD visibility
            popupText.Enabled = ShowPopupText;
            midScreenTextLabel.Enabled = ShowMidScreenText;
            crosshair.Enabled = ShowCrosshair;
            vitals.Enabled = ShowVitals;
            breathBar.Enabled = ShowBreathBar;
            compass.Enabled = ShowCompass;
            interactionModeIcon.Enabled = ShowInteractionModeIcon;
            placeMarker.Enabled = ShowLocalQuestPlaces;
            escortingFaces.EnableBorder = ShowEscortingFaces;
            questDebugger.Enabled = !(questDebugger.State == HUDQuestDebugger.DisplayState.Nothing);
            activeSpells.Enabled = ShowActiveSpells;

            // Large HUD will force certain other HUD elements off as they conflict in space or utility
            bool largeHUDwasEnabled = largeHUD.Enabled;
            bool largeHUDEnabled = DaggerfallUnity.Settings.LargeHUD;
#if UNITY_PSP2
            largeHUDEnabled = VitaHudMode == 1;
            if (VitaHudMode == 0)
            {
                // Hide the small vitals/compass too, so the screen is clear (bars come back in combat or at low health)
                vitals.Enabled = ShowVitals && VitaWantVitals();
                compass.Enabled = false;
                interactionModeIcon.Enabled = false;
            }
#endif
            if (largeHUDEnabled)
            {
                largeHUD.Enabled = true;
                vitals.Enabled = false;
                compass.Enabled = false;
                interactionModeIcon.Enabled = false;

                // Automatically scale to fit screen width or use custom scale
                largeHUD.AutoSize = (DaggerfallUnity.Settings.LargeHUDDocked) ? AutoSizeModes.ScaleToFit : AutoSizeModes.Scale;

                // Alignment when large HUD is undocked - 0=None/Default (centred), 1=Left, 2=Center, 3=Right
                if (!DaggerfallUnity.Settings.LargeHUDDocked)
                {
                    largeHUD.HorizontalAlignment = (HorizontalAlignment)DaggerfallUnity.Settings.LargeHUDUndockedAlignment;
                    if (largeHUD.HorizontalAlignment == HorizontalAlignment.None)
                        largeHUD.HorizontalAlignment = HorizontalAlignment.Center;
                }
            }
            else
            {
                largeHUD.Enabled = false;
            }

            if (largeHUDEnabled != largeHUDwasEnabled)
                RaiseOnLargeHUDToggleEvent();

            // Scale large HUD
            largeHUD.CustomScale = NativePanel.LocalScale;
            if (!DaggerfallUnity.Settings.LargeHUDDocked)
                largeHUD.CustomScale *= DaggerfallUnity.Settings.LargeHUDUndockedScale;

            // Scale HUD elements
            compass.Scale = NativePanel.LocalScale;
            vitals.Scale = NativePanel.LocalScale;
            breathBar.Scale = NativePanel.LocalScale;
            crosshair.CrosshairScale = CrosshairScale;
            interactionModeIcon.Scale = NativePanel.LocalScale;
            arrowCountTextLabel.Scale = NativePanel.LocalScale;

            // Align compass to screen panel
            Rect screenRect = ParentPanel.Rectangle;
            float compassX = screenRect.x + screenRect.width - (compass.Size.x);
            float compassY = screenRect.y + screenRect.height - (compass.Size.y);
            compass.Position = new Vector2(compassX, compassY);

            // Update midscreen text timer and remove once complete
            if (midScreenTextTimer != -1)
            {
                midScreenTextTimer += Time.deltaTime;
                if (midScreenTextTimer > midScreenTextDelay)
                {
                    midScreenTextTimer = -1;
                    midScreenTextLabel.Text = string.Empty;
                }
            }

            // Update arrow count if player holding an unsheathed bow
            // TODO: Find a spot for arrow counter when large HUD enabled (remembering player could be in 320x200 retro mode)
            arrowCountTextLabel.Enabled = false;
            if (!largeHUDEnabled && ShowArrowCount && !GameManager.Instance.WeaponManager.Sheathed)
            {
                EquipSlots slot = DaggerfallUnity.Settings.BowLeftHandWithSwitching ? EquipSlots.LeftHand : EquipSlots.RightHand;
                DaggerfallUnityItem held = GameManager.Instance.PlayerEntity.ItemEquipTable.GetItem(slot);
                if (held != null && held.ItemGroup == ItemGroups.Weapons &&
                    (held.TemplateIndex == (int)Weapons.Long_Bow || held.TemplateIndex == (int)Weapons.Short_Bow))
                {
                    // Arrow count label position is offset to left of compass and centred relative to compass height
                    // This is done every frame to handle adaptive resolutions
                    Vector2 arrowLabelPos = new Vector2(screenRect.width, screenRect.height);
                    arrowLabelPos.x -= compass.Size.x + arrowCountTextLabel.TextWidth + 8;
                    arrowLabelPos.y -= compass.Size.y / 2 + arrowCountTextLabel.TextHeight / 2;

                    DaggerfallUnityItem arrows = GameManager.Instance.PlayerEntity.Items.GetItem(ItemGroups.Weapons, (int)Weapons.Arrow, allowQuestItem: false, priorityToConjured: true);
                    arrowCountTextLabel.Text = (arrows != null) ? arrows.stackCount.ToString() : "0";
                    arrowCountTextLabel.TextColor = (arrows != null && arrows.IsSummoned) ? conjuredArrowsColor : realArrowsColor;
                    arrowCountTextLabel.TextScale = NativePanel.LocalScale.x;
                    arrowCountTextLabel.Position = arrowLabelPos;
                    arrowCountTextLabel.Enabled = true;
                }
            }

            HotkeySequence.KeyModifiers keyModifiers = HotkeySequence.GetKeyboardKeyModifiers();
            // Cycle quest debugger state
            if (DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.DebuggerToggle).IsDownWith(keyModifiers))
            {
                if (DaggerfallUnity.Settings.EnableQuestDebugger)
                    questDebugger.NextState();
            }

            if (DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.Pause).IsUpWith(keyModifiers))
            {
                DaggerfallUI.PostMessage(DaggerfallUIMessages.dfuiOpenPauseOptionsDialog);
            }

            // Toggle large HUD rendering
            if (DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.LargeHUDToggle).IsDownWith(keyModifiers))
            {
                DaggerfallUnity.Settings.LargeHUD = !DaggerfallUnity.Settings.LargeHUD;
            }

#if UNITY_PSP2
            // Vita pad, only while the HUD is on top (InputManager has no bindings for these). Tap = released within vitaSelectHoldSeconds,
            // hold = fires once at that time, before the release.
#if VITA_DRAGONRIDER
            bool vitaMounted = DragonRider.DragonRider.IsDragonMounted;
#else
            bool vitaMounted = false;
#endif
            int press;
            // Select: tap = spellbook, hold = HUD style box until Select is let go (GameManager leaves a Select-bound CastSpell to this)
            press = VitaTapHold(KeyCode.JoystickButton6);
            if (press == 1)
                DaggerfallUI.PostMessage(DaggerfallUIMessages.dfuiOpenSpellBookWindow);
            else if (press == 2)
                uiManager.PushWindow(new VitaHudStyleWindow(uiManager, this));

            // Circle: tap = inventory, or drops a readied spell
            // (PC: AbortSpell); hold = transport (horse, cart; the dragon: land / get off)
            press = VitaTapHold(KeyCode.JoystickButton1);
            if (press == 1)
            {
                if (GameManager.Instance.PlayerEffectManager && GameManager.Instance.PlayerEffectManager.HasReadySpell)
                    GameManager.Instance.PlayerEffectManager.AbortReadySpell();
                else
                    DaggerfallUI.PostMessage(DaggerfallUIMessages.dfuiOpenInventoryWindow);
            }
            else if (press == 2)
            {
                InputManager.Instance.VitaIgnoreBackRelease = true;
                DaggerfallUI.PostMessage(DaggerfallUIMessages.dfuiOpenTransportWindow);
            }

            // L: tap = the L spell (on the dragon: a wingbeat of boost), hold = quick menu until L is let go. R attacks (InputManager).
            press = VitaTapHold(KeyCode.JoystickButton4);
            if (press == 2)
                uiManager.PushWindow(new VitaQuickMenuWindow(uiManager, this));
            else if (press == 1)
            {
#if VITA_DRAGONRIDER
                if (vitaMounted)
                    DragonRider.DragonRider.VitaWingbeat();
                else
#endif
                    VitaQuickMenuWindow.CastLSpell();
            }

            // Square: tap = draw / sheathe, hold = swap hands (nothing on the dragon)
            press = vitaMounted ? 0 : VitaTapHold(KeyCode.JoystickButton2);
            if (press == 1)
                GameManager.Instance.WeaponManager.VitaToggleSheath();
            else if (press == 2)
                GameManager.Instance.WeaponManager.VitaToggleHand();

            // D-pad Up: tap = automap, hold = travel map (swapped by the pause menu's VitaDpadUpAutomap option)
            press = VitaTapHold(KeyCode.JoystickButton8);
            if (press > 0)
                DaggerfallUI.PostMessage((press == 1) != DaggerfallUnity.Settings.VitaDpadUpAutomap
                    ? DaggerfallUIMessages.dfuiOpenTravelMapWindow : DaggerfallUIMessages.dfuiOpenAutomap);

            // D-pad Left / Right: tap = hotkey 1 / 2, hold = hotkey 3 / 4 (set in the quick menu)
            press = VitaTapHold(KeyCode.JoystickButton11);
            if (press > 0)
                VitaQuickMenuWindow.UseHotkey(press == 1 ? 0 : 2);
            press = VitaTapHold(KeyCode.JoystickButton9);
            if (press > 0)
                VitaQuickMenuWindow.UseHotkey(press == 1 ? 1 : 3);

            // D-pad Down: tap = crouch / stand (crouching sneaks, PlayerSpeedChanger; on the dragon: hover / flight),
            // hold = action ring until Down is let go (Talk, Info, Grab, Rest, Use Magic Item, Steal; VitaQuickMenuWindow)
            press = VitaTapHold(KeyCode.JoystickButton10);
            if (press == 1)
            {
#if VITA_DRAGONRIDER
                if (vitaMounted)
                    DragonRider.DragonRider.VitaToggleFlightMode();
                else
#endif
                    PlayerHeightChanger.VitaRearCrouchPressed = true;
            }
            else if (press == 2 && !vitaMounted)
                uiManager.PushWindow(new VitaQuickMenuWindow(uiManager, this, true));

            // Start: tap = pause menu (GameManager, on release, as upstream), hold = logbook (opens before the release, so no pause)
            if (VitaTapHold(KeyCode.JoystickButton7) == 2)
                DaggerfallUI.PostMessage(DaggerfallUIMessages.dfuiOpenQuestJournalWindow);
#endif
#if UNITY_PSP2 && !UNITY_EDITOR
            // The console stays up after its keyboard is closed: Triangle and "Open the keyboard" (in the player's language) say how
            // to get the keyboard back
            bool consoleHint = Wenzil.Console.ConsoleUI.VitaOpen && !VitaKeyboard.IsOpen;
            if (consoleHint && vitaConsoleHint == null)
            {
                VitaQuickMenuWindow.MakeGlyphs();
                vitaConsoleHint = DaggerfallUI.AddTextLabel(DaggerfallUI.DefaultFont, Vector2.zero, TextManager.Instance.GetLocalizedText("vitaOpenKeyboard"), NativePanel);
                vitaConsoleGlyph = VitaQuickMenuWindow.GlyphPanel(VitaQuickMenuWindow.Glyph.Triangle, Vector2.zero, NativePanel);
                float left = Mathf.Round(160 - (vitaConsoleGlyph.Size.x + 3 + vitaConsoleHint.TextWidth) / 2);
                vitaConsoleGlyph.Position = new Vector2(left, 140);
                vitaConsoleHint.Position = new Vector2(left + vitaConsoleGlyph.Size.x + 3, 140);
            }
            if (vitaConsoleHint != null)
                vitaConsoleHint.Enabled = vitaConsoleGlyph.Enabled = consoleHint;
            UnityEngine.PSVita.PSVitaInput.secondaryTouchIsScreenSpace = true;
            Touch[] rear = UnityEngine.PSVita.PSVitaInput.touchesSecondary;
            if (rear.Length > 0)
            {
                if (!vitaRearActive)
                {
                    vitaRearActive = true;
                    vitaRearMulti = false;
                    vitaRearStart = rear[0].position;
                    vitaRearStartTime = Time.unscaledTime;
                }
                vitaRearMulti |= rear.Length > 1;
                vitaRearLast = rear[0].position;
            }
            else if (vitaRearActive)
            {
                vitaRearActive = false;
                // One quick tap in the top-middle third toggles crouch (and crouching sneaks, PlayerSpeedChanger)
                if (DaggerfallUnity.Settings.VitaTouchScreen && !vitaRearMulti && Time.unscaledTime - vitaRearStartTime < 0.5f && vitaRearStart.y > Screen.height / 2f &&
                    Mathf.Abs(vitaRearStart.x - Screen.width / 2f) < Screen.width / 6f && (vitaRearLast - vitaRearStart).magnitude < Screen.height / 10f)
                    PlayerHeightChanger.VitaRearCrouchPressed = true;
            }
#endif
            // Toggle HUD rendering
            if (DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.HUDToggle).IsDownWith(keyModifiers))
            {
                renderHUD = !renderHUD;
            }

            // Toggle Retro Renderer Postprocessing
            if (DaggerfallShortcut.GetBinding(DaggerfallShortcut.Buttons.ToggleRetroPP).IsDownWith(keyModifiers))
            {
                RetroRenderer retrorenderer = GameManager.Instance.RetroRenderer;
                if (retrorenderer)
                    retrorenderer.TogglePostprocessing();
            }

            flickerController.NextCycle();

            // Don't display persistent HUD elements during initial startup
            // Prevents HUD elements being shown briefly at wrong size/scale at game start
            if (!startupComplete && !GameManager.Instance.IsPlayingGame())
            {
                largeHUD.Enabled = false;
                vitals.Enabled = false;
                crosshair.Enabled = false;
                compass.Enabled = false;
            }
            else
            {
                startupComplete = true;
            }

            base.Update();
        }

        public override void Draw()
        {
            if (renderHUD)
                base.Draw();
        }

#if UNITY_PSP2
        // 1 = tapped (let go within vitaSelectHoldSeconds), 2 = held (once, at that time, before the release), 0 = neither yet
        int VitaTapHold(KeyCode key)
        {
            int b = key - KeyCode.JoystickButton0;
            if (Wenzil.Console.ConsoleUI.VitaOpen)
            {
                vitaHeld[b] = false;
                return 0;
            }
            if (Input.GetKeyDown(key))
            {
                vitaHeld[b] = true;
                vitaDownTime[b] = Time.unscaledTime;
            }
            if (!vitaHeld[b])
                return 0;
            if (Time.unscaledTime - vitaDownTime[b] >= vitaSelectHoldSeconds)
            {
                vitaHeld[b] = false;
                return 2;
            }
            if (Input.GetKeyUp(key))
            {
                vitaHeld[b] = false;
                return 1;
            }
            return 0;
        }
#endif

        public void SetMidScreenText(string message, float delay = 1.5f)
        {
            // Adjust position for variable sized large HUD
            // Text will remain in default position unless it needs to avoid being drawn under HUD
            if (DaggerfallUI.Instance.DaggerfallHUD != null && DaggerfallUnity.Settings.LargeHUD)
            {
                float offset = Screen.height - DaggerfallUI.Instance.DaggerfallHUD.LargeHUD.ScreenHeight;
                float localY = (offset / midScreenTextLabel.LocalScale.y) - 7;
                if (localY < midScreenTextDefaultY)
                    midScreenTextLabel.Position = new Vector2(0, (int)localY);
                else
                    midScreenTextLabel.Position = new Vector2(0, midScreenTextDefaultY);
            }

            // Set text and start timing
            midScreenTextLabel.Text = message;
            midScreenTextTimer = 0;
            midScreenTextDelay = delay;
            GameManager.Instance.PlayerEntity.Notebook.AddMessage(message);
        }

        #region Events

        // OnLargeHUDToggleEvent
        public delegate void OnLargeHUDToggleHandler();
        public static event OnLargeHUDToggleHandler OnLargeHUDToggle;
        protected virtual void RaiseOnLargeHUDToggleEvent()
        {
            if (OnLargeHUDToggle != null)
                OnLargeHUDToggle();
        }

        #endregion
    }
}