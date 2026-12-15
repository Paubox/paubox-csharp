using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingExportsAuditSettingsTest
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

    private static string ExportJson(string status)
    {
        return @"{""object"":""export"",""id"":""" + Id + @""",""type"":""contacts"",""layout"":""standard"",""status"":""" + status + @""",
            ""segment_id"":""" + OtherId + @""",""rows"":120,""download_url"":""https://downloads.example.com/x.csv"",
            ""expires_at"":""2026-12-15T08:15:00Z"",""failure_reason"":null,""created_at"":""2026-12-15T08:00:00Z"",""completed_at"":null}";
    }

    private static string SettingsJson()
    {
        return @"{""object"":""settings"",""business"":{""company_name"":""Acme"",""physical_address"":""1 Main St""},
            ""sending"":{""default_from"":""news@example.com"",""default_reply_to"":null},
            ""unsubscribe_page"":{""logo_url"":""https://cdn.example.com/logo.png"",""primary_color"":""#112233"",""text_color"":null,
            ""background_color"":null,""title"":null,""description"":null},
            ""auto_pause"":{""enabled"":true,""bounce_rate"":5.0,""complaint_rate"":0.1},""updated_at"":""2026-12-15T08:00:00Z""}";
    }

    [Test]
    public void TestListExports()
    {
        Respond(ListOf(ExportJson("completed")));

        MarketingList<Export> result = _marketing.ListExports(new MarketingListParams { Limit = 10 });

        AssertCall("GET", "exports?limit=10");
        Assert.AreEqual(120, result.Data[0].Rows);
    }

    [Test]
    public void TestCreateExport()
    {
        Respond(ExportJson("queued"));

        Export result = _marketing.CreateExport(new CreateExportRequest { Type = "contacts", SegmentId = OtherId });

        AssertCall("POST", "exports");
        Assert.AreEqual(@"{""type"":""contacts"",""segment_id"":""" + OtherId + @"""}", _body);
        Assert.AreEqual("queued", result.Status);
    }

    [Test]
    public void TestCreateExportRequiresType()
    {
        Assert.Throws<ArgumentException>(() => _marketing.CreateExport(new CreateExportRequest()));
        AssertNoCall();
    }

    [Test]
    public void TestGetExport()
    {
        Respond(ExportJson("completed"));

        Export result = _marketing.GetExport(Id);

        AssertCall("GET", "exports/" + Id);
        Assert.AreEqual("https://downloads.example.com/x.csv", result.DownloadUrl);
    }

    [Test]
    public void TestListAuditLog()
    {
        Respond(ListOf(@"{""object"":""audit_entry"",""id"":""" + Id + @""",""occurred_at"":""2026-12-15T08:00:00Z"",
            ""actor"":{""type"":""api_key"",""id"":""key_1"",""name"":null},""action"":""broadcast.scheduled"",
            ""resource"":{""type"":""broadcast"",""id"":""" + OtherId + @""",""name"":""October update""},""ip"":""203.0.113.5"",""user_agent"":null}"));

        MarketingList<AuditEntry> result = _marketing.ListAuditLog(new ListAuditLogParams
        {
            ActorType = "api_key",
            Action = "broadcast.scheduled",
            ResourceType = "broadcast",
            ResourceId = OtherId,
            StartDate = "2026-10-01",
            EndDate = "2026-12-15",
            Limit = 50
        });

        AssertCall("GET", "audit-log?limit=50&actor_type=api_key&action=broadcast.scheduled&resource_type=broadcast&resource_id="
            + OtherId + "&start_date=2026-10-01&end_date=2026-12-15");
        Assert.AreEqual("api_key", result.Data[0].Actor.Type);
        Assert.AreEqual("October update", result.Data[0].Resource.Name);
    }

    [Test]
    public void TestGetSettings()
    {
        Respond(SettingsJson());

        MarketingSettings result = _marketing.GetSettings();

        AssertCall("GET", "settings");
        Assert.AreEqual("1 Main St", result.Business.PhysicalAddress);
        Assert.AreEqual(true, result.AutoPause.Enabled);
        Assert.AreEqual(5.0, result.AutoPause.BounceRate);
        Assert.AreEqual("https://cdn.example.com/logo.png", result.UnsubscribePage.LogoUrl);
    }

    [Test]
    public void TestUpdateSettingsSendsOnlyTheGivenFields()
    {
        Respond(SettingsJson());

        MarketingSettings result = _marketing.UpdateSettings(new UpdateSettingsRequest
        {
            Business = new UpdateBusinessSettings { CompanyName = "Acme", PhysicalAddress = "1 Main St" }
        });

        AssertCall("PATCH", "settings");
        Assert.AreEqual(@"{""business"":{""company_name"":""Acme"",""physical_address"":""1 Main St""}}", _body);
        Assert.AreEqual("settings", result.Object);
    }

    [Test]
    public void TestUpdateSettingsClearsNullableFields()
    {
        Respond(SettingsJson());

        _marketing.UpdateSettings(new UpdateSettingsRequest
        {
            Sending = new UpdateSendingSettings { DefaultReplyTo = null },
            UnsubscribePage = new UpdateUnsubscribePageSettings { PrimaryColor = null, Title = "Bye" },
            AutoPause = new UpdateAutoPauseSettings { Enabled = false, BounceRate = null, ComplaintRate = 0.5 }
        });

        Assert.AreEqual(@"{""sending"":{""default_reply_to"":null},""unsubscribe_page"":{""primary_color"":null,""title"":""Bye""},"
            + @"""auto_pause"":{""enabled"":false,""bounce_rate"":null,""complaint_rate"":0.5}}", _body);
    }

    [Test]
    public void TestUpdateSettingsRequiresARequest()
    {
        Assert.Throws<ArgumentNullException>(() => _marketing.UpdateSettings(null));
        AssertNoCall();
    }
}
