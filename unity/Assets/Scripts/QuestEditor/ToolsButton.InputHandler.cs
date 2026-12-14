using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Screens;
using Assets.Scripts.UI;
using Assets.Scripts.UI.Toolkit;
using Assets.Scripts;

public partial class ToolsButton
{
    private class EditorToolbarInputHandler : MonoBehaviour
    {
        public System.Action onSave;
        public System.Action onQuickTest;
        public Label coordHud;
        private Vector2 mouseDownBoardPos;
        private bool trackingClick = false;
        private bool draggingComponent = false;
        private Vector2 dragStartBoardPos;
        private Vector2 dragStartCompPos;

        private static bool IsTypingInInputField()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null &&
                es.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>() != null)
            {
                return true;
            }
            VisualElement hud = UIDocumentHost.GetHudLayer();
            if (hud != null && hud.panel != null && hud.panel.focusController != null &&
                hud.panel.focusController.focusedElement is TextField)
            {
                return true;
            }
            VisualElement modal = UIDocumentHost.GetModalLayer();
            if (modal != null && modal.panel != null && modal.panel.focusController != null &&
                modal.panel.focusController.focusedElement is TextField)
            {
                return true;
            }
            return false;
        }

        private void Update()
        {
            Game game = Game.Get();
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool typing = IsTypingInInputField();

            if (ctrl && Input.GetKeyDown(KeyCode.S))
            {
                onSave?.Invoke();
            }
            else if (ctrl && Input.GetKeyDown(KeyCode.F))
            {
                QuestEditorData.TypeSelect();
            }
            else if (Input.GetKeyDown(KeyCode.F5))
            {
                onQuickTest?.Invoke();
            }
            else if (!typing && Input.GetKeyDown(KeyCode.Tab))
            {
                if (game != null && game.qed != null && game.qed.selection != null)
                {
                    EditorComponent.IsCollapsed = !EditorComponent.IsCollapsed;
                    game.qed.selection.Update();
                }
            }
            else if (!typing && Input.GetKeyDown(KeyCode.R))
            {
                RotateSelected(shift ? -90 : 90);
            }
            else if (!typing && Input.GetKeyDown(KeyCode.Delete))
            {
                if (!HasOpenDialog() &&
                    game != null && game.qed != null && game.qed.selection != null &&
                    game.qed.selection.component != null)
                {
                    game.qed.selection.Delete();
                }
            }
            else if (!typing && (Input.GetKeyDown(KeyCode.H) || (shift && Input.GetKeyDown(KeyCode.Slash))))
            {
                ShowShortcutsHelp();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (HasOpenDialog())
                {
                    Destroyer.Dialog();
                    return;
                }
                if (game != null && game.qed != null && game.qed.selection != null &&
                    (game.qed.selection.gettingPosition || game.qed.selection.gettingPositionSnap))
                {
                    game.qed.selection.gettingPosition = false;
                    game.qed.selection.gettingPositionSnap = false;
                    game.qed.selection.Update();
                    UIToast.Show("Placement cancelled");
                    return;
                }
            }

            if (game == null || !game.editMode || game.cc == null || game.CurrentQuest == null || game.CurrentQuest.qd == null) return;

            Vector2 boardPos = game.cc.GetMouseBoardPlane();
            if (coordHud != null)
            {
                coordHud.text = string.Format(System.Globalization.CultureInfo.InvariantCulture, "x: {0:0.0}  y: {1:0.0}", boardPos.x, boardPos.y);
            }

            bool hasDialog = HasOpenDialog();
            bool pickingPos = game.qed != null && game.qed.selection != null &&
                (game.qed.selection.gettingPosition || game.qed.selection.gettingPositionSnap);
            if (hasDialog || pickingPos)
            {
                trackingClick = false;
                draggingComponent = false;
                return;
            }

            float uiX = Input.mousePosition.x / UIScaler.GetPixelsPerUnit();
            float uiY = UIScaler.GetHeightUnits() - (Input.mousePosition.y / UIScaler.GetPixelsPerUnit());
            bool overSidebar = EditorComponent.IsCollapsed ? (uiX <= 2.3f && uiY <= 1.3f) : (uiX <= 21.2f);
            bool overEditorUI = overSidebar || uiY <= 2.7f || uiY >= UIScaler.GetHeightUnits() - 2.6f;

            // Right-drag selected spatial component directly on the board
            if (Input.GetMouseButtonDown(1) && !overEditorUI && game.qed != null && game.qed.selection != null)
            {
                var comp = game.qed.selection.component;
                if (comp is QuestData.Tile || comp is QuestData.Token || comp is QuestData.Spawn || comp is QuestData.Door)
                {
                    draggingComponent = true;
                    dragStartBoardPos = boardPos;
                    dragStartCompPos = comp.location;
                }
            }
            else if (Input.GetMouseButton(1) && draggingComponent && game.qed != null && game.qed.selection != null)
            {
                var comp = game.qed.selection.component;
                if (comp != null)
                {
                    Vector2 target = dragStartCompPos + (boardPos - dragStartBoardPos);
                    bool rotChanged = false;
                    if (!shift)
                    {
                        if (comp is QuestData.Tile)
                        {
                            float step = game.gameType != null ? game.gameType.TileRound() : 1f;
                            target = SnapToGrid(target, step);
                        }
                        else if (comp is QuestData.Token tok &&
                                 IsEdgeWallOrDoorToken(tok.tokenName) &&
                                 game.gameType is MoMGameType &&
                                 SnapEdgeWallOrDoorToken(
                                     target,
                                     tok.tokenName,
                                     game.CurrentQuest.qd.components,
                                     BuildSideMap(game),
                                     game.CurrentQuest.boardItems,
                                     out Vector2 snappedPos,
                                     out int snappedRot))
                        {
                            target = snappedPos;
                            if (tok.rotation != snappedRot)
                            {
                                tok.rotation = snappedRot;
                                rotChanged = true;
                            }
                        }
                        else
                        {
                            float step = game.gameType != null ? game.gameType.SelectionRound() : 0.25f;
                            target = SnapToGrid(target, step);
                        }
                    }
                    if (Vector2.Distance(comp.location, target) > 0.01f || rotChanged)
                    {
                        comp.location = target;
                        comp.locationSpecified = true;
                        game.CurrentQuest.Remove(comp.sectionName);
                        game.CurrentQuest.Add(comp.sectionName);
                        game.CurrentQuest.ChangeAlpha(comp.sectionName, 1f);
                    }
                }
            }
            else if (Input.GetMouseButtonUp(1) && draggingComponent)
            {
                draggingComponent = false;
                if (game.qed != null && game.qed.selection != null)
                {
                    game.qed.selection.Update();
                }
            }

            if (Input.GetMouseButtonDown(0) && !overEditorUI)
            {
                mouseDownBoardPos = boardPos;
                trackingClick = true;
            }
            else if (Input.GetMouseButtonUp(0) && trackingClick)
            {
                trackingClick = false;
                if (!overEditorUI && Vector2.Distance(mouseDownBoardPos, boardPos) < 0.2f)
                {
                    Dictionary<string, TileSideData> sideMap = BuildSideMap(game);
                    string hit = FindBoardComponentAt(boardPos, game.CurrentQuest.qd.components, sideMap);
                    if (!string.IsNullOrEmpty(hit))
                    {
                        QuestEditorData.SelectComponent(hit);
                    }
                }
            }
        }
    }
}
