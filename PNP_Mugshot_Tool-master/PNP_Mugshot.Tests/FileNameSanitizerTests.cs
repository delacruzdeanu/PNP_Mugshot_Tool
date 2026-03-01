using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PNP_Mugshot.Utils;

namespace PNP_Mugshot.Tests
{
    [TestClass]
    public class FileNameSanitizerTests
    {
        [TestMethod]
        public void Sanitize_NormalName_Unchanged()
        {
            Assert.AreEqual("John Doe", FileNameSanitizer.Sanitize("John Doe"));
        }

        [TestMethod]
        public void Sanitize_StripsInvalidChars()
        {
            string result = FileNameSanitizer.Sanitize("John<>Doe");
            Assert.IsFalse(result.Contains("<"));
            Assert.IsFalse(result.Contains(">"));
        }

        [TestMethod]
        public void Sanitize_PreventsPathTraversal()
        {
            string result = FileNameSanitizer.Sanitize("..\\..\\etc\\passwd");
            Assert.IsFalse(result.Contains(".."));
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void Sanitize_EmptyString_Throws()
        {
            FileNameSanitizer.Sanitize("");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void Sanitize_WhitespaceOnly_Throws()
        {
            FileNameSanitizer.Sanitize("   ");
        }

        [TestMethod]
        public void IsValid_ReturnsTrueForValidNames()
        {
            Assert.IsTrue(FileNameSanitizer.IsValid("Juan Dela Cruz"));
            Assert.IsTrue(FileNameSanitizer.IsValid("Suspect-001"));
        }

        [TestMethod]
        public void IsValid_ReturnsFalseForEmpty()
        {
            Assert.IsFalse(FileNameSanitizer.IsValid(""));
            Assert.IsFalse(FileNameSanitizer.IsValid(null));
            Assert.IsFalse(FileNameSanitizer.IsValid("   "));
        }

        [TestMethod]
        public void Sanitize_TrimsLeadingTrailingDots()
        {
            string result = FileNameSanitizer.Sanitize("...test...");
            Assert.IsFalse(result.StartsWith("."));
            Assert.IsFalse(result.EndsWith("."));
        }
    }
}
