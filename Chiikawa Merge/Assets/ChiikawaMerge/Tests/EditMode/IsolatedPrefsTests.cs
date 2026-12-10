using NUnit.Framework;

namespace UsagiGame.Tests
{
    public abstract class IsolatedPrefsTests
    {
        [SetUp]
        public void BeginTestPrefs() => BrowserPrefs.TestValues = new();

        [TearDown]
        public void EndTestPrefs() => BrowserPrefs.TestValues = null;
    }
}
