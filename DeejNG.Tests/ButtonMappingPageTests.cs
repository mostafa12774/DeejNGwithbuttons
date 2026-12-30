using DeejNG.Classes;
using DeejNG.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DeejNG.Tests;

[TestClass]
public class ButtonMappingPageTests
{
    [TestMethod]
    public void RestoreMisassignedSecondPageMappings_MovesOnlyDuplicateDefaultPageTwoEntries()
    {
        var settings = new AppSettings
        {
            ButtonMappings =
            [
                new ButtonMapping { ButtonIndex = 0, PageIndex = 0, Action = ButtonAction.MediaPlayPause, FriendlyName = "pause" },
                new ButtonMapping { ButtonIndex = 1, PageIndex = 0, Action = ButtonAction.MediaNext, FriendlyName = "next" },
                new ButtonMapping { ButtonIndex = 0, PageIndex = 0, Action = ButtonAction.MuteChannel, FriendlyName = "Button 1 Page 2" },
                new ButtonMapping { ButtonIndex = 1, PageIndex = 0, Action = ButtonAction.SendKey, FriendlyName = "Button 2 Page 2" },
                new ButtonMapping { ButtonIndex = 2, PageIndex = 0, Action = ButtonAction.SendKey, FriendlyName = "discord mute" }
            ]
        };

        bool restored = settings.RestoreMisassignedSecondPageButtonMappings();

        Assert.IsTrue(restored);
        Assert.AreEqual(1, settings.ButtonMappings[2].PageIndex);
        Assert.AreEqual(1, settings.ButtonMappings[3].PageIndex);
        Assert.AreEqual(0, settings.ButtonMappings[4].PageIndex);
    }

    [TestMethod]
    public void Clone_PreservesButtonMappingsAndPages()
    {
        var profile = new Profile
        {
            Settings = new AppSettings
            {
                NumberOfButtons = 5,
                ButtonMappings =
                [
                    new ButtonMapping
                    {
                        ButtonIndex = 0,
                        PageIndex = 1,
                        Action = ButtonAction.SendKey,
                        CustomParameter = "F13",
                        FriendlyName = "Second page"
                    }
                ]
            }
        };

        var clonedSettings = profile.Clone().Settings;

        Assert.AreEqual(5, clonedSettings.NumberOfButtons);
        Assert.AreEqual(1, clonedSettings.ButtonMappings.Count);
        Assert.AreEqual(1, clonedSettings.ButtonMappings[0].PageIndex);
        Assert.AreEqual("F13", clonedSettings.ButtonMappings[0].CustomParameter);
        Assert.AreNotSame(profile.Settings.ButtonMappings[0], clonedSettings.ButtonMappings[0]);
    }
}
