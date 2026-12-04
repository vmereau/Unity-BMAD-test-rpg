using Game.Audio;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for AudioOnsetMath (lead-in trim of generated sound effects).</summary>
    public class AudioOnsetMathTests
    {
        private const int RATE = 1000; // 1 sample per ms: window 5, pre-roll 10, fade-in 5
        private const int PRE_ROLL = 10;

        // Mono buffer of `ms` samples at `level` between [from, to) ms.
        private static float[] Buffer(int ms) => new float[ms];

        private static void Fill(float[] b, int from, int to, float level)
        {
            for (int i = from; i < to; i++) b[i] = (i % 2 == 0) ? level : -level;
        }

        [Test]
        public void BlipThenGap_StartsAtEventMinusPreRoll()
        {
            float[] b = Buffer(700);
            Fill(b, 40, 80, 0.1f);    // blip, 12.5 % of peak
            Fill(b, 450, 550, 0.8f);  // event
            Assert.AreEqual(450 - PRE_ROLL, AudioOnsetMath.FindTrimStartFrame(b, 1, RATE));
        }

        [Test]
        public void BlipAtTwentyPercent_IsStillSkipped()
        {
            float[] b = Buffer(700);
            Fill(b, 40, 200, 0.10f);  // 19 % of peak (SwingHeavy_1)
            Fill(b, 640, 700, 0.53f);
            Assert.AreEqual(640 - PRE_ROLL, AudioOnsetMath.FindTrimStartFrame(b, 1, RATE));
        }

        [Test]
        public void SoftBuildUp_KeepsTheRise()
        {
            float[] b = Buffer(900);
            Fill(b, 40, 80, 0.05f);   // blip
            Fill(b, 600, 640, 0.05f); // rise starts above the 3 % floor (0.016)
            Fill(b, 640, 680, 0.08f);
            Fill(b, 680, 720, 0.16f); // first window ≥ 25 % of peak (0.13)
            Fill(b, 720, 800, 0.52f);
            Assert.AreEqual(600 - PRE_ROLL, AudioOnsetMath.FindTrimStartFrame(b, 1, RATE));
        }

        [Test]
        public void AlreadyTight_TrimsNoMoreThanItsLeadIn()
        {
            float[] b = Buffer(500);
            Fill(b, 60, 400, 0.8f);
            int start = AudioOnsetMath.FindTrimStartFrame(b, 1, RATE);
            Assert.AreEqual(60 - PRE_ROLL, start);
        }

        [Test]
        public void EventAtZero_ReturnsZero()
        {
            float[] b = Buffer(300);
            Fill(b, 0, 300, 0.5f);
            Assert.AreEqual(0, AudioOnsetMath.FindTrimStartFrame(b, 1, RATE));
        }

        [Test]
        public void SilentClip_ReturnsZero()
        {
            float[] b = Buffer(500);
            Fill(b, 100, 200, 0.005f);
            Assert.AreEqual(0, AudioOnsetMath.FindTrimStartFrame(b, 1, RATE));
        }

        [Test]
        public void InvalidInput_ReturnsZero()
        {
            Assert.AreEqual(0, AudioOnsetMath.FindTrimStartFrame(null, 1, RATE));
            Assert.AreEqual(0, AudioOnsetMath.FindTrimStartFrame(new float[10], 0, RATE));
            Assert.AreEqual(0, AudioOnsetMath.FindTrimStartFrame(new float[0], 1, RATE));
        }

        [Test]
        public void Stereo_ReturnsFrameNotSampleIndex()
        {
            float[] b = new float[700 * 2];
            for (int f = 450; f < 550; f++) { b[f * 2] = 0.8f; b[f * 2 + 1] = -0.8f; }
            Assert.AreEqual(450 - PRE_ROLL, AudioOnsetMath.FindTrimStartFrame(b, 2, RATE));
        }

        [Test]
        public void LongQuietBuildUp_IsKept()
        {
            float[] b = Buffer(1000);
            Fill(b, 100, 530, 0.03f); // scrape above the 3 % floor (0.0063), 430 ms before the ring (SFX_Draw)
            Fill(b, 530, 700, 0.21f);
            Assert.AreEqual(100 - PRE_ROLL, AudioOnsetMath.FindTrimStartFrame(b, 1, RATE));
        }

        [Test]
        public void EncodeWav16_WritesPcmHeaderAndClampedSamples()
        {
            byte[] wav = Game.Editor.Audio.AudioOnsetTrimmer.EncodeWav16(new[] { 0f, 1f, -2f }, 1, 48000);
            Assert.AreEqual(44 + 6, wav.Length);
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
            Assert.AreEqual(36 + 6, System.BitConverter.ToInt32(wav, 4));
            Assert.AreEqual("WAVEfmt ", System.Text.Encoding.ASCII.GetString(wav, 8, 8));
            Assert.AreEqual(1, System.BitConverter.ToInt16(wav, 20));       // PCM
            Assert.AreEqual(1, System.BitConverter.ToInt16(wav, 22));       // channels
            Assert.AreEqual(48000, System.BitConverter.ToInt32(wav, 24));   // sample rate
            Assert.AreEqual(96000, System.BitConverter.ToInt32(wav, 28));   // byte rate
            Assert.AreEqual(16, System.BitConverter.ToInt16(wav, 34));      // bits
            Assert.AreEqual("data", System.Text.Encoding.ASCII.GetString(wav, 36, 4));
            Assert.AreEqual(6, System.BitConverter.ToInt32(wav, 40));
            Assert.AreEqual(0, System.BitConverter.ToInt16(wav, 44));
            Assert.AreEqual(short.MaxValue, System.BitConverter.ToInt16(wav, 46));
            Assert.AreEqual(-short.MaxValue, System.BitConverter.ToInt16(wav, 48)); // -2 clamped to -1
        }

        [Test]
        public void FadeIn_RampsFirstFramesOnly()
        {
            float[] b = new float[20];
            for (int i = 0; i < b.Length; i++) b[i] = 1f;
            AudioOnsetMath.ApplyFadeIn(b, 1, RATE);
            Assert.AreEqual(0f, b[0], 1e-6f);
            Assert.AreEqual(0.4f, b[2], 1e-6f);
            Assert.AreEqual(1f, b[5], 1e-6f);
            Assert.AreEqual(1f, b[19], 1e-6f);
        }
    }
}
