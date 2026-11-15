using PowerScheduler.Application.Features.Chat.Dtos;
using PowerScheduler.Application.Features.Chat.Services;
using PowerScheduler.Application.Features.Chat.Validators;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class ChatTests
{
    [Fact]
    public void Anonymous_GetsOnlyPublicReadTools()
    {
        var tools = ChatToolCatalog.NamesFor(null);

        tools.ShouldBe(ChatToolCatalog.PublicRead);
        tools.ShouldNotContain(name => ChatToolCatalog.IsWrite(name));
        tools.ShouldNotContain(name => ChatToolCatalog.ModeratorRead.Contains(name));
    }

    [Fact]
    public void Moderator_GetsEverythingExceptAdminChanges()
    {
        var tools = ChatToolCatalog.NamesFor(UserRole.Moderator);

        tools.ShouldBeSubsetOf([.. ChatToolCatalog.PublicRead, .. ChatToolCatalog.ModeratorRead, .. ChatToolCatalog.ModeratorWrite]);
        tools.ShouldContain("update_generation_settings");
        tools.ShouldContain("set_factor_weight");
        tools.ShouldContain("select_algorithm");
        tools.ShouldNotContain(name => ChatToolCatalog.AdminWrite.Contains(name));
    }

    [Fact]
    public void Admin_GetsAllTools()
    {
        var tools = ChatToolCatalog.NamesFor(UserRole.Admin);

        tools.Count.ShouldBe(
            ChatToolCatalog.PublicRead.Count + ChatToolCatalog.ModeratorRead.Count
            + ChatToolCatalog.ModeratorWrite.Count + ChatToolCatalog.AdminRead.Count + ChatToolCatalog.AdminWrite.Count);
    }

    [Fact]
    public void WritingPlugins_IsForAdminsOnly_AndCreatingOneNeedsConfirmation()
    {
        foreach (var name in new[] { "get_plugin_authoring_guide", "check_plugin_code", "create_plugin" })
        {
            ChatToolCatalog.NamesFor(UserRole.Admin).ShouldContain(name);
            ChatToolCatalog.NamesFor(UserRole.Moderator).ShouldNotContain(name);
            ChatToolCatalog.NamesFor(null).ShouldNotContain(name);
        }

        ChatToolCatalog.IsWrite("create_plugin").ShouldBeTrue();
        ChatToolCatalog.IsWrite("check_plugin_code").ShouldBeFalse();
        ChatToolCatalog.IsWrite("get_plugin_authoring_guide").ShouldBeFalse();
    }

    [Fact]
    public void NoRoleCanChangeTheAiConnectionOrTheUsersThroughTheChat()
    {
        var all = ChatToolCatalog.NamesFor(UserRole.Admin);

        all.ShouldNotContain(name => name.Contains("ai_", StringComparison.Ordinal) || name.Contains("user", StringComparison.Ordinal)
            || name.Contains("key", StringComparison.Ordinal) || name.Contains("password", StringComparison.Ordinal));
    }

    [Fact]
    public void ToolNamesAreUniqueAndKebabFree()
    {
        var all = ChatToolCatalog.NamesFor(UserRole.Admin);

        all.Distinct().Count().ShouldBe(all.Count);
        all.ShouldAllBe(name => name.All(ch => char.IsAsciiLetterLower(ch) || ch == '_'));
    }

    [Theory]
    [InlineData("{\"text\":\"Hel", "Hel")]
    [InlineData("{ \"text\" : \"Hello\", \"followUps\":[]}", "Hello")]
    [InlineData("{\"text\":\"a\\nb\\\"c\\\"\"", "a\nb\"c\"")]
    [InlineData("{\"text\":\"Привіт \\u04", "Привіт ")]
    [InlineData("{\"text\":\"cut\\", "cut")]
    [InlineData("{\"text\":\"\"", "")]
    public void PartialJsonText_ReadsTheTextWhileItIsStillArriving(string json, string expected)
    {
        PartialJsonText.Extract(json).ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("{\"followUps\":[\"a\"],")]
    [InlineData("{\"text\"")]
    [InlineData("{\"text\":")]
    public void PartialJsonText_ReturnsNullBeforeTheTextStarts(string json)
    {
        PartialJsonText.Extract(json).ShouldBeNull();
    }

    private static ChatRequest Request(string language, params ChatMessageRequest[] messages) =>
        new() { Language = language, Messages = messages };

    private static ChatMessageRequest User(string text) => new() { Role = ChatMessageRequest.UserRole, Text = text };

    [Fact]
    public void Validator_AcceptsAConversationEndingWithTheUser()
    {
        var request = Request(
            "uk",
            User("hi"),
            new ChatMessageRequest { Role = ChatMessageRequest.AssistantRole, Text = "hello" },
            User("where is there no power?"));

        new ChatRequestValidator().Validate(request).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validator_RejectsBadLanguageEmptyAndOverlongConversations()
    {
        var validator = new ChatRequestValidator();

        validator.Validate(Request("de", User("hi"))).IsValid.ShouldBeFalse();
        validator.Validate(Request("uk")).IsValid.ShouldBeFalse();
        validator.Validate(Request("uk", Enumerable.Range(0, ChatRequest.MaxMessages + 1).Select(i => User($"m{i}")).ToArray()))
            .IsValid.ShouldBeFalse();
        validator.Validate(Request("uk", User(new string('x', ChatRequestValidator.TextMaxLength + 1)))).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Validator_RequiresTheLastMessageToBeFromTheUser()
    {
        var request = Request(
            "en",
            User("hi"),
            new ChatMessageRequest { Role = ChatMessageRequest.AssistantRole, Text = "hello" });

        new ChatRequestValidator().Validate(request).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Validator_RejectsUnknownRoles()
    {
        new ChatRequestValidator().Validate(Request("en", new ChatMessageRequest { Role = "system", Text = "x" }))
            .IsValid.ShouldBeFalse();
    }
}
