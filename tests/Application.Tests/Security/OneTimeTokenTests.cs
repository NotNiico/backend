namespace Application.Tests.Security;

using Application.Security;
using Xunit;

public class OneTimeTokenTests
{
    [Fact]
    public void HashIsUppercaseSha256Hex()
    {
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", OneTimeToken.Hash("abc"));
    }

    [Fact]
    public void NewReturnsTheHashOfTheToken()
    {
        var (token, hash) = OneTimeToken.New();

        Assert.Equal(OneTimeToken.Hash(token), hash);
        Assert.Equal(64, hash.Length);
    }

    [Fact]
    public void NewTokensAreDifferent()
    {
        Assert.NotEqual(OneTimeToken.New().Token, OneTimeToken.New().Token);
    }
}
