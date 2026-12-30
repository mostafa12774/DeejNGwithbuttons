using DeejNG.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Windows.Input;

namespace DeejNG.Tests;

[TestClass]
public class ButtonActionHandlerTests
{
    [TestMethod]
    public void TryGetKeyboardInputData_MapsFunctionKeysWithScanCode()
    {
        bool success = ButtonActionHandler.TryGetKeyboardInputData("F1", out int virtualKey, out ushort scanCode, out uint flags, out bool isExtended);

        Assert.IsTrue(success);
        Assert.AreEqual(KeyInterop.VirtualKeyFromKey(Key.F1), virtualKey);
        Assert.AreNotEqual((ushort)0, scanCode);
        Assert.IsTrue((flags & 0x0008) != 0);
        Assert.IsFalse(isExtended);
    }
}
