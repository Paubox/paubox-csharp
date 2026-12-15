using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingBroadcastsTest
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

    private static string BroadcastJson()
    {
        return @"{""object"":""broadcast"",""id"":""" + Id + @""",""name"":""October update"",""segment_id"":""" + OtherId + @""",
            ""topic_id"":null,""status"":""draft"",""from"":""news@example.com"",""reply_to"":[""help@example.com""],
            ""subject"":""What is new"",""preview_text"":null,""html"":""<p>Hi</p>"",""text"":""Hi"",""template_id"":null,
            ""template_version_id"":null,""brand_id"":null,""brand"":null,""recipients_count"":null,""failure_reason"":null,
            ""created_at"":""2026-12-15T08:00:00Z"",""updated_at"":""2026-12-15T08:00:00Z"",""scheduled_at"":null,""sent_at"":null,""canceled_at"":null}";
    }

    [Test]
    public void TestListBroadcasts()
    {
        Respond(ListOf(BroadcastJson()));

        MarketingList<Broadcast> result = _marketing.ListBroadcasts(new ListBroadcastsParams { Status = "draft", Limit = 20 });

        AssertCall("GET", "broadcasts?limit=20&status=draft");
        Assert.AreEqual("draft", result.Data[0].Status);
        Assert.AreEqual("help@example.com", result.Data[0].ReplyTo[0]);
    }

    [Test]
    public void TestCreateBroadcast()
    {
        Respond(Obj("broadcast", Id));

        MarketingObjectResponse result = _marketing.CreateBroadcast(new BroadcastRequest
        {
            Name = "October update",
            SegmentId = OtherId,
            From = "news@example.com",
            Subject = "What is new",
            Html = "<p>Hi</p>",
            ReplyTo = new List<string> { "help@example.com" }
        });

        AssertCall("POST", "broadcasts");
        JObject body = Body();
        Assert.AreEqual(OtherId, (string)body["segment_id"]);
        Assert.AreEqual("news@example.com", (string)body["from"]);
        Assert.AreEqual("help@example.com", (string)body["reply_to"][0]);
        Assert.IsFalse(body.ContainsKey("template_id"));
        Assert.AreEqual(Id, result.Id);
    }

    [Test]
    public void TestCreateBroadcastRequiresSegmentFromAndSubject()
    {
        Assert.Throws<ArgumentException>(() => _marketing.CreateBroadcast(new BroadcastRequest { From = "a@example.com", Subject = "s" }));
        Assert.Throws<ArgumentException>(() => _marketing.CreateBroadcast(new BroadcastRequest { SegmentId = OtherId, Subject = "s" }));
        Assert.Throws<ArgumentException>(() => _marketing.CreateBroadcast(new BroadcastRequest { SegmentId = OtherId, From = "a@example.com" }));
        AssertNoCall();
    }

    [Test]
    public void TestGetBroadcastMetrics()
    {
        Respond(@"{""object"":""metrics"",""start_date"":""2026-12-01T00:00:00Z"",""end_date"":""2026-12-15T23:59:59.999Z"",
            ""granularity"":""daily"",""metrics"":[""delivered"",""open_rate""],""dimensions"":[""period""],
            ""totals"":{""delivered"":100,""open_rate"":0.25},""data"":[{""period"":""2026-12-01"",""delivered"":10,""open_rate"":0.2}]}");

        MarketingMetrics result = _marketing.GetBroadcastMetrics(new BroadcastMetricsParams
        {
            StartDate = "2026-12-01",
            EndDate = "2026-12-15",
            Timezone = "America/Los_Angeles",
            Granularity = "daily",
            Metrics = new List<string> { "delivered", "open_rate" },
            Dimensions = new List<string> { "period" },
            BroadcastIds = new List<string> { Id },
            Domains = new List<string> { "example.com" }
        });

        AssertCall("GET", "broadcasts/metrics?start_date=2026-12-01&end_date=2026-12-15&timezone=America%2FLos_Angeles"
            + "&granularity=daily&metrics=delivered%2Copen_rate&dimensions=period&broadcast_id=" + Id + "&domain=example.com");
        Assert.AreEqual("2026-12-15T23:59:59.999Z", result.EndDate);
        Assert.AreEqual(0.25, result.Totals["open_rate"]);
        Assert.AreEqual("2026-12-01", (string)result.Data[0]["period"]);
    }

    [Test]
    public void TestGetBroadcast()
    {
        Respond(BroadcastJson());

        Broadcast result = _marketing.GetBroadcast(Id);

        AssertCall("GET", "broadcasts/" + Id);
        Assert.AreEqual("October update", result.Name);
        Assert.IsNull(result.RecipientsCount);
    }

    [Test]
    public void TestUpdateBroadcast()
    {
        Respond(Obj("broadcast", Id));

        _marketing.UpdateBroadcast(Id, new BroadcastRequest { Subject = "New subject" });

        AssertCall("PATCH", "broadcasts/" + Id);
        Assert.AreEqual(@"{""subject"":""New subject""}", _body);
    }

    [Test]
    public void TestUpdateBroadcastSwitchesATemplateDraftToInlineHtml()
    {
        Respond(Obj("broadcast", Id));

        _marketing.UpdateBroadcast(Id, new BroadcastRequest { TemplateId = null, Html = "<p>Hi</p>", Text = "Hi" });

        AssertCall("PATCH", "broadcasts/" + Id);
        Assert.AreEqual(@"{""html"":""<p>Hi</p>"",""text"":""Hi"",""template_id"":null}", _body);
    }

    [Test]
    public void TestUpdateBroadcastSwitchesInlineHtmlToATemplate()
    {
        Respond(Obj("broadcast", Id));

        _marketing.UpdateBroadcast(Id, new BroadcastRequest
        {
            Html = null,
            Text = null,
            PreviewText = null,
            TemplateId = OtherId
        });

        Assert.AreEqual(@"{""preview_text"":null,""html"":null,""text"":null,""template_id"":""" + OtherId + @"""}", _body);
    }

    [Test]
    public void TestUpdateBroadcastClearsEveryNullableField()
    {
        Respond(Obj("broadcast", Id));

        _marketing.UpdateBroadcast(Id, new BroadcastRequest
        {
            Name = null,
            TopicId = null,
            PreviewText = null,
            Html = null,
            Text = null,
            TemplateId = null,
            BrandId = null
        });

        Assert.AreEqual(@"{""name"":null,""topic_id"":null,""preview_text"":null,""html"":null,""text"":null,""template_id"":null,""brand_id"":null}", _body);
    }

    [Test]
    public void TestCreateBroadcastOmitsUnsetFields()
    {
        Respond(Obj("broadcast", Id));

        _marketing.CreateBroadcast(new BroadcastRequest { SegmentId = OtherId, From = "news@example.com", Subject = "Hi" });

        Assert.AreEqual(@"{""segment_id"":""" + OtherId + @""",""from"":""news@example.com"",""subject"":""Hi""}", _body);
    }

    [Test]
    public void TestDeleteBroadcast()
    {
        Respond(Deleted("broadcast", Id));

        MarketingDeletedResponse result = _marketing.DeleteBroadcast(Id);

        AssertCall("DELETE", "broadcasts/" + Id);
        Assert.IsTrue(result.Deleted);
    }

    [Test]
    public void TestDuplicateBroadcast()
    {
        Respond(Obj("broadcast", OtherId));

        MarketingObjectResponse result = _marketing.DuplicateBroadcast(Id);

        AssertCall("POST", "broadcasts/" + Id + "/duplicate");
        Assert.AreEqual(OtherId, result.Id);
    }

    [Test]
    public void TestGetBroadcastAudience()
    {
        Respond(@"{""object"":""broadcast_audience"",""broadcast_id"":""" + Id + @""",""segment"":{""id"":""" + OtherId + @""",""name"":""Pro plan""},
            ""topic"":null,""recipients_count"":1200,""excluded"":{""unsubscribed"":3,""topic_opted_out"":2,""suppressed"":null},
            ""computed_at"":""2026-12-15T08:00:00Z""}");

        BroadcastAudience result = _marketing.GetBroadcastAudience(Id);

        AssertCall("GET", "broadcasts/" + Id + "/audience");
        Assert.AreEqual(1200, result.RecipientsCount);
        Assert.AreEqual("Pro plan", result.Segment.Name);
        Assert.IsNull(result.Topic);
        Assert.AreEqual(2, result.Excluded.TopicOptedOut);
        Assert.IsNull(result.Excluded.Suppressed);
    }

    [Test]
    public void TestPreviewBroadcast()
    {
        Respond(@"{""object"":""rendered_email"",""subject"":""What is new"",""preview_text"":null,""html"":""<p>Hi Jane</p>"",""text"":""Hi Jane""}");

        RenderedEmail result = _marketing.PreviewBroadcast(Id, new PreviewBroadcastRequest { ContactId = OtherId });

        AssertCall("POST", "broadcasts/" + Id + "/preview");
        Assert.AreEqual(@"{""contact_id"":""" + OtherId + @"""}", _body);
        Assert.AreEqual("<p>Hi Jane</p>", result.Html);
    }

    [Test]
    public void TestPreviewBroadcastWithoutBodySendsEmptyObject()
    {
        Respond(@"{""object"":""rendered_email"",""subject"":""s"",""html"":""h""}");

        _marketing.PreviewBroadcast(Id);

        Assert.AreEqual("{}", _body);
    }

    [Test]
    public void TestTestBroadcast()
    {
        Respond(@"{""object"":""list"",""data"":[{""to"":""qa@example.com"",""status"":""staged"",""message_id"":""m1"",""reason"":null}]}");

        MarketingList<TestSendResult> result = _marketing.TestBroadcast(Id, new TestBroadcastRequest
        {
            To = new List<string> { "qa@example.com" },
            TestValues = new Dictionary<string, object> { ["first_name"] = "QA" }
        });

        AssertCall("POST", "broadcasts/" + Id + "/test");
        JObject body = Body();
        Assert.AreEqual("qa@example.com", (string)body["to"][0]);
        Assert.AreEqual("QA", (string)body["test_values"]["first_name"]);
        Assert.AreEqual("staged", result.Data[0].Status);
    }

    [Test]
    public void TestTestBroadcastRequiresRecipients()
    {
        Assert.Throws<ArgumentException>(() => _marketing.TestBroadcast(Id, new TestBroadcastRequest()));
        AssertNoCall();
    }

    [Test]
    public void TestSendBroadcast()
    {
        Respond(@"{""object"":""broadcast"",""id"":""" + Id + @""",""status"":""scheduled"",""scheduled_at"":""2026-12-15T10:00:00Z""}");

        MarketingStatusResponse result = _marketing.SendBroadcast(Id, new SendBroadcastRequest
        {
            ScheduledAt = "in 2 hours",
            ExpectedRecipientsCount = 1200
        });

        AssertCall("POST", "broadcasts/" + Id + "/send");
        Assert.AreEqual(@"{""scheduled_at"":""in 2 hours"",""expected_recipients_count"":1200}", _body);
        Assert.AreEqual("scheduled", result.Status);
        Assert.AreEqual("2026-12-15T10:00:00Z", result.ScheduledAt);
    }

    [Test]
    public void TestCancelBroadcast()
    {
        Respond(@"{""object"":""broadcast"",""id"":""" + Id + @""",""status"":""draft"",""scheduled_at"":null}");

        MarketingStatusResponse result = _marketing.CancelBroadcast(Id);

        AssertCall("POST", "broadcasts/" + Id + "/cancel");
        Assert.AreEqual("draft", result.Status);
    }

    [Test]
    public void TestListBroadcastRecipients()
    {
        Respond(ListOf(@"{""id"":""r1"",""contact_id"":""" + OtherId + @""",""email"":""jane@example.com"",""count"":2,
            ""bounce_type"":null,""clicked_links"":[{""url"":""https://example.com"",""clicks"":2}],""first_occurred_at"":""2026-12-15T08:00:00Z""}"));

        MarketingList<BroadcastRecipient> result = _marketing.ListBroadcastRecipients(Id, "clicked", new ListBroadcastRecipientsParams
        {
            Url = "https://example.com/a?b=c"
        });

        AssertCall("GET", "broadcasts/" + Id + "/recipients?type=clicked&url=https%3A%2F%2Fexample.com%2Fa%3Fb%3Dc");
        Assert.AreEqual(2, result.Data[0].ClickedLinks[0].Clicks);
    }

    [Test]
    public void TestListBroadcastRecipientsSendsTypeWithPaging()
    {
        Respond(ListOf(""));

        _marketing.ListBroadcastRecipients(Id, "bounced", new ListBroadcastRecipientsParams { Limit = 10, After = "r1", BounceType = "permanent" });

        AssertCall("GET", "broadcasts/" + Id + "/recipients?type=bounced&limit=10&after=r1&bounce_type=permanent");
    }

    [Test]
    public void TestListBroadcastRecipientsRequiresType()
    {
        Assert.Throws<ArgumentException>(() => _marketing.ListBroadcastRecipients(Id, null));
        Assert.Throws<ArgumentException>(() => _marketing.ListBroadcastRecipients(Id, " "));
        AssertNoCall();
    }

    [Test]
    public void TestListBroadcastClickedLinks()
    {
        Respond(ListOf(@"{""id"":""l1"",""url"":""https://example.com"",""clicks"":5,""unique_clicks"":3}"));

        MarketingList<ClickedLink> result = _marketing.ListBroadcastClickedLinks(Id);

        AssertCall("GET", "broadcasts/" + Id + "/clicked-links");
        Assert.AreEqual(3, result.Data[0].UniqueClicks);
    }

    [Test]
    public void TestBroadcastIdMustBeUuid()
    {
        Assert.Throws<ArgumentException>(() => _marketing.SendBroadcast("not-a-uuid"));
        AssertNoCall();
    }
}
