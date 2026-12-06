using VnPayMvc.Web.Helpers;

namespace VnPayMvc.Tests
{
    public class VnPayLibraryTests
    {
        [Fact]
        public void BuildQueryString_SortsKeys_SkipsEmpty_AndExcludesHash()
        {
            var data = new Dictionary<string, string>
            {
                ["vnp_b"] = "2",
                ["vnp_a"] = "hello world",
                ["vnp_empty"] = "",
                ["vnp_SecureHash"] = "abc",
                ["vnp_SecureHashType"] = "HmacSHA512"
            };

            Assert.Equal("vnp_a=hello+world&vnp_b=2", VnPayLibrary.BuildQueryString(data));
        }

        [Fact]
        public void HmacSha512_MatchesKnownVector()
        {
            // RFC 4231 test case 2: key="Jefe", data="what do ya want for nothing?"
            var hash = VnPayLibrary.HmacSha512("Jefe", "what do ya want for nothing?");
            Assert.StartsWith("164b7a7bfcf819e2e395fbe73b56e0a387bd64222e831fd610270cd7ea250554", hash);
        }

        [Fact]
        public void SecureEquals_IsCaseInsensitive_AndRejectsEmpty()
        {
            Assert.True(VnPayLibrary.SecureEquals("ABCdef", "abcDEF"));
            Assert.False(VnPayLibrary.SecureEquals("abc", "abd"));
            Assert.False(VnPayLibrary.SecureEquals("", ""));
            Assert.False(VnPayLibrary.SecureEquals(null, "abc"));
        }
    }
}
