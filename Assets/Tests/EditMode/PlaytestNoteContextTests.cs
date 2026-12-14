using Game.DevTools;
using Game.UI;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class PlaytestNoteContextTests
    {
        [Test]
        public void MenuTabName_TabOpen_IsTabName()
        {
            Assert.AreEqual("Inventory", PlaytestNoteContext.MenuTabName(false, ScreenTab.Inventory));
            Assert.AreEqual("QuestLog", PlaytestNoteContext.MenuTabName(false, ScreenTab.QuestLog));
            Assert.AreEqual("Map", PlaytestNoteContext.MenuTabName(false, ScreenTab.Map));
        }

        [Test]
        public void MenuTabName_EscMenuOpen_IsGameMenu()
        {
            Assert.AreEqual("GameMenu", PlaytestNoteContext.MenuTabName(true, null));
        }

        [Test]
        public void MenuTabName_EscMenuAndTab_GameMenuWins()
        {
            Assert.AreEqual("GameMenu", PlaytestNoteContext.MenuTabName(true, ScreenTab.Skills));
        }

        [Test]
        public void MenuTabName_NothingOpen_IsEmpty()
        {
            Assert.AreEqual("", PlaytestNoteContext.MenuTabName(false, null));
        }
    }
}
