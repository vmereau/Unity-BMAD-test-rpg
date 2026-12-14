using System;
using System.IO;
using Game.DevTools;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class PlaytestNoteFilesTests
    {
        // ── Numbering ─────────────────────────────────────────────────────────

        [Test]
        public void NextNoteIndex_EmptyOrNull_IsOne()
        {
            Assert.AreEqual(1, PlaytestNoteFiles.NextNoteIndex(new string[0]));
            Assert.AreEqual(1, PlaytestNoteFiles.NextNoteIndex(null));
        }

        [Test]
        public void NextNoteIndex_MixedExtensions_IsOnePastHighest()
        {
            string[] files = { "note-001.wav", "note-001.json", "note-002.jpg", "note-007.json" };
            Assert.AreEqual(8, PlaytestNoteFiles.NextNoteIndex(files));
        }

        [Test]
        public void NextNoteIndex_Gaps_FollowHighestNotCount()
        {
            Assert.AreEqual(10, PlaytestNoteFiles.NextNoteIndex(new[] { "note-003.json", "note-009.jpg" }));
        }

        [Test]
        public void NextNoteIndex_IgnoresJunkNames_AndReadsFullPaths()
        {
            string[] files =
            {
                "readme.txt", "note-abc.json", "note-.wav", "Note-050.json", "", null,
                Path.Combine("C:", "PlaytestSessions", "2026-12-14", "note-004.wav"),
            };
            Assert.AreEqual(5, PlaytestNoteFiles.NextNoteIndex(files));
        }

        [Test]
        public void NoteBaseName_PadsToThreeDigits()
        {
            Assert.AreEqual("note-008", PlaytestNoteFiles.NoteBaseName(8));
            Assert.AreEqual("note-1234", PlaytestNoteFiles.NoteBaseName(1234));
        }

        [Test]
        public void SessionFolder_IsRootPlusIsoDate()
        {
            string folder = PlaytestNoteFiles.SessionFolder("root", new DateTime(2026, 12, 4, 23, 59, 0));
            Assert.AreEqual(Path.Combine("root", "2026-12-04"), folder);
        }

        // ── WAV ───────────────────────────────────────────────────────────────

        [Test]
        public void EncodeWav_HeaderFields()
        {
            byte[] wav = PlaytestNoteFiles.EncodeWav(new float[100], 100, 16000);

            Assert.AreEqual(44 + 200, wav.Length);
            Assert.AreEqual("RIFF", Ascii(wav, 0));
            Assert.AreEqual(36 + 200, BitConverter.ToInt32(wav, 4));
            Assert.AreEqual("WAVE", Ascii(wav, 8));
            Assert.AreEqual("fmt ", Ascii(wav, 12));
            Assert.AreEqual(1, BitConverter.ToInt16(wav, 20));      // PCM
            Assert.AreEqual(1, BitConverter.ToInt16(wav, 22));      // mono
            Assert.AreEqual(16000, BitConverter.ToInt32(wav, 24));
            Assert.AreEqual(32000, BitConverter.ToInt32(wav, 28));  // byte rate
            Assert.AreEqual(16, BitConverter.ToInt16(wav, 34));     // bits
            Assert.AreEqual("data", Ascii(wav, 36));
            Assert.AreEqual(200, BitConverter.ToInt32(wav, 40));
        }

        [Test]
        public void EncodeWav_SamplesClampedAndScaled()
        {
            byte[] wav = PlaytestNoteFiles.EncodeWav(new[] { 0f, 1f, -1f, 2f, -3f, 0.5f }, 6, 16000);

            Assert.AreEqual(0, Sample(wav, 0));
            Assert.AreEqual(short.MaxValue, Sample(wav, 1));
            Assert.AreEqual(-short.MaxValue, Sample(wav, 2));
            Assert.AreEqual(short.MaxValue, Sample(wav, 3));
            Assert.AreEqual(-short.MaxValue, Sample(wav, 4));
            Assert.AreEqual((short)Math.Round(0.5 * short.MaxValue), Sample(wav, 5));
        }

        [Test]
        public void EncodeWav_CountClampedToArray_AndNullIsHeaderOnly()
        {
            Assert.AreEqual(44 + 6, PlaytestNoteFiles.EncodeWav(new float[3], 50, 16000).Length);
            Assert.AreEqual(44 + 4, PlaytestNoteFiles.EncodeWav(new float[3], 2, 16000).Length);
            Assert.AreEqual(44, PlaytestNoteFiles.EncodeWav(new float[3], -1, 16000).Length);
            byte[] empty = PlaytestNoteFiles.EncodeWav(null, 10, 16000);
            Assert.AreEqual(44, empty.Length);
            Assert.AreEqual(0, BitConverter.ToInt32(empty, 40));
        }

        // ── Downmix / peak ────────────────────────────────────────────────────

        [Test]
        public void DownmixToMono_AveragesInterleavedChannels_AndClampsFrames()
        {
            float[] stereo = { 1f, 0f, 0.5f, 0.5f, -1f, 1f };
            CollectionAssert.AreEqual(new[] { 0.5f, 0.5f, 0f }, PlaytestNoteFiles.DownmixToMono(stereo, 3, 2));
            Assert.AreEqual(3, PlaytestNoteFiles.DownmixToMono(stereo, 99, 2).Length);
        }

        [Test]
        public void DownmixToMono_MonoReturnsSameArray_NullIsEmpty()
        {
            float[] mono = { 0.1f, 0.2f };
            Assert.AreSame(mono, PlaytestNoteFiles.DownmixToMono(mono, 2, 1));
            Assert.AreEqual(0, PlaytestNoteFiles.DownmixToMono(null, 5, 2).Length);
        }

        [Test]
        public void Peak_IsHighestAbsoluteWithinCount()
        {
            float[] s = { 0.1f, -0.6f, 0.3f, 0.9f };
            Assert.AreEqual(0.6f, PlaytestNoteFiles.Peak(s, 3), 1e-6f);
            Assert.AreEqual(0.9f, PlaytestNoteFiles.Peak(s, 99), 1e-6f);
            Assert.AreEqual(0f, PlaytestNoteFiles.Peak(s, 0));
            Assert.AreEqual(0f, PlaytestNoteFiles.Peak(null, 3));
        }

        private static string Ascii(byte[] b, int at) => System.Text.Encoding.ASCII.GetString(b, at, 4);
        private static short Sample(byte[] wav, int i) => BitConverter.ToInt16(wav, 44 + i * 2);
    }
}
