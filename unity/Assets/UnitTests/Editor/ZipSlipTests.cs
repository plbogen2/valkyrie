using System;
using System.IO;
using Ionic.Zip;
using NUnit.Framework;

namespace Valkyrie.UnitTests
{
    [TestFixture]
    public class ZipSlipTests
    {
        private string tempDir;
        private string zipPath;
        private string targetDir;

        [SetUp]
        public void Setup()
        {
            ValkyrieTools.ValkyrieDebug.enabled = false;
            
            tempDir = Path.Combine(Path.GetTempPath(), "ValkyrieZipSlipTests_" + Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            
            zipPath = Path.Combine(tempDir, "test.zip");
            targetDir = Path.Combine(tempDir, "extract");
            Directory.CreateDirectory(targetDir);

            // Create malicious zip using Ionic.Zip
            using (Ionic.Zip.ZipFile archive = new Ionic.Zip.ZipFile())
            {
                archive.AddEntry("good.txt", "good");

                // Malicious entry that tries to write to the parent directory of targetDir
                Ionic.Zip.ZipEntry entry2 = archive.AddEntry("../evil.txt", "evil");
                // In case AddEntry strips the path, force it:
                entry2.FileName = "../evil.txt";
                
                archive.Save(zipPath);
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
            
            ValkyrieTools.ValkyrieDebug.enabled = true;
        }

        [Test]
        public void ZipManager_ExtractFull_MitigatesZipSlip()
        {
            // Act
            ZipManager.Extract(targetDir, zipPath, ZipManager.Extract_mode.ZIPMANAGER_EXTRACT_FULL);

            // Assert
            Assert.IsTrue(File.Exists(Path.Combine(targetDir, "good.txt")), "Good file should be extracted.");
            Assert.IsFalse(File.Exists(Path.Combine(tempDir, "evil.txt")), "Evil file should NOT be extracted outside target directory!");
        }

        [Test]
        public void ZipManager_ExtractIniTxtPic_BlocksSelectionInjectionAndTraversal()
        {
            string picZip = Path.Combine(tempDir, "pic_inject.zip");
            string picTarget = Path.Combine(tempDir, "pic_extract");
            Directory.CreateDirectory(picTarget);

            using (Ionic.Zip.ZipFile archive = new Ionic.Zip.ZipFile())
            {
                archive.AddEntry("quest.ini", "[Quest]\nimage=' or name = '*\n");
                archive.AddEntry("secret.txt", "should_not_extract");
                Ionic.Zip.ZipEntry evil = archive.AddEntry("../evil_pic.png", "evil");
                evil.FileName = "../evil_pic.png";
                archive.Save(picZip);
            }

            ZipManager.Extract(picTarget, picZip, ZipManager.Extract_mode.ZIPMANAGER_EXTRACT_INI_TXT_PIC);

            Assert.IsTrue(File.Exists(Path.Combine(picTarget, "quest.ini")));
            Assert.IsFalse(File.Exists(Path.Combine(picTarget, "secret.txt")));
            Assert.IsFalse(File.Exists(Path.Combine(tempDir, "evil_pic.png")));
        }

        [Test]
        public void ZipManager_ExtractSaveIniPic_BlocksTraversalAndExtractsNestedQuestIni()
        {
            string saveZip = Path.Combine(tempDir, "save_traversal.zip");
            string saveTarget = Path.Combine(tempDir, "save_extract");
            Directory.CreateDirectory(saveTarget);

            using (Ionic.Zip.ZipFile archive = new Ionic.Zip.ZipFile())
            {
                archive.AddEntry("save.ini", "[Save]\n");
                archive.AddEntry("quest/quest.ini", "[Quest]\n");
                Ionic.Zip.ZipEntry evil = archive.AddEntry("../quest.ini", "evil");
                evil.FileName = "../quest.ini";
                archive.Save(saveZip);
            }

            ZipManager.Extract(saveTarget, saveZip, ZipManager.Extract_mode.ZIPMANAGER_EXTRACT_SAVE_INI_PIC);

            Assert.IsTrue(File.Exists(Path.Combine(saveTarget, "save.ini")));
            Assert.IsTrue(File.Exists(Path.Combine(saveTarget, "quest", "quest.ini")));
            Assert.IsFalse(File.Exists(Path.Combine(tempDir, "quest.ini")));
        }

        [Test]
        public void ZipManager_IsEntryPathSafe_RejectsRootedAndTraversalPaths()
        {
            string basePath = Path.GetFullPath(targetDir) + Path.DirectorySeparatorChar;
            Assert.IsTrue(ZipManager.IsEntryPathSafe(basePath, "quest/quest.ini"));
            Assert.IsFalse(ZipManager.IsEntryPathSafe(basePath, ""));
            Assert.IsFalse(ZipManager.IsEntryPathSafe(basePath, "../outside.txt"));
            Assert.IsFalse(ZipManager.IsEntryPathSafe(basePath, "/etc/passwd"));
        }
    }
}
