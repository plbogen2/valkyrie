using System.Collections.Generic;
using System.IO;
using Assets.Scripts.Content;
using Assets.Scripts.Quest;
using Assets.Scripts.QuestEditor;
using NUnit.Framework;
using UnityEngine;
using ValkyrieTools;

namespace Valkyrie.UnitTests
{
    [TestFixture]
    public class UniversalisBackportTests
    {
        [Test]
        public void IniRead_WhitespaceOnlyLines_DoesNotThrow()
        {
            string content = "[Section]\n   \n\t\nkey=value\n";
            IniData data = IniRead.ReadFromString(content, "test.ini");
            Assert.IsNotNull(data);
            Assert.AreEqual("value", data.Get("Section", "key"));
        }

        [Test]
        public void VarManager_TrimQuest_OneCharVariable_DoesNotThrow()
        {
            VarManager vm = new VarManager();
            vm.SetValue("x", 1f);
            vm.SetValue("%keep", 2f);
            vm.SetValue("$%alsoKeep", 3f);

            vm.TrimQuest();

            Assert.AreEqual(0f, vm.GetValue("x"));
            Assert.AreEqual(2f, vm.GetValue("%keep"));
            Assert.AreEqual(3f, vm.GetValue("$%alsoKeep"));
        }

        [Test]
        public void VarOperation_MalformedOperation_DoesNotThrow()
        {
            VarOperation op = new VarOperation("x,=");
            Assert.AreEqual("", op.var);
            Assert.AreEqual("", op.operation);
        }

        [Test]
        public void PuzzleCode_EmptyAndMismatchedLengths_DoNotThrow()
        {
            PuzzleCode.Answer emptyAnswer = new PuzzleCode.Answer("");
            Assert.AreEqual("", emptyAnswer.ToString());

            PuzzleCode.Answer spacedAnswer = new PuzzleCode.Answer("1  2 ");
            Assert.AreEqual("1 2", spacedAnswer.ToString());

            PuzzleCode.CodeGuess shortGuess = new PuzzleCode.CodeGuess(spacedAnswer, new List<int> { 1 });
            Assert.IsFalse(shortGuess.Correct());
            Assert.AreEqual(1, shortGuess.CorrectSpot());
        }

        [Test]
        public void GameTimer_FormatElapsed_FormatsMinutesAndHours()
        {
            Assert.AreEqual("00:05", GameTimer.FormatElapsed(5));
            Assert.AreEqual("02:30", GameTimer.FormatElapsed(150));
            Assert.AreEqual("1:01:05", GameTimer.FormatElapsed(3665));
        }

        [Test]
        public void TestMinisOverlay_PlaceRemoveAndClear_Works()
        {
            TestMinisOverlay.Clear();
            TestMinisOverlay.PlaceMini("Hero1", true, new Vector2(3.5f, -3.5f));
            Assert.AreEqual(1, TestMinisOverlay.GetMinis().Count);
            Assert.IsTrue(TestMinisOverlay.RemoveMini("Hero1"));
            Assert.AreEqual(0, TestMinisOverlay.GetMinis().Count);
        }

        [Test]
        public void CustomTranslationManager_InstallAndList_WorksInTempDir()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "valkyrie_test_" + System.Guid.NewGuid().ToString("N"));
            string srcFile = Path.Combine(tempDir, "src.txt");
            Directory.CreateDirectory(tempDir);
            try
            {
                File.WriteAllText(srcFile, ".,English\nKEY,Value\n");
                Assert.IsTrue(CustomTranslationManager.InstallTranslationFile(tempDir, "Spanish", srcFile));
                List<string> langs = CustomTranslationManager.ListLanguages(tempDir);
                Assert.Contains("Spanish", langs);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void QuestValidator_AutoFix_NormalizesSlashesUnhidesAndRaisesUI()
        {
            QuestData qd = new QuestData();
            qd.quest = new QuestData.Quest();
            qd.quest.hidden = true;

            QuestData.Tile tile = new QuestData.Tile("Tile1");
            tile.customImage = "img\\tile.png";
            qd.components["Tile1"] = tile;

            QuestData.UI ui = new QuestData.UI("UI1");
            ui.locationSpecified = true;
            ui.location = new Vector2(5f, 1f);
            qd.components["UI1"] = ui;

            int fixedCount = QuestValidator.AutoFix(qd);

            Assert.AreEqual(3, fixedCount);
            Assert.IsFalse(qd.quest.hidden);
            Assert.AreEqual("img/tile.png", tile.customImage);
            Assert.GreaterOrEqual(ui.location.y, 3.5f);
        }

        [Test]
        public void QuestValidator_ValidatePackage_FlagsUnreferencedSubquest()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "valkyrie_pkg_" + System.Guid.NewGuid().ToString("N"));
            string subDir = Path.Combine(tempDir, "sub1");
            Directory.CreateDirectory(subDir);
            try
            {
                File.WriteAllText(Path.Combine(tempDir, "quest.ini"), "[Quest]\nformat=21\n");
                File.WriteAllText(Path.Combine(subDir, "quest.ini"), "[Quest]\nformat=21\n");

                List<string> warnings = QuestValidator.ValidatePackage(tempDir);
                Assert.AreEqual(1, warnings.Count);
                StringAssert.Contains("sub1", warnings[0]);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
