using System.Collections.Generic;
using Assets.Scripts.Content;
using NUnit.Framework;
using UnityEngine;
using ValkyrieTools;

namespace Valkyrie.UnitTests
{
    [TestFixture]
    public class QuestEditorSnapTests
    {
        [SetUp]
        public void Setup()
        {
            ValkyrieDebug.enabled = false;
        }

        [TearDown]
        public void TearDown()
        {
            ValkyrieDebug.enabled = true;
        }

        [Test]
        public void IsEdgeWallOrDoorToken_IdentifiesWallAndDoorTokensOnly()
        {
            Assert.IsTrue(ToolsButton.IsEdgeWallOrDoorToken("TokenWallInside"));
            Assert.IsTrue(ToolsButton.IsEdgeWallOrDoorToken("TokenWallOutside"));
            Assert.IsTrue(ToolsButton.IsEdgeWallOrDoorToken("TokenWallInsideGreen"));
            Assert.IsTrue(ToolsButton.IsEdgeWallOrDoorToken("TokenWallOutsideGreen"));
            Assert.IsTrue(ToolsButton.IsEdgeWallOrDoorToken("TokenDoorInside"));
            Assert.IsTrue(ToolsButton.IsEdgeWallOrDoorToken("TokenDoorOutside"));

            Assert.IsFalse(ToolsButton.IsEdgeWallOrDoorToken("TokenSearch"));
            Assert.IsFalse(ToolsButton.IsEdgeWallOrDoorToken("TokenExplore"));
            Assert.IsFalse(ToolsButton.IsEdgeWallOrDoorToken(""));
            Assert.IsFalse(ToolsButton.IsEdgeWallOrDoorToken(null));
        }

        [Test]
        public void GetTileWorldRect_HandlesRotationsAndAspect15()
        {
            Dictionary<string, TileSideData> sides = new Dictionary<string, TileSideData>
            {
                {
                    "SideFoyer",
                    new TileSideData("SideFoyer", new Dictionary<string, string> { { "name", "Foyer" }, { "pps", "100" }, { "aspect", "1.5" } }, "")
                }
            };

            QuestData.Tile tile0 = new QuestData.Tile("Tile0", new Dictionary<string, string> { { "side", "SideFoyer" }, { "xposition", "0" }, { "yposition", "0" }, { "rotation", "0" } }, "");
            Rect rect0 = ToolsButton.GetTileWorldRect(tile0, sides);
            Assert.AreEqual(0f, rect0.xMin, 0.001f);
            Assert.AreEqual(10.5f, rect0.xMax, 0.001f);
            Assert.AreEqual(-7f, rect0.yMin, 0.001f);
            Assert.AreEqual(0f, rect0.yMax, 0.001f);

            QuestData.Tile tile90 = new QuestData.Tile("Tile90", new Dictionary<string, string> { { "side", "SideFoyer" }, { "xposition", "0" }, { "yposition", "0" }, { "rotation", "90" } }, "");
            Rect rect90 = ToolsButton.GetTileWorldRect(tile90, sides);
            Assert.AreEqual(0f, rect90.xMin, 0.001f);
            Assert.AreEqual(7f, rect90.xMax, 0.001f);
            Assert.AreEqual(0f, rect90.yMin, 0.001f);
            Assert.AreEqual(10.5f, rect90.yMax, 0.001f);
        }

        [Test]
        public void SnapEdgeWallOrDoorToken_SnapsAndOrientsToAllFourEdges()
        {
            Dictionary<string, TileSideData> sides = new Dictionary<string, TileSideData>
            {
                {
                    "SideFoyer",
                    new TileSideData("SideFoyer", new Dictionary<string, string> { { "name", "Foyer" }, { "pps", "100" }, { "aspect", "1.5" } }, "")
                }
            };
            Dictionary<string, QuestData.QuestComponent> components = new Dictionary<string, QuestData.QuestComponent>
            {
                { "TileFoyer", new QuestData.Tile("TileFoyer", new Dictionary<string, string> { { "side", "SideFoyer" }, { "xposition", "0" }, { "yposition", "0" }, { "rotation", "0" } }, "") }
            };

            // North edge (top-left doorway at 1.75, 0)
            Assert.IsTrue(ToolsButton.SnapEdgeWallOrDoorToken(new Vector2(1.4f, -0.3f), "TokenWallInside", components, sides, null, out Vector2 nPos, out int nRot));
            Assert.AreEqual(1.75f, nPos.x, 0.001f);
            Assert.AreEqual(0f, nPos.y, 0.001f);
            Assert.AreEqual(0, nRot);

            // West edge (left doorway at 0, -5.25)
            Assert.IsTrue(ToolsButton.SnapEdgeWallOrDoorToken(new Vector2(0.4f, -5.0f), "TokenWallInside", components, sides, null, out Vector2 wPos, out int wRot));
            Assert.AreEqual(0f, wPos.x, 0.001f);
            Assert.AreEqual(-5.25f, wPos.y, 0.001f);
            Assert.AreEqual(90, wRot);

            // South edge (bottom-right doorway at 8.75, -7)
            Assert.IsTrue(ToolsButton.SnapEdgeWallOrDoorToken(new Vector2(8.6f, -6.7f), "TokenWallInside", components, sides, null, out Vector2 sPos, out int sRot));
            Assert.AreEqual(8.75f, sPos.x, 0.001f);
            Assert.AreEqual(-7f, sPos.y, 0.001f);
            Assert.AreEqual(180, sRot);

            // East edge (bottom-right doorway at 10.5, -5.25) - even if cursor is slightly outside
            Assert.IsTrue(ToolsButton.SnapEdgeWallOrDoorToken(new Vector2(10.8f, -5.1f), "TokenWallInside", components, sides, null, out Vector2 ePos, out int eRot));
            Assert.AreEqual(10.5f, ePos.x, 0.001f);
            Assert.AreEqual(-5.25f, ePos.y, 0.001f);
            Assert.AreEqual(270, eRot);

            // Outside wall token placed outside East edge faces outward (90 deg)
            Assert.IsTrue(ToolsButton.SnapEdgeWallOrDoorToken(new Vector2(10.8f, -5.1f), "TokenWallOutside", components, sides, null, out Vector2 eoPos, out int eoRot));
            Assert.AreEqual(10.5f, eoPos.x, 0.001f);
            Assert.AreEqual(-5.25f, eoPos.y, 0.001f);
            Assert.AreEqual(90, eoRot);
        }

        [Test]
        public void SnapEdgeWallOrDoorToken_SharedEdgeSelectsSideBasedOnCursor()
        {
            Dictionary<string, TileSideData> sides = new Dictionary<string, TileSideData>
            {
                {
                    "Side7x7",
                    new TileSideData("Side7x7", new Dictionary<string, string> { { "name", "Room" }, { "pps", "100" }, { "size", "7 7" } }, "")
                }
            };
            Dictionary<string, QuestData.QuestComponent> components = new Dictionary<string, QuestData.QuestComponent>
            {
                { "TileBottom", new QuestData.Tile("TileBottom", new Dictionary<string, string> { { "side", "Side7x7" }, { "xposition", "0" }, { "yposition", "0" }, { "rotation", "0" } }, "") },
                { "TileTop", new QuestData.Tile("TileTop", new Dictionary<string, string> { { "side", "Side7x7" }, { "xposition", "0" }, { "yposition", "7" }, { "rotation", "0" } }, "") }
            };

            // Cursor slightly below shared edge (y = 0) -> faces into TileBottom (0 deg)
            Assert.IsTrue(ToolsButton.SnapEdgeWallOrDoorToken(new Vector2(1.75f, -0.2f), "TokenDoorInside", components, sides, null, out Vector2 bPos, out int bRot));
            Assert.AreEqual(1.75f, bPos.x, 0.001f);
            Assert.AreEqual(0f, bPos.y, 0.001f);
            Assert.AreEqual(0, bRot);

            // Cursor slightly above shared edge (y = 0) -> faces into TileTop (180 deg)
            Assert.IsTrue(ToolsButton.SnapEdgeWallOrDoorToken(new Vector2(1.75f, 0.2f), "TokenDoorOutside", components, sides, null, out Vector2 tPos, out int tRot));
            Assert.AreEqual(1.75f, tPos.x, 0.001f);
            Assert.AreEqual(0f, tPos.y, 0.001f);
            Assert.AreEqual(180, tRot);
        }

        [Test]
        public void SnapEdgeWallOrDoorToken_ReturnsFalseWhenNoTilesExist()
        {
            Dictionary<string, QuestData.QuestComponent> empty = new Dictionary<string, QuestData.QuestComponent>();
            Assert.IsFalse(ToolsButton.SnapEdgeWallOrDoorToken(new Vector2(1f, 2f), "TokenWallInside", empty, null, null, out _, out _));
        }
    }
}
