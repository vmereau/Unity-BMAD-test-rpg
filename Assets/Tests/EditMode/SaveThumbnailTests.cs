using System;
using Game.Core;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    public class SaveThumbnailTests
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("not base64 at all!")]
        public void Decode_MissingOrInvalidBase64_ReturnsNull(string base64)
        {
            Assert.IsNull(SaveThumbnail.Decode(base64));
        }

        [Test]
        public void Decode_Base64ThatIsNotAnImage_ReturnsNull()
        {
            Assert.IsNull(SaveThumbnail.Decode(Convert.ToBase64String(new byte[] { 1, 2, 3, 4, 5 })));
        }

        [Test]
        public void Decode_Jpeg_ReturnsItsSize()
        {
            var source = new Texture2D(SaveThumbnail.WIDTH, SaveThumbnail.HEIGHT, TextureFormat.RGB24, false);
            Texture2D decoded = null;
            try
            {
                string base64 = Convert.ToBase64String(source.EncodeToJPG(75));
                decoded = SaveThumbnail.Decode(base64);
                Assert.IsNotNull(decoded);
                Assert.AreEqual(SaveThumbnail.WIDTH, decoded.width);
                Assert.AreEqual(SaveThumbnail.HEIGHT, decoded.height);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                SaveThumbnail.DestroyTexture(decoded);
            }
        }

        [Test]
        public void Decode_TooLong_ReturnsNullWithoutDecoding()
        {
            Assert.IsNull(SaveThumbnail.Decode(new string('A', SaveThumbnail.MAX_BASE64_LENGTH + 4)));
        }

        [Test]
        public void Decode_ImageLargerThanASavePicture_ReturnsNull()
        {
            var source = new Texture2D(SaveThumbnail.WIDTH * 4, SaveThumbnail.HEIGHT * 4, TextureFormat.RGB24, false);
            try { Assert.IsNull(SaveThumbnail.Decode(Convert.ToBase64String(source.EncodeToJPG(10)))); }
            finally { UnityEngine.Object.DestroyImmediate(source); }
        }

        [Test]
        public void Capture_NoCamera_ReturnsNull()
        {
            Assert.IsNull(SaveThumbnail.Capture(null));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void ConfirmCard_EnterNeverConfirmsAPermanentLoss(bool permanent, bool enterConfirms)
        {
            Assert.AreEqual(enterConfirms, ConfirmDialogUI.EnterConfirms(permanent));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ConfirmCardPrefab_NoKeyCaps_EnterFollowsPermanent(bool permanent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/ConfirmDialog.prefab");
            Assert.IsNotNull(prefab, "ConfirmDialog prefab");
            var root = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var card = root.GetComponent<ConfirmDialogUI>();
                bool confirmed = false;
                card.Show("Delete Slot 1? It cannot be undone.", "Delete", () => confirmed = true, null, permanent);

                // Playtest 2026-12-14 note 10-2: the buttons carry their word only.
                Assert.IsNotNull(root.transform.Find("Card/Buttons/YesButton"), "YesButton");
                Assert.IsNotNull(root.transform.Find("Card/Buttons/NoButton"), "NoButton");
                Assert.IsNull(root.transform.Find("Card/Buttons/YesButton/Key"), "no Enter key cap on the verb button");
                Assert.IsNull(root.transform.Find("Card/Buttons/NoButton/Key"), "no Esc key cap on Cancel");

                // Press Enter: the card's own UI.Submit handler.
                var submit = typeof(ConfirmDialogUI).GetMethod("HandleSubmit",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.IsNotNull(submit, "HandleSubmit");
                submit.Invoke(card, new[] { Activator.CreateInstance(submit.GetParameters()[0].ParameterType) });

                Assert.AreEqual(!permanent, confirmed, "Enter confirms only a non-permanent card");
                Assert.AreEqual(permanent, card.IsOpen, "a permanent card stays open after Enter");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
