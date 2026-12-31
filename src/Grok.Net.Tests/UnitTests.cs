using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using GrokNet;
using PCRE;
using Xunit;

namespace GrokNetTests
{
    public class UnitTests
    {
        private static Stream ReadCustomFile() =>
            File.OpenRead($"Resources{Path.DirectorySeparatorChar}grok-custom-patterns");
        private static Stream ReadCustomFileWithInvalidPatterns() =>
            File.OpenRead($"Resources{Path.DirectorySeparatorChar}grok-custom-patterns-invalid");

        [Fact]
        public void Parse_Empty_Logs_Not_Throws()
        {
            // Arrange
            const string grokPattern = "";
            const string logs = "";
            var sut = new Grok(grokPattern);

            // Act
            GrokResult grokResult = sut.Parse(logs);

            // Assert
            Assert.NotNull(grokResult);
            Assert.Empty(grokResult);
        }

        [Fact]
        public void Expected_Elements_Count()
        {
            // Arrange
            const string grokPattern = "%{MONTHDAY:month}-%{MONTHDAY:day}-%{MONTHDAY:year} %{TIME:timestamp};%{WORD:id};%{LOGLEVEL:loglevel};%{WORD:func};%{GREEDYDATA:msg}";
            const string logs = @"06-21-19 21:00:13:589241;15;INFO;main;DECODED: 775233900043 DECODED BY: 18500738 DISTANCE: 1.5165
            06-21-19 21:00:13:589265;156;WARN;main;DECODED: 775233900043 EMPTY DISTANCE: --------";
            var sut = new Grok(grokPattern);

            // Act
            GrokResult grokResult = sut.Parse(logs);

            // Assert
            Assert.NotNull(grokResult);
            Assert.Equal(16, grokResult.Count);
        }

        [Fact]
        public void Parse_MonthDay_Pattern()
        {
            // Arrange
            const string logs = @"06-21-19 21:00:13:589241;15;INFO;main;DECODED: 775233900043 DECODED BY: 18500738 DISTANCE: 1.5165
            06-21-19 21:00:13:589265;156;WARN;main;DECODED: 775233900043 EMPTY DISTANCE: --------";
            const string month = "06";
            const string day = "21";
            const string year = "19";
            var sut = new Grok("%{MONTHDAY:month}-%{MONTHDAY:day}-%{MONTHDAY:year} %{TIME:timestamp};%{WORD:id};%{LOGLEVEL:loglevel};%{WORD:func};%{GREEDYDATA:msg}");

            // Act
            GrokResult grokResult = sut.Parse(logs);

            // Assert
            Assert.Equal("month", grokResult[0].Key);
            Assert.Equal(month, grokResult[0].Value);
            Assert.Equal("day", grokResult[1].Key);
            Assert.Equal(day, grokResult[1].Value);
            Assert.Equal("year", grokResult[2].Key);
            Assert.Equal(year, grokResult[2].Value);
            Assert.Equal("month", grokResult[8].Key);
            Assert.Equal(month, grokResult[8].Value);
            Assert.Equal("day", grokResult[9].Key);
            Assert.Equal(day, grokResult[9].Value);
            Assert.Equal("year", grokResult[10].Key);
            Assert.Equal(year, grokResult[10].Value);
        }

        [Fact]
        public void Parse_Time_Pattern()
        {
            // Arrange
            const string logs = @"06-21-19 21:00:13:589241;15;INFO;main;DECODED: 775233900043 DECODED BY: 18500738 DISTANCE: 1.5165
            06-21-19 21:00:13:589265;156;WARN;main;DECODED: 775233900043 EMPTY DISTANCE: --------";
            var sut = new Grok("%{MONTHDAY:month}-%{MONTHDAY:day}-%{MONTHDAY:year} %{TIME:timestamp};%{WORD:id};%{LOGLEVEL:loglevel};%{WORD:func};%{GREEDYDATA:msg}");

            // Act
            GrokResult grokResult = sut.Parse(logs);

            // Assert
            Assert.Equal("21:00:13:589241", grokResult[3].Value);
            Assert.Equal("21:00:13:589265", grokResult[11].Value);
        }

        [Fact]
        public void Parse_Email_Pattern()
        {
            // Arrange
            const string emailAddress = "Bob.Davis@microsoft.com";
            const string comment = "Free as in Free Beer";
            var sut = new Grok("%{EMAILADDRESS:email}:%{GREEDYDATA:comment}");

            // Act
            GrokResult grokResult = sut.Parse($"{emailAddress}:{comment}");

            // Assert
            Assert.Equal(emailAddress, grokResult[0].Value);
            Assert.Equal(comment, grokResult[1].Value);
            Assert.Equal("email", grokResult[0].Key);
            Assert.Equal("comment", grokResult[1].Key);
        }

        [Fact]
        public void Parse_IPv4_Pattern()
        {
            // Arrange
            const string ipAddress = "172.26.34.32";
            const string comment = "Free as in Free Beer";
            var sut = new Grok("%{IPV4:IP}:%{GREEDYDATA:comment}");

            // Act
            GrokResult grokResult = sut.Parse($"{ipAddress}:{comment}");

            // Assert
            Assert.Equal(ipAddress, grokResult[0].Value);
            Assert.Equal(comment, grokResult[1].Value);
        }

        [Theory]
        [InlineData("2001:0db8:85a3:0000:0000:8a2e:0370:7334")]
        [InlineData("2001:db8:85a3:0:0:8a2e:370:7334")]
        [InlineData("2001:db8:85a3::8a2e:370:7334")]
        [InlineData("::1")] // Loopback
        [InlineData("::")] // Default route
        public void Parse_IPv6_Pattern(string ipAddress)
        {
            // Arrange
            const string comment = "Free as in Free Beer";
            var sut = new Grok("%{IPV6:IP}:%{GREEDYDATA:comment}");

            // Act
            GrokResult grokResult = sut.Parse($"{ipAddress}:{comment}");

            // Assert
            Assert.Equal(ipAddress, grokResult[0].Value);
            Assert.Equal(comment, grokResult[1].Value);
        }

        [Theory]
        [InlineData("www.dev.to")]
        [InlineData("dev.to")]
        public void Parse_Hostname_Pattern(string hostName)
        {
            // Arrange
            const string timestamp = "21:00:13:589241";
            var sut = new Grok("%{HOSTNAME:host}:%{TIME:timestamp}");

            // Act
            GrokResult grokResult = sut.Parse($"{hostName}:{timestamp}");

            // Assert
            Assert.Equal(hostName, grokResult[0].Value);
            Assert.Equal(timestamp, grokResult[1].Value);
        }

        [Theory]
        [InlineData("78-C8-A1-7F-83-69")]
        [InlineData("78:C8:A1:7F:83:69")]
        [InlineData("7308.A32F.47A8")]
        public void Parse_Mac_Pattern(string macAddress)
        {
            // Arrange
            const string timestamp = "21:00:13:589241";
            var sut = new Grok("%{MAC:mac}:%{TIME:timestamp}");

            // Act
            GrokResult grokResult = sut.Parse($"{macAddress}:{timestamp}");

            // Assert
            Assert.Equal(macAddress, grokResult[0].Value);
            Assert.Equal(timestamp, grokResult[1].Value);
        }

        [Theory]
        [InlineData("122001")]
        [InlineData("122 001")]
        [InlineData("235 012")]
        public void Load_Custom_Patterns(string zipcode)
        {
            // Arrange
            const string email = "Bob.Davis@microsoft.com";

            var sut = new Grok("%{ZIPCODE:zipcode}:%{EMAILADDRESS:email}", ReadCustomFile());

            // Act
            GrokResult grokResult = sut.Parse($"{zipcode}:{email}");

            // Assert
            Assert.Equal(zipcode, grokResult[0].Value);
            Assert.Equal(email, grokResult[1].Value);
        }

        [Theory]
        [InlineData("122001")]
        [InlineData("122 001")]
        [InlineData("235 012")]
        public void Load_Custom_Patterns_From_IDictionary(string zipcode)
        {
            // Arrange
            var customPatterns = new Dictionary<string, string>
            {
                { "ZIPCODE", "[1-9]{1}[0-9]{2}\\s{0,1}[0-9]{3}" },
                { "FLOAT", "[+-]?([0-9]*[.,]}?[0-9]+)" }
            };
            const string email = "Bob.Davis@microsoft.com";

            var sut = new Grok("%{ZIPCODE:zipcode}:%{EMAILADDRESS:email}", customPatterns);

            // Act
            GrokResult grokResult = sut.Parse($"{zipcode}:{email}");

            // Assert
            Assert.Equal(zipcode, grokResult[0].Value);
            Assert.Equal(email, grokResult[1].Value);
        }

        [Fact]
        public void Load_Invalid_Custom_Patterns()
        {
            Assert.Throws<FormatException>(() => new Grok("%{WRONGPATTERN1:duration}:%{WRONGPATTERN2:client}", ReadCustomFileWithInvalidPatterns()));
        }

        [Fact]
        public void Parse_Pattern_With_Type_Should_Parse_To_Specified_Type()
        {
            // Arrange
            const int intValue = 28;
            const double floatValue = 3000.5F;
            var dateTime = new DateTime(2010, 10, 10);

            var sut = new Grok("%{INT:int_value:int}:%{DATESTAMP:date_time:datetime}:%{FLOAT:float_value:float}", ReadCustomFile());

            // Act
            GrokResult grokResult = sut.Parse(FormattableString.Invariant($"{intValue}:{dateTime:dd-MM-yyyy HH:mm:ss}:{floatValue}"));

            // Assert
            Assert.Equal("int_value", grokResult[0].Key);
            Assert.Equal(intValue, grokResult[0].Value);
            Assert.IsType<int>(grokResult[0].Value);

            Assert.Equal("date_time", grokResult[1].Key);
            Assert.Equal(dateTime, grokResult[1].Value);
            Assert.IsType<DateTime>(grokResult[1].Value);

            Assert.Equal("float_value", grokResult[2].Key);
            Assert.Equal(floatValue, grokResult[2].Value);
            Assert.IsType<double>(grokResult[2].Value); // Float converts to double actually
        }

        [Fact]
        public void Parse_Duplicate_Typed_Field_Names()
        {
            var sut = new Grok("%{INT:a:int} %{INT:a:int}");

            GrokResult grokResult = sut.Parse("28 42");

            Assert.Equal(2, grokResult.Count);
            Assert.All(grokResult, item => Assert.Equal("a", item.Key));
            Assert.Equal(28, grokResult[0].Value);
            Assert.Equal(42, grokResult[1].Value);
        }

        [Fact]
        public void Parse_Duplicate_Untyped_Field_Names()
        {
            var sut = new Grok("%{INT:a} %{INT:a}");

            GrokResult grokResult = sut.Parse("28 42");

            Assert.Equal(2, grokResult.Count);
            Assert.All(grokResult, item => Assert.Equal("a", item.Key));
            Assert.Equal("28", grokResult[0].Value);
            Assert.Equal("42", grokResult[1].Value);
        }

        [Fact]
        public void Parse_Duplicate_Field_Names_From_Composite_Pattern()
        {
            var sut = new Grok("%{SYSLOGBASE} %{SYSLOGBASE}");

            GrokResult grokResult = sut.Parse(
                "Oct 11 22:14:15 mymachine su: 'su root' failed for lonvick on /dev/pts/8 "
                + "Oct 11 22:14:16 mymachine su: 'su root' failed for lonvick on /dev/pts/8");

            Assert.Equal(2, grokResult.Count(item => item.Key == "timestamp"));
            Assert.Equal(2, grokResult.Count(item => item.Key == "logsource"));
            Assert.Contains(grokResult, item => item.Key == "timestamp" && item.Value.ToString().Contains("Oct 11"));
        }

        [Fact]
        public void Parse_Duplicate_Field_Name_With_Conflicting_Types_Throws()
        {
            var sut = new Grok("%{INT:a:int} %{INT:a:float}");

            Assert.Throws<ArgumentException>(() => sut.Parse("28 42"));
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("da-DK")]
        [InlineData("uk-UA")]
        public void Parse_With_Type_Should_Not_Depend_On_Current_Culture(string culture)
        {
            // Arrange
            CultureInfo currentCulture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            try
            {
                var sut = new Grok("%{INT:int_value:int} %{NUMBER:float_value:float} %{TIMESTAMP_ISO8601:date_time:datetime}");

                // Act
                GrokResult grokResult = sut.Parse("-28 3.14 2021-11-30T02:08:58");

                // Assert
                Assert.Equal(-28, grokResult[0].Value);
                Assert.Equal(3.14, grokResult[1].Value);
                Assert.Equal(new DateTime(2021, 11, 30, 2, 8, 58), grokResult[2].Value);
            }
            finally
            {
                CultureInfo.CurrentCulture = currentCulture;
            }
        }

        [Theory]
        [InlineData("INT", "2147483648", "int")]
        [InlineData("DATESTAMP", "11-31-2021 02:08:58", "datetime")]
        [InlineData("WRONGFLOAT", "notanumber", "float")]
        public void Parse_With_Type_Parse_Exception_Should_Ignore_Type(string regex, string parse, string toType)
        {
            // Arrange
            var sut = new Grok($"%{{{regex}:{nameof(parse)}:{toType}}}", ReadCustomFile());

            // Act
            GrokResult grokResult = sut.Parse($"{parse}");

            // Assert
            Assert.Equal(nameof(parse), grokResult[0].Key);
            Assert.Equal(parse, grokResult[0].Value);
        }

        [Fact]
        public void Exception_When_Parsing_NullGrokPattern()
        {
            // Arrange
            const string grokPattern = null;

            // Act, Assert
            Assert.Throws<ArgumentNullException>(() => new Grok(grokPattern));
        }

        [Theory]
        [InlineData("dGVzdCBzdHJpbmc=")]
        [InlineData("")]
        [InlineData("VGhpcyBpcyBhIHNpbXBsZSBBU0NJSSBCYXNlNjQgZXhhbXBsZSBmb3IgU3RhY2tPdmVyZmxvdy4=")]
        [InlineData("TG9yZW0gSXBzdW0gaXMgc2ltcGx5IGR1bW15IHRleHQgb2YgdGhlIHByaW50aW5nIGFuZCB0eXBlc2V0dGluZyBpbmR1c3RyeS4gTG9yZW0gSXBzdW0gaGFzIGJlZW4gdGhlIGluZHVzdHJ5J3Mgc3RhbmRhcmQgZHVtbXkgdGV4dCBldmVyIHNpbmNlIHRoZSAxNTAwcywgd2hlbiBhbiB1bmtub3duIHByaW50ZXIgdG9vayBhIGdhbGxleSBvZiB0eXBlIGFuZCBzY3JhbWJsZWQgaXQgdG8gbWFrZSBhIHR5cGUgc3BlY2ltZW4gYm9vay4gSXQgaGFzIHN1cnZpdmVkIG5vdCBvbmx5IGZpdmUgY2VudHVyaWVzLCBidXQgYWxzbyB0aGUgbGVhcCBpbnRvIGVsZWN0cm9uaWMgdHlwZXNldHRpbmcsIHJlbWFpbmluZyBlc3NlbnRpYWxseSB1bmNoYW5nZWQuIEl0IHdhcyBwb3B1bGFyaXNlZCBpbiB0aGUgMTk2MHMgd2l0aCB0aGUgcmVsZWFzZSBvZiBMZXRyYXNldCBzaGVldHMgY29udGFpbmluZyBMb3JlbSBJcHN1bSBwYXNzYWdlcywgYW5kIG1vcmUgcmVjZW50bHkgd2l0aCBkZXNrdG9wIHB1Ymxpc2hpbmcgc29mdHdhcmUgbGlrZSBBbGR1cyBQYWdlTWFrZXIgaW5jbHVkaW5nIHZlcnNpb25zIG9mIExvcmVtIElwc3Vt")]
        public void Parse_Base64String_Patterns(string base64String)
        {
            // Arrange
            var sut = new Grok("%{BASE64STR:base64}");

            // Act
            GrokResult grokResult = sut.Parse(base64String);

            // Assert
            Assert.Equal("base64", grokResult[0].Key);
            Assert.IsType<string>(grokResult[0].Value);
            Assert.Equal(base64String, grokResult[0].Value);
            Assert.Single(grokResult);
        }

        [Fact]
        public void Parse_Multiline_String_As_A_Single_Line_With_Regex_Options_Specified()
        {
            // Arrange
            const string timeKeyword = "loggingTime";
            const string messageKeyword = "message";
            const PcreOptions options = PcreOptions.Singleline;

            var multilineGrok = new Grok($"%{{TIMESTAMP_ISO8601:{timeKeyword}}} %{{GREEDYDATA:{messageKeyword}}}", options);

            const string logs = @"2023-02-21 04:15:26.349 Parsing output [221206045974]: [XXXX=9999]Got error: Dimension error at argument [0]
            Node: X
            Token: Y
            Context: Sample text
                Second line
                    (Third one)";

            // Act
            GrokResult multilineResult = multilineGrok.Parse(logs);

            // Assert
            Assert.Equal("2023-02-21 04:15:26.349", multilineResult[0].Value);

            var relevantMultilineObject = multilineResult[1].Value;
            Assert.NotNull(relevantMultilineObject);

            Assert.Contains("(Third one)", (string)relevantMultilineObject);
        }

        [Fact]
        public void Load_Custom_Patterns_From_Stream_And_Parse_With_Regex_Options_Specified()
        {
            // Arrange
            const PcreOptions options = PcreOptions.Singleline;
            const string zipcode = "122001";
            const string email = "Bob.Davis@microsoft.com";

            var sut = new Grok("%{ZIPCODE:zipcode}:%{EMAILADDRESS:email}", ReadCustomFile(), options);

            // Act
            GrokResult grokResult = sut.Parse($"{zipcode}:{email}");

            // Assert
            Assert.Equal(zipcode, grokResult[0].Value);
            Assert.Equal(email, grokResult[1].Value);
        }

        [Fact]
        public void Load_Custom_Patterns_And_Parse_With_Regex_Options_Specified()
        {
            // Arrange
            const PcreOptions options = PcreOptions.Singleline;
            const string zipcode = "122001";
            var customPatterns = new Dictionary<string, string>
            {
                { "ZIPCODE", "[1-9]{1}[0-9]{2}\\s{0,1}[0-9]{3}" },
                { "FLOAT", "[+-]?([0-9]*[.,]}?[0-9]+)" }
            };
            const string email = "Bob.Davis@microsoft.com";

            var sut = new Grok("%{ZIPCODE:zipcode}:%{EMAILADDRESS:email}", customPatterns, options);

            // Act
            GrokResult grokResult = sut.Parse($"{zipcode}:{email}");

            // Assert
            Assert.Equal(zipcode, grokResult[0].Value);
            Assert.Equal(email, grokResult[1].Value);
        }

        [Fact]
        public void GrokResult_To_Dictionary()
        {
            // Arrange
            const string logs = @"Bob.Davis@microsoft.com:Free as in Free Beer
            Davis.Bob@microsoft.com:EMPTY
            DavisBob@microsoft.com:True Man";
            var sut = new Grok(@"%{EMAILADDRESS:email}:%{GREEDYDATA:comment}");

            // Act
            IReadOnlyDictionary<string, IEnumerable<object>> grokResult = sut.Parse(logs).ToDictionary();

            // Assert
            Assert.NotNull(grokResult);
            Assert.Equal(2, grokResult.Count);
            Assert.Equal(3, grokResult["email"].Count());
            Assert.Equal(3, grokResult["comment"].Count());
            Assert.True(grokResult.ContainsKey("email"));
            Assert.True(grokResult.ContainsKey("comment"));
        }

        [Fact]
        public void InvalidPattern_ThrowsException()
        {
            // Arrange
            const string logs = @"06-21-19 21:00:13:589241;15;INFO;main;DECODED: 775233900043 DECODED BY: 18500738 DISTANCE: 1.5165
            06-22-19 22:00:13:589265;156;WARN;main;DECODED: 775233900043 EMPTY DISTANCE: --------";

            var sut = new Grok("%{MONTHDA:month}-%{MONTHDAY:day}-%{MONTHDAY:year} %{TIME:timestamp};%{WORD:id};%{LOGLEVEL:loglevel};%{WORD:func};%{GREEDYDATA:msg}");

            // Act & Assert
            FormatException exception = Assert.Throws<FormatException>(() => sut.Parse(logs));
            Assert.Contains("Invalid Grok pattern: Pattern 'MONTHDA' not found.", exception.Message);
        }

        [Fact]
        public void InvaidPattern_With_Custom_Patterns()
        {
            // Arrange
            const string zipcode = "122001";
            const string email = "Bob.Davis@microsoft.com";

            var sut = new Grok("%{ZIPCOD:zipcode}:%{EMAILADDRESS:email}", ReadCustomFile());

            // Act & Assert
            FormatException exception = Assert.Throws<FormatException>(() => sut.Parse($"{zipcode}:{email}"));
            Assert.Contains("Invalid Grok pattern: Pattern 'ZIPCOD' not found.", exception.Message);
        }

        [Fact]
        public void Missing_Nested_Pattern_Throws_FormatException()
        {
            // Arrange
            var customPatterns = new Dictionary<string, string>
            {
                { "FOO", "%{INTT}" }
            };
            var sut = new Grok("%{FOO:x}", customPatterns);

            // Act & Assert
            FormatException exception = Assert.Throws<FormatException>(() => sut.Parse("abc"));
            Assert.Contains("INTT", exception.Message);
            Assert.Contains("FOO -> INTT", exception.Message);
        }

        [Fact]
        public void Missing_Nested_Named_Pattern_Throws_FormatException()
        {
            // Arrange
            var customPatterns = new Dictionary<string, string>
            {
                { "FOO", "%{INTT:y}" }
            };
            var sut = new Grok("%{FOO:x}", customPatterns);

            // Act & Assert
            FormatException exception = Assert.Throws<FormatException>(() => sut.Parse("abc"));
            Assert.Contains("INTT", exception.Message);
            Assert.Contains("FOO -> INTT", exception.Message);
        }

        [Fact]
        public void Missing_Deeply_Nested_Pattern_Includes_Full_Expansion_Path()
        {
            // Arrange
            var customPatterns = new Dictionary<string, string>
            {
                { "FOO", "%{BAR:b}" },
                { "BAR", "%{INTT}" }
            };
            var sut = new Grok("%{FOO}", customPatterns);

            // Act & Assert
            FormatException exception = Assert.Throws<FormatException>(() => sut.Parse("abc"));
            Assert.Contains("FOO -> BAR -> INTT", exception.Message);
        }

        [Fact]
        public void Missing_Nested_Pattern_After_Valid_Sibling_Reports_Only_Failing_Path()
        {
            // Arrange
            var customPatterns = new Dictionary<string, string>
            {
                { "GOOD", "%{INT}" },
                { "BAD", "%{INTT}" }
            };
            var sut = new Grok("%{GOOD:a} %{BAD:b}", customPatterns);

            // Act & Assert
            FormatException exception = Assert.Throws<FormatException>(() => sut.Parse("123 abc"));
            Assert.Contains("BAD -> INTT", exception.Message);
            Assert.DoesNotContain("GOOD", exception.Message);
        }

        [Fact]
        public void Unused_Custom_Pattern_With_Missing_Reference_Does_Not_Throw()
        {
            // Arrange
            var customPatterns = new Dictionary<string, string>
            {
                { "UNUSED", "%{INTT}" },
                { "USED", "%{INT}" }
            };
            var sut = new Grok("%{USED:num:int}", customPatterns);

            // Act
            GrokResult result = sut.Parse("42");

            // Assert
            Assert.Single(result);
            Assert.Equal("num", result[0].Key);
            Assert.Equal(42, result[0].Value);
        }

        [Fact]
        public void Missing_Nested_Typed_Pattern_Throws_FormatException()
        {
            // Arrange
            var customPatterns = new Dictionary<string, string>
            {
                { "FOO", "%{INTT:y:int}" }
            };
            var sut = new Grok("%{FOO:x}", customPatterns);

            // Act & Assert
            FormatException exception = Assert.Throws<FormatException>(() => sut.Parse("abc"));
            Assert.Contains("INTT", exception.Message);
            Assert.Contains("FOO -> INTT", exception.Message);
        }
    }
}
