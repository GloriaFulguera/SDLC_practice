using VeterinaryClinic.Infrastructure.Auth;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="BcryptPasswordHasher"/>.
/// Work factor is set to 4 (minimum) to keep tests fast.
/// </summary>
[Trait("Category", "Unit")]
public class BcryptPasswordHasherTests
{
    // Use work factor 4 (minimum) to keep tests fast while still exercising the real algorithm.
    private readonly BcryptPasswordHasher _sut = new(workFactor: 4);

    // ── Hash ──────────────────────────────────────────────────────────────────

    [Fact]
    public void Hash_PlainTextPassword_ReturnsNonEmptyHash()
    {
        var hash = _sut.Hash("correct-horse-battery-staple");
        Assert.False(string.IsNullOrWhiteSpace(hash));
    }

    [Fact]
    public void Hash_PlainTextPassword_HashDiffersFromOriginalPassword()
    {
        const string password = "my-secure-password";
        var hash = _sut.Hash(password);
        Assert.NotEqual(password, hash);
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashes()
    {
        // BCrypt uses a random salt; two hashes of the same input must differ.
        const string password = "same-password";
        var hash1 = _sut.Hash(password);
        var hash2 = _sut.Hash(password);
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Hash_EmptyPassword_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _sut.Hash(string.Empty));
    }

    [Fact]
    public void Hash_WhitespacePassword_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _sut.Hash("   "));
    }

    // ── Verify ────────────────────────────────────────────────────────────────

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        const string password = "correct-horse-battery-staple";
        var hash = _sut.Hash(password);
        Assert.True(_sut.Verify(password, hash));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = _sut.Hash("correct-password");
        Assert.False(_sut.Verify("wrong-password", hash));
    }

    [Fact]
    public void Verify_EmptyPlainText_ThrowsArgumentException()
    {
        var hash = _sut.Hash("some-password");
        Assert.Throws<ArgumentException>(() => _sut.Verify(string.Empty, hash));
    }

    [Fact]
    public void Verify_EmptyHash_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _sut.Verify("some-password", string.Empty));
    }

    // ── Constructor guard ─────────────────────────────────────────────────────

    [Theory]
    [InlineData(3)]   // below minimum
    [InlineData(32)]  // above maximum
    public void Constructor_InvalidWorkFactor_ThrowsArgumentOutOfRangeException(int invalidFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BcryptPasswordHasher(invalidFactor));
    }
}
