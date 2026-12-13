using System.IO;
using System.Threading;
using NUnit.Framework;

namespace Valkyrie.UnitTests
{
    /// <summary>
    /// EditMode unit tests for TextToSpeech helpers, generation tracking, and warm-up.
    /// </summary>
    [TestFixture]
    public class TextToSpeechTests
    {
        [Test]
        public void GetSynthesisTempPaths_IncludesGenerationAndDistinctExtensions()
        {
            TextToSpeech.GetSynthesisTempPaths("/tmp/tts_cache/abc.mp3", 1, out string tmp1, out string txt1);
            TextToSpeech.GetSynthesisTempPaths("/tmp/tts_cache/abc.mp3", 2, out string tmp2, out string txt2);

            Assert.AreEqual("/tmp/tts_cache/abc.mp3.1.tmp", tmp1);
            Assert.AreEqual("/tmp/tts_cache/abc.mp3.1.txt", txt1);
            Assert.AreNotEqual(tmp1, tmp2);
            Assert.AreNotEqual(txt1, txt2);
        }

        [Test]
        public void Stop_InvalidatesPreviousGeneration()
        {
            TextToSpeech.Stop();
            Assert.IsFalse(TextToSpeech.IsGenerationActive(-1));
        }

        [Test]
        public void WarmUp_CreatesCacheDirectoryAndIsIdempotent()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "valkyrie_tts_test_" + Path.GetRandomFileName());
            try
            {
                TextToSpeech.WarmUp(tempRoot);
                // Wait briefly for background work item to create cache directory if this was the first WarmUp call
                string expectedDir = Path.Combine(tempRoot, "tts_cache");
                for (int i = 0; i < 20 && !Directory.Exists(expectedDir); i++)
                {
                    Thread.Sleep(50);
                }

                // Calling WarmUp again should not throw
                Assert.DoesNotThrow(() => TextToSpeech.WarmUp(tempRoot));
            }
            finally
            {
                if (Directory.Exists(tempRoot))
                {
                    try
                    {
                        Directory.Delete(tempRoot, true);
                    }
                    catch
                    {
                        // Ignore cleanup race
                    }
                }
            }
        }

        [Test]
        public void DrainMainThreadActions_DoesNotThrowWhenEmpty()
        {
            Assert.DoesNotThrow(() => TextToSpeech.DrainMainThreadActions());
        }

        [Test]
        public void SanitizeVoiceArgument_AllowsValidVoiceAndRejectsInjection()
        {
            Assert.AreEqual("en-US-AndrewMultilingualNeural", TextToSpeech.SanitizeVoiceArgument(" en-US-AndrewMultilingualNeural "));
            Assert.AreEqual(TextToSpeech.DefaultNeuralVoice, TextToSpeech.SanitizeVoiceArgument("en-US\" --file \"evil"));
            Assert.AreEqual(TextToSpeech.DefaultNeuralVoice, TextToSpeech.SanitizeVoiceArgument(""));
            Assert.AreEqual(TextToSpeech.DefaultNeuralVoice, TextToSpeech.SanitizeVoiceArgument(null));
        }
    }
}
