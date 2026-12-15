using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingTemplatesTest
{
    private const string BaseUrl = "https://api.paubox.com/v1/email/";
    private const string Id = "0193b6a2-7c1e-7d4a-9f00-000000000001";
    private const string OtherId = "0193b6a2-7c1e-7d4a-9f00-000000000002";

    private Mock<IAPIHelper> _mockApiHelper;
    private MarketingLibrary _marketing;
    private string _url;
    private string _uri;
    private string _auth;
    private string _verb;
    private string _body;

    [SetUp]
    public void Setup()
    {
        _mockApiHelper = new Mock<IAPIHelper>();
        _marketing = new MarketingLibrary("testApiKey", _mockApiHelper.Object);
    }

    private void Respond(string json)
    {
        _mockApiHelper
            .Setup(x => x.CallToAPI(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                                    It.IsAny<string>(), It.IsAny<string>()))
            .Callback<string, string, string, string, string>((url, uri, auth, verb, body) =>
            {
                _url = url;
                _uri = uri;
                _auth = auth;
                _verb = verb;
                _body = body;
            })
            .Returns(json);
    }

    private void AssertCall(string verb, string uri)
    {
        Assert.AreEqual(BaseUrl, _url);
        Assert.AreEqual("Token token=testApiKey", _auth);
        Assert.AreEqual(verb, _verb);
        Assert.AreEqual(uri, _uri);
    }

    private JObject Body()
    {
        return JObject.Parse(_body);
    }

    private void AssertNoCall()
    {
        _mockApiHelper.Verify(
            x => x.CallToAPI(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                             It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    private static string Obj(string type, string id)
    {
        return "{\"object\":\"" + type + "\",\"id\":\"" + id + "\"}";
    }

    private static string Deleted(string type, string id)
    {
        return "{\"object\":\"" + type + "\",\"id\":\"" + id + "\",\"deleted\":true}";
    }

    private static string ListOf(string item, bool hasMore = false)
    {
        return "{\"object\":\"list\",\"has_more\":" + (hasMore ? "true" : "false") + ",\"data\":[" + item + "]}";
    }

    private static string TemplateJson()
    {
        return @"{""object"":""template"",""id"":""" + Id + @""",""name"":""Welcome"",""alias"":""welcome"",""status"":""published"",
            ""has_unpublished_changes"":false,""current_version"":2,""current_version_id"":""" + OtherId + @""",
            ""has_unpublished_versions"":false,""published_at"":""2026-12-15T08:00:00Z"",""created_at"":""2026-12-15T08:00:00Z"",
            ""updated_at"":""2026-12-15T08:00:00Z"",""folder_id"":null,""subject"":""Hi {{first_name}}"",""from"":null,""reply_to"":null,
            ""html"":""<p>Hi</p>"",""text"":null,""preview_text"":null,""editor_json"":null,
            ""variables"":[{""key"":""first_name"",""type"":""string"",""fallback_value"":""there""}]}";
    }

    [Test]
    public void TestListTemplates()
    {
        Respond(ListOf(TemplateJson(), hasMore: true));

        MarketingList<Template> result = _marketing.ListTemplates(new ListTemplatesParams { FolderId = OtherId, Limit = 2 });

        AssertCall("GET", "templates?limit=2&folder_id=" + OtherId);
        Assert.IsTrue(result.HasMore);
        Assert.AreEqual("welcome", result.Data[0].Alias);
    }

    [Test]
    public void TestCreateTemplate()
    {
        Respond(TemplateJson());

        Template result = _marketing.CreateTemplate(new TemplateRequest
        {
            Name = "Welcome",
            Alias = "welcome",
            Html = "<p>Hi</p>",
            Variables = new List<TemplateVariable> { new TemplateVariable { Key = "first_name", Type = "string", FallbackValue = "there" } }
        });

        AssertCall("POST", "templates");
        JObject body = Body();
        Assert.AreEqual("Welcome", (string)body["name"]);
        Assert.AreEqual("first_name", (string)body["variables"][0]["key"]);
        Assert.IsFalse(body.ContainsKey("subject"));
        Assert.AreEqual(2, result.CurrentVersion);
        Assert.AreEqual("there", (string)result.Variables[0].FallbackValue);
    }

    [Test]
    public void TestCreateTemplateRequiresNameAndHtml()
    {
        Assert.Throws<ArgumentException>(() => _marketing.CreateTemplate(new TemplateRequest { Name = "Welcome" }));
        Assert.Throws<ArgumentException>(() => _marketing.CreateTemplate(new TemplateRequest { Html = "<p/>" }));
        AssertNoCall();
    }

    [Test]
    public void TestGetTemplateByAlias()
    {
        Respond(TemplateJson());

        Template result = _marketing.GetTemplate("welcome");

        AssertCall("GET", "templates/welcome");
        Assert.AreEqual(Id, result.Id);
    }

    [Test]
    public void TestUpdateTemplate()
    {
        Respond(TemplateJson());

        _marketing.UpdateTemplate(Id, new TemplateRequest { Subject = "Hello" });

        AssertCall("PATCH", "templates/" + Id);
        Assert.AreEqual(@"{""subject"":""Hello""}", _body);
    }

    [Test]
    public void TestUpdateTemplateRemovesItFromItsFolderAndClearsFields()
    {
        Respond(TemplateJson());

        _marketing.UpdateTemplate(Id, new TemplateRequest
        {
            Alias = null,
            Subject = null,
            From = null,
            ReplyTo = null,
            Text = null,
            PreviewText = null,
            FolderId = null
        });

        Assert.AreEqual(@"{""alias"":null,""subject"":null,""from"":null,""reply_to"":null,""text"":null,""preview_text"":null,""folder_id"":null}", _body);
    }

    [Test]
    public void TestDeleteTemplate()
    {
        Respond(Deleted("template", Id));

        MarketingDeletedResponse result = _marketing.DeleteTemplate("welcome");

        AssertCall("DELETE", "templates/welcome");
        Assert.IsTrue(result.Deleted);
    }

    [Test]
    public void TestPublishTemplate()
    {
        Respond(TemplateJson());

        Template result = _marketing.PublishTemplate("welcome");

        AssertCall("POST", "templates/welcome/publish");
        Assert.AreEqual("published", result.Status);
    }

    [Test]
    public void TestDuplicateTemplate()
    {
        Respond(TemplateJson());

        _marketing.DuplicateTemplate(Id);

        AssertCall("POST", "templates/" + Id + "/duplicate");
    }

    [Test]
    public void TestRenderTemplate()
    {
        Respond(@"{""object"":""rendered_template"",""subject"":""Hi Jane"",""from"":null,""reply_to"":null,""html"":""<p>Hi Jane</p>"",""text"":""Hi Jane""}");

        RenderedEmail result = _marketing.RenderTemplate("welcome", new RenderTemplateRequest
        {
            Variables = new Dictionary<string, object> { ["first_name"] = "Jane" },
            Version = "draft"
        });

        AssertCall("POST", "templates/welcome/render");
        Assert.AreEqual(@"{""variables"":{""first_name"":""Jane""},""version"":""draft""}", _body);
        Assert.AreEqual("Hi Jane", result.Subject);
    }

    [Test]
    public void TestRevertTemplate()
    {
        Respond(TemplateJson());

        _marketing.RevertTemplate("welcome", OtherId);

        AssertCall("POST", "templates/welcome/revert");
        Assert.AreEqual(@"{""version_id"":""" + OtherId + @"""}", _body);
    }

    [Test]
    public void TestRevertTemplateRequiresUuidVersion()
    {
        Assert.Throws<ArgumentException>(() => _marketing.RevertTemplate("welcome", "v2"));
        AssertNoCall();
    }

    [Test]
    public void TestListTemplateVersions()
    {
        Respond(ListOf(@"{""object"":""template_version"",""id"":""" + OtherId + @""",""version"":2,""subject"":""Hi"",""published"":true,""created_at"":""2026-12-15T08:00:00Z""}"));

        MarketingList<TemplateVersion> result = _marketing.ListTemplateVersions("welcome", new MarketingListParams { Limit = 1 });

        AssertCall("GET", "templates/welcome/versions?limit=1");
        Assert.AreEqual(2, result.Data[0].Version);
        Assert.IsTrue(result.Data[0].Published);
    }

    [Test]
    public void TestGetTemplateVersion()
    {
        Respond(@"{""object"":""template_version"",""id"":""" + OtherId + @""",""version"":2,""subject"":""Hi"",""published"":true,
            ""created_at"":""2026-12-15T08:00:00Z"",""html"":""<p>Hi</p>"",""variables"":[]}");

        TemplateVersion result = _marketing.GetTemplateVersion("welcome", OtherId);

        AssertCall("GET", "templates/welcome/versions/" + OtherId);
        Assert.AreEqual("<p>Hi</p>", result.Html);
    }

    [Test]
    public void TestListTemplateFolders()
    {
        Respond(ListOf(@"{""object"":""template_folder"",""id"":""" + Id + @""",""name"":""Onboarding"",""created_at"":""2026-12-15T08:00:00Z"",""updated_at"":""2026-12-15T08:00:00Z""}"));

        MarketingList<TemplateFolder> result = _marketing.ListTemplateFolders();

        AssertCall("GET", "template-folders");
        Assert.AreEqual("Onboarding", result.Data[0].Name);
    }

    [Test]
    public void TestCreateTemplateFolder()
    {
        Respond(@"{""object"":""template_folder"",""id"":""" + Id + @""",""name"":""Onboarding""}");

        TemplateFolder result = _marketing.CreateTemplateFolder("Onboarding");

        AssertCall("POST", "template-folders");
        Assert.AreEqual(@"{""name"":""Onboarding""}", _body);
        Assert.AreEqual(Id, result.Id);
    }

    [Test]
    public void TestGetTemplateFolder()
    {
        Respond(@"{""object"":""template_folder"",""id"":""" + Id + @""",""name"":""Onboarding""}");

        _marketing.GetTemplateFolder(Id);

        AssertCall("GET", "template-folders/" + Id);
    }

    [Test]
    public void TestUpdateTemplateFolder()
    {
        Respond(@"{""object"":""template_folder"",""id"":""" + Id + @""",""name"":""Renamed""}");

        TemplateFolder result = _marketing.UpdateTemplateFolder(Id, "Renamed");

        AssertCall("PATCH", "template-folders/" + Id);
        Assert.AreEqual(@"{""name"":""Renamed""}", _body);
        Assert.AreEqual("Renamed", result.Name);
    }

    [Test]
    public void TestDeleteTemplateFolder()
    {
        Respond(Deleted("template_folder", Id));

        MarketingDeletedResponse result = _marketing.DeleteTemplateFolder(Id);

        AssertCall("DELETE", "template-folders/" + Id);
        Assert.IsTrue(result.Deleted);
    }

    [Test]
    public void TestTemplateFolderNameIsRequired()
    {
        Assert.Throws<ArgumentException>(() => _marketing.CreateTemplateFolder(""));
        Assert.Throws<ArgumentException>(() => _marketing.UpdateTemplateFolder("folder", "Renamed"));
        AssertNoCall();
    }
}
