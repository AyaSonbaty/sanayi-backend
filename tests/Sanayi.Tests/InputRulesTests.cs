using Sanayi.Application.Common;
using Sanayi.Application.Files;
using Sanayi.Application.Security;
using Xunit;

namespace Sanayi.Tests;

/// <summary>Input rules from section 3 of the spec: passwords, phone numbers and uploaded files.</summary>
public class InputRulesTests
{
    [Theory]
    [InlineData("abcd1234", true)]
    [InlineData("Passw0rdOk", true)]
    [InlineData("abc123", false)]        // too short
    [InlineData("abcdefgh", false)]      // no digit
    [InlineData("12345678", false)]      // no letter
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Password_needs_8_characters_a_letter_and_a_digit(string? password, bool valid)
    {
        Assert.Equal(valid, PasswordPolicy.IsValid(password));
    }

    [Theory]
    [InlineData("01012345678", "+201012345678")]
    [InlineData("+201012345678", "+201012345678")]
    [InlineData("201012345678", "+201012345678")]
    [InlineData("00201012345678", "+201012345678")]
    [InlineData("010 1234-5678", "+201012345678")]
    [InlineData("٠١٠١٢٣٤٥٦٧٨", "+201012345678")]   // Arabic-Indic digits
    [InlineData("01112345678", "+201112345678")]
    [InlineData("01212345678", "+201212345678")]
    [InlineData("01512345678", "+201512345678")]
    public void Egyptian_mobile_numbers_are_normalised(string input, string expected)
    {
        Assert.True(PhoneNumber.TryNormalize(input, out var normalized));
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData("0101234")]              // too short
    [InlineData("01312345678")]          // 013 is not a mobile prefix
    [InlineData("0101234567890")]        // too long
    [InlineData("0123456789")]           // 10 digits
    [InlineData("abc")]
    [InlineData("")]
    [InlineData(null)]
    public void Anything_else_is_not_a_phone_number(string? input)
    {
        Assert.False(PhoneNumber.TryNormalize(input, out var normalized));
        Assert.Equal(string.Empty, normalized);
    }

    [Fact]
    public void Uploads_are_recognised_by_their_first_bytes()
    {
        var jpeg = FileInspector.Detect(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00 });
        var png = FileInspector.Detect(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 });
        var pdf = FileInspector.Detect("%PDF-1.7 ..."u8.ToArray());

        Assert.Equal("image/jpeg", jpeg?.ContentType);
        Assert.True(jpeg?.IsImage);
        Assert.Equal("image/png", png?.ContentType);
        Assert.Equal("application/pdf", pdf?.ContentType);
        Assert.False(pdf?.IsImage);
    }

    [Fact]
    public void A_file_with_a_fake_extension_is_refused()
    {
        // The name the client sends is never trusted: a Windows executable ("MZ") renamed to .jpg is not an image.
        Assert.Null(FileInspector.Detect(new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03 }));
        Assert.Null(FileInspector.Detect("just some text"u8.ToArray()));
        Assert.Null(FileInspector.Detect(Array.Empty<byte>()));
        Assert.Null(FileInspector.Detect(new byte[] { 0xFF, 0xD8 }));   // truncated JPEG signature
    }

    [Fact]
    public void The_upload_limit_is_5_megabytes()
    {
        Assert.Equal(5 * 1024 * 1024, FileInspector.MaxBytes);
    }
}
