using System;
using System.Collections.Generic;
using System.Linq;
using Game.Audio;
using Game.Dialogue;
using Game.Editor.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for cutting a long recording into lines: <see cref="VoiceWordAligner"/>,
    /// <see cref="VoiceCutter"/> and <see cref="VoiceRecordingImporter.CutLines"/> (spec-voice-clip-tools).</summary>
    public class VoiceRecordingCutTests
    {
        private const int RATE = 8000;

        /// <summary>A fake recording: each word is a tone, with a chosen silence before it.</summary>
        private class Recording
        {
            public readonly List<HeardWord> Heard = new();
            private readonly List<float> _samples = new();
            private readonly int _rate;

            public Recording(int rate = RATE) => _rate = rate;

            public float[] Samples => _samples.ToArray();
            public float Now => (float)_samples.Count / _rate;

            public Recording Silence(float seconds)
            {
                for (int i = 0; i < Mathf.RoundToInt(seconds * _rate); i++) _samples.Add(0f);
                return this;
            }

            /// <summary>Words said in a row (0.2 s each, 0.05 s apart). A word's heard text is what the recogniser returns.</summary>
            public Recording Say(string words, float amplitude = 0.3f, bool recognised = true)
            {
                foreach (string word in words.Split(' '))
                {
                    float start = Now;
                    for (int i = 0; i < _rate / 5; i++) _samples.Add(amplitude * Mathf.Sin(i * 0.5f));
                    if (recognised) Heard.Add(new HeardWord(word, start, Now));
                    Silence(0.05f);
                }
                return this;
            }
        }

        private static VoiceScript Script(params (string text, BarkDelivery delivery)[] lines) => new()
        {
            voice = "Voice_Test",
            lines = lines.Select((l, i) => new VoiceScript.Entry
                { source = "guid", sourceName = "Set", lineId = i + 1, text = l.text, delivery = l.delivery.ToString() }).ToList(),
        };

        private static VoiceScript Script(params string[] lines) => Script(lines.Select(l => (l, BarkDelivery.Plain)).ToArray());

        private static List<VoiceRecordingImporter.Take> Cut(VoiceScript script, Recording r, List<Vector2> unused = null) =>
            VoiceRecordingImporter.CutLines(script, r.Heard, r.Samples, RATE, unused);

        private static float Seconds(VoiceRecordingImporter.Take take) => (float)take.Cut.Samples.Length / RATE;

        [Test]
        public void EveryLineHeard_GivesOneTrimmedClipEach()
        {
            Recording r = new Recording().Silence(0.4f).Say("Hold on").Silence(0.5f).Say("Stop right there").Silence(0.7f);
            var takes = Cut(Script("Hold on!", "Stop right there!"), r);
            Assert.IsTrue(takes.All(t => t.Problem == null && t.Review == ""));
            Assert.AreEqual(0.4f, takes[0].Cut.Start, 0.05f, "leading silence trimmed");
            Assert.AreEqual(0.45f, Seconds(takes[0]), 0.1f);
            Assert.AreEqual(0.70f, Seconds(takes[1]), 0.1f);
        }

        [Test]
        public void PauseInsideALine_LongerThanBetweenLines_StaysInOneClip()
        {
            Recording r = new Recording().Say("Hey").Silence(0.9f).Say("I saw that").Silence(0.3f).Say("Thief");
            var takes = Cut(Script("Hey! I saw that!", "Thief!"), r);
            Assert.AreEqual(1.85f, Seconds(takes[0]), 0.1f);
            Assert.AreEqual(0.2f, Seconds(takes[1]), 0.1f);
        }

        [Test]
        public void LinesWithoutAPause_AreSplitBetweenTheirWords()
        {
            Recording r = new Recording().Say("Hold on").Say("Stop there");
            var takes = Cut(Script("Hold on!", "Stop there!"), r);
            Assert.AreEqual(0f, takes[0].Cut.Start, 0.02f);
            Assert.That(takes[0].Cut.End, Is.InRange(0.44f, 0.51f), "ends in the gap, before the other line's sound");
            Assert.That(takes[1].Cut.Start, Is.InRange(0.44f, 0.51f), "starts in the gap, after the other line's sound");
        }

        [Test]
        public void SkippedLine_IsNotImported_AndShiftsNothing()
        {
            Recording r = new Recording().Say("Hold on").Silence(0.5f).Say("And stay out");
            var takes = Cut(Script("Hold on!", "Who let you in here?!", "And stay out!"), r);
            Assert.AreEqual("not heard", takes[1].Problem);
            Assert.IsNull(takes[0].Problem);
            Assert.IsNull(takes[2].Problem);
            Assert.AreEqual(0.95f, takes[2].Cut.Start, 0.06f);
        }

        [Test]
        public void SkippedLine_DoesNotTakeAWordItSharesWithItsNeighbour()
        {
            Recording r = new Recording().Say("I warned you").Silence(0.5f).Say("Back again");
            var takes = Cut(Script("I warned you!", "You were told to stay out!", "Back again?"), r);
            Assert.AreEqual("not heard", takes[1].Problem);
            Assert.AreEqual("", takes[0].Review);
            Assert.AreEqual(0.70f, Seconds(takes[0]), 0.1f);
        }

        /// <summary>The real pool script, with one, two or three lines in a row left out by the voice: no other line may lose,
        /// gain or misplace a word.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RealScript_WithLinesSkipped_KeepsEveryOtherLineWhole(int skipped)
        {
            NpcVoiceSO voice = VoiceLineCatalog.AllVoices().First(v => v.CastFor == null);
            string[] all = VoiceLineCatalog.Load().NeededLines(voice).Select(l => l.Text).ToArray();
            const int AROUND = 4; // neighbours are enough, and the whole script each time would be slow
            for (int skip = 0; skip + skipped <= all.Length; skip++)
            {
                int first = Mathf.Max(0, skip - AROUND), last = Mathf.Min(all.Length, skip + skipped + AROUND);
                string[] lines = all[first..last];
                var heard = new List<HeardWord>();
                for (int l = 0; l < lines.Length; l++)
                {
                    if (first + l >= skip && first + l < skip + skipped) continue;
                    foreach (string word in lines[l].Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
                        heard.Add(new HeardWord(word, heard.Count, heard.Count + 0.8f));
                }
                HeardLine[] result = VoiceWordAligner.Align(lines, heard);
                for (int l = 0; l < lines.Length; l++)
                {
                    bool isSkipped = first + l >= skip && first + l < skip + skipped;
                    Assert.AreEqual(!isSkipped, result[l].WasHeard, $"skipping \"{all[skip]}\": \"{lines[l]}\"");
                    if (!isSkipped) Assert.IsTrue(result[l].SaysTheText, $"skipping \"{all[skip]}\": heard \"{result[l].Text}\"");
                }
            }
        }

        [Test]
        public void LinesAlmostTouching_AreSplit_EvenWhenAHeardWordRunsPastItsSound()
        {
            Recording r = new Recording().Say("Hold on").Silence(0.05f).Say("Thief").Silence(1f);
            r.Heard[2] = new HeardWord("Thief", r.Heard[2].start, r.Heard[2].end + 0.4f);
            var takes = Cut(Script("Hold on!", "Thief!"), r);
            Assert.IsNull(takes[1].Problem);
            Assert.AreEqual(0.45f, Seconds(takes[0]), 0.1f);
            Assert.AreEqual(0.2f, Seconds(takes[1]), 0.1f, "no silence at its start");
        }

        [Test]
        public void SpokenLineNobodyRecognised_GluedToItsNeighbour_IsFlagged()
        {
            Recording near = new Recording().Say("Hold on").Silence(0.1f).Say("a b c d", recognised: false).Silence(0.6f).Say("Stop there");
            StringAssert.Contains("without recognised words", Cut(Script("Hold on!", "Thief!", "Stop there!"), near)[0].Review);

            // The recogniser stretched the last word over the sound it missed.
            Recording stretched = new Recording().Say("Hold on").Silence(0.4f).Say("a b c d e f g h", recognised: false).Silence(0.6f).Say("Stop there");
            stretched.Heard[1] = new HeardWord("on", 0.25f, 2.8f);
            StringAssert.Contains("without recognised words", Cut(Script("Hold on!", "Thief!", "Stop there!"), stretched)[0].Review);
        }

        [TestCase(22050)]
        [TestCase(44100)]
        public void LongRecording_DoesNotDrift(int rate)
        {
            var r = new Recording(rate);
            for (int i = 0; i < 200; i++) r.Say("Thief").Silence(1.5f);
            var takes = VoiceRecordingImporter.CutLines(Script(Enumerable.Repeat("Thief!", 200).ToArray()), r.Heard, r.Samples, rate);
            for (int i = 0; i < 200; i++) Assert.AreEqual(r.Heard[i].start, takes[i].Cut.Start, 0.04f, $"line {i}");
        }

        [Test]
        public void ExtraOrWrongWord_IsImported_WithTheHeardTextToReview()
        {
            Recording r = new Recording().Say("And stay well out").Silence(0.5f).Say("Bran says no");
            var takes = Cut(Script("And stay out!", "Brann says no."), r);
            Assert.IsNull(takes[0].Problem);
            StringAssert.Contains("heard \"And stay well out\"", takes[0].Review);
            StringAssert.Contains("heard \"Bran says no\"", takes[1].Review);
        }

        [Test]
        public void MostlyUnrecognisedLine_IsNotImported_AndLeavesItsNeighboursAlone()
        {
            Recording r = new Recording().Say("Hold on").Silence(0.5f).Say("banana window stay purple").Silence(0.5f).Say("Stop there");
            var takes = Cut(Script("Hold on!", "Get away from them!", "Stop there!"), r);
            StringAssert.StartsWith("mostly not recognised", takes[1].Problem);
            Assert.AreEqual(0.45f, Seconds(takes[0]), 0.1f);
            Assert.AreEqual(0.45f, Seconds(takes[2]), 0.1f);
        }

        [Test]
        public void SoundNobodyRecognised_IsLeftOut_AndReported()
        {
            Recording r = new Recording().Say("Hold on").Silence(0.6f).Say("cough", recognised: false).Silence(0.6f).Say("Stop there");
            var unused = new List<Vector2>();
            var takes = Cut(Script("Hold on!", "Stop there!"), r, unused);
            Assert.AreEqual(1, unused.Count);
            Assert.AreEqual(0.45f, Seconds(takes[0]), 0.1f);
            Assert.AreEqual(0.45f, Seconds(takes[1]), 0.1f);
        }

        [Test]
        public void WrongFile_Throws()
        {
            Recording r = new Recording().Say("something else entirely was recorded here today");
            Assert.Throws<InvalidOperationException>(() => Cut(Script("Hold on!", "Thief!", "And stay out!"), r));
            Assert.Throws<InvalidOperationException>(() => Cut(Script("Thief!"), new Recording().Silence(2f)), "nothing heard");
        }

        [Test]
        public void SameWordsInDifferentLines_KeepTheirOrder()
        {
            Recording r = new Recording().Say("Not you").Silence(0.5f).Say("Not you Go on").Silence(0.5f).Say("Go on");
            var takes = Cut(Script("Not you.", "Not you. Go on.", "Go on."), r);
            Assert.IsTrue(takes.All(t => t.Problem == null && t.Review == ""));
            Assert.AreEqual(0.95f, Seconds(takes[1]), 0.1f);
        }

        [Test]
        public void HyphenatedWords_AreNotAReview()
        {
            Recording r = new Recording().Say("This place is off-limits").Silence(0.5f).Say("You can not stay");
            var takes = Cut(Script("This place is off limits.", "You cannot stay."), r);
            Assert.AreEqual("", takes[0].Review);
            Assert.AreEqual("", takes[1].Review);
        }

        [TestCase(BarkDelivery.Shout, -16f)]
        [TestCase(BarkDelivery.Plain, -20f)]
        [TestCase(BarkDelivery.Threat, -22f)]
        [TestCase(BarkDelivery.Whisper, -24f)]
        public void Level_BringsQuietAndLoudTakesToTheSameLoudness(BarkDelivery delivery, float target)
        {
            foreach (float amplitude in new[] { 0.02f, 0.2f, 0.9f })
            {
                var takes = Cut(Script(("Hold on!", delivery)), new Recording().Silence(0.3f).Say("Hold on", amplitude));
                Assert.AreEqual(target, VoiceCutter.Loudness(takes[0].Cut.Samples, RATE), 0.2f, $"amplitude {amplitude}");
                Assert.AreEqual(0f, takes[0].Cut.Shortfall);
            }
        }

        [Test]
        public void Level_StopsAtThePeakLimit_AndAsksForAReview()
        {
            // One loud click over quiet words: raising the words to a shout would clip the click.
            Recording r = new Recording().Silence(0.2f).Say("Hold on right there", 0.05f);
            float[] samples = r.Samples;
            samples[RATE / 4] = 1f;
            var takes = VoiceRecordingImporter.CutLines(Script(("Hold on right there!", BarkDelivery.Shout)), r.Heard, samples, RATE);
            Assert.LessOrEqual(VoiceCutter.ToDecibels(VoiceCutter.Peak(takes[0].Cut.Samples)), -0.99f);
            StringAssert.Contains("quieter", takes[0].Review);
        }

        [Test]
        public void Clip_StartsAndEndsSilent()
        {
            VoiceCut cut = Cut(Script("Hold on!"), new Recording().Say("Hold on"))[0].Cut;
            Assert.AreEqual(0f, cut.Samples[0]);
            Assert.AreEqual(0f, cut.Samples[^1]);
        }

        [Test]
        public void Wav_RoundTrips()
        {
            var samples = new[] { 0f, 0.5f, -0.5f, 1f, -1f };
            float[] read = VoiceRecordingImporter.DecodeWav16(AudioOnsetTrimmer.EncodeWav16(samples, 1, 44100), out int rate);
            Assert.AreEqual(44100, rate);
            Assert.AreEqual(samples.Length, read.Length);
            for (int i = 0; i < samples.Length; i++) Assert.AreEqual(samples[i], read[i], 1e-4f);
        }

        [Test]
        public void RecordingText_HasOneParagraphPerLine_WithItsTag()
        {
            string text = Script(("Thief!", BarkDelivery.Shout), ("Move along.\nNow.", BarkDelivery.Plain),
                ("Back off.", BarkDelivery.Threat), ("Quiet.", BarkDelivery.Whisper)).ToRecordingText();
            Assert.AreEqual("[shouting] Thief!\n\nMove along. Now.\n\n[low, threatening] Back off.\n\n[whispering] Quiet.\n", text);
        }
    }
}
