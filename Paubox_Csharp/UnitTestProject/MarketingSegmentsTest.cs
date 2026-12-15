using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingSegmentsTest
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

    private static string SegmentJson()
    {
        return @"{""object"":""segment"",""id"":""" + Id + @""",""name"":""Pro plan"",""type"":""dynamic"",
            ""filter"":{""type"":""rule"",""field"":""contact.properties.plan"",""operator"":""eq"",""value"":""pro""},
            ""created_at"":""2026-12-15T08:00:00Z"",""updated_at"":""2026-12-15T08:00:00Z"",
            ""forms"":[{""form_id"":""frm_123"",""created_at"":""2026-12-15T08:00:00Z""}]}";
    }

    private static object ProFilter()
    {
        return new
        {
            type = "rule",
            field = "contact.properties.plan",
            @operator = "eq",
            value = "pro"
        };
    }

    [Test]
    public void TestListSegments()
    {
        Respond(ListOf(SegmentJson()));

        MarketingList<Segment> result = _marketing.ListSegments(new ListSegmentsParams { Type = "dynamic" });

        AssertCall("GET", "segments?type=dynamic");
        Assert.AreEqual("Pro plan", result.Data[0].Name);
        Assert.AreEqual("eq", (string)result.Data[0].Filter["operator"]);
        Assert.AreEqual("frm_123", result.Data[0].Forms[0].FormId);
    }

    [Test]
    public void TestCreateSegment()
    {
        Respond(@"{""object"":""segment"",""id"":""" + Id + @""",""name"":""Pro plan""}");

        CreateSegmentResponse result = _marketing.CreateSegment(new SegmentRequest { Name = "Pro plan", Filter = ProFilter() });

        AssertCall("POST", "segments");
        JObject body = Body();
        Assert.AreEqual("Pro plan", (string)body["name"]);
        Assert.AreEqual("contact.properties.plan", (string)body["filter"]["field"]);
        Assert.AreEqual("eq", (string)body["filter"]["operator"]);
        Assert.AreEqual("Pro plan", result.Name);
    }

    [Test]
    public void TestCreateStaticSegmentOmitsFilter()
    {
        Respond(@"{""object"":""segment"",""id"":""" + Id + @""",""name"":""VIP""}");

        _marketing.CreateSegment(new SegmentRequest { Name = "VIP" });

        Assert.AreEqual(@"{""name"":""VIP""}", _body);
    }

    [Test]
    public void TestPreviewSegment()
    {
        Respond(@"{""object"":""segment_preview"",""contacts_count"":42,""sample"":[{""object"":""contact"",""id"":""" + OtherId + @""",""email"":""jane@example.com"",""unsubscribed"":false,""created_at"":""2026-12-15T08:00:00Z""}]}");

        SegmentPreview result = _marketing.PreviewSegment(ProFilter());

        AssertCall("POST", "segments/preview");
        Assert.AreEqual("rule", (string)Body()["filter"]["type"]);
        Assert.AreEqual(42, result.ContactsCount);
        Assert.AreEqual("jane@example.com", result.Sample[0].Email);
    }

    [Test]
    public void TestGetSegmentMetrics()
    {
        Respond(@"{""object"":""metrics"",""metrics"":[""all_contacts"",""subscribers""],""dimensions"":[""segment""],
            ""totals"":{""all_contacts"":120,""subscribers"":100},
            ""data"":[{""id"":""" + Id + @""",""name"":""Pro plan"",""all_contacts"":120,""subscribers"":100}]}");

        MarketingMetrics result = _marketing.GetSegmentMetrics(new SegmentMetricsParams
        {
            Metrics = new List<string> { "all_contacts", "subscribers" },
            Dimensions = new List<string> { "segment" },
            SegmentIds = new List<string> { Id, OtherId }
        });

        AssertCall("GET", "segments/metrics?metrics=all_contacts%2Csubscribers&dimensions=segment&segment_id=" + Id + "%2C" + OtherId);
        Assert.AreEqual(120d, result.Totals["all_contacts"]);
        Assert.AreEqual("Pro plan", (string)result.Data[0]["name"]);
    }

    [Test]
    public void TestGetSegmentMetricsWithoutParams()
    {
        Respond(@"{""object"":""metrics"",""metrics"":[],""dimensions"":[],""totals"":{}}");

        _marketing.GetSegmentMetrics();

        AssertCall("GET", "segments/metrics");
    }

    [Test]
    public void TestGetSegment()
    {
        Respond(SegmentJson());

        Segment result = _marketing.GetSegment(Id);

        AssertCall("GET", "segments/" + Id);
        Assert.AreEqual("dynamic", result.Type);
    }

    [Test]
    public void TestUpdateSegment()
    {
        Respond(Obj("segment", Id));

        _marketing.UpdateSegment(Id, new SegmentRequest { Name = "Renamed" });

        AssertCall("PATCH", "segments/" + Id);
        Assert.AreEqual(@"{""name"":""Renamed""}", _body);
    }

    [Test]
    public void TestUpdateSegmentClearsTheFilter()
    {
        Respond(Obj("segment", Id));

        _marketing.UpdateSegment(Id, new SegmentRequest { Filter = null });

        Assert.AreEqual(@"{""filter"":null}", _body);
    }

    [Test]
    public void TestDeleteSegment()
    {
        Respond(Deleted("segment", Id));

        MarketingDeletedResponse result = _marketing.DeleteSegment(Id);

        AssertCall("DELETE", "segments/" + Id);
        Assert.IsTrue(result.Deleted);
    }

    [Test]
    public void TestListSegmentContacts()
    {
        Respond(ListOf(@"{""object"":""contact"",""id"":""" + OtherId + @""",""email"":""jane@example.com"",""unsubscribed"":false,""created_at"":""2026-12-15T08:00:00Z""}"));

        MarketingList<Contact> result = _marketing.ListSegmentContacts(Id, new MarketingListParams { Limit = 100, Before = OtherId });

        AssertCall("GET", "segments/" + Id + "/contacts?limit=100&before=" + OtherId);
        Assert.AreEqual(OtherId, result.Data[0].Id);
    }

    [Test]
    public void TestLinkSegmentForm()
    {
        Respond(Obj("segment", Id));

        MarketingObjectResponse result = _marketing.LinkSegmentForm(Id, "frm_123");

        AssertCall("POST", "segments/" + Id + "/forms");
        Assert.AreEqual(@"{""form_id"":""frm_123""}", _body);
        Assert.AreEqual("segment", result.Object);
    }

    [Test]
    public void TestUnlinkSegmentForm()
    {
        Respond(Obj("segment", Id));

        _marketing.UnlinkSegmentForm(Id, "frm_123");

        AssertCall("DELETE", "segments/" + Id + "/forms/frm_123");
    }

    [Test]
    public void TestSegmentIdMustBeUuid()
    {
        Assert.Throws<ArgumentException>(() => _marketing.GetSegment("Pro plan"));
        Assert.Throws<ArgumentException>(() => _marketing.LinkSegmentForm(Id, ""));
        AssertNoCall();
    }
}
