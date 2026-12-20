using System.IO;
using System.Text;
using GrokNet;
using Xunit;

namespace GrokNetTests
{
    public class PatternCommentTests
    {
        [Fact]
        public void Load_Custom_Patterns_Skips_Comments_And_Whitespace()
        {
            // Arrange
            const string patterns = "#comment\n#\n\n   \n  ZIPCODE [0-9]+  \n";
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(patterns));

            // Act
            var sut = new Grok("%{ZIPCODE:zipcode}", stream);
            GrokResult result = sut.Parse("122001");

            // Assert
            Assert.Equal("zipcode", result[0].Key);
            Assert.Equal("122001", result[0].Value);
        }
    }
}
