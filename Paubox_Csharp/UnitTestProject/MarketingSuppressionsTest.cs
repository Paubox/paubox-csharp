using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingSuppressionsTest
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

    private static string SuppressionJson()
    {
        return @"{""object"":""suppression"",""id"":""" + Id + @""",""email"":""jane@example.com"",""origin"":""manual"",
            ""source_id"":null,""reason"":""manual"",""source"":""api"",""created_at"":""2026-12-15T08:00:00Z"",""updated_at"":""2026-12-15T08:00:00Z""}";
    }

    [Test]
    public void TestListSuppressions()
    {
        Respond(ListOf(SuppressionJson()));

        MarketingList<Suppression> result = _marketing.ListSuppressions(new ListSuppressionsParams { Origin = "bounce", Reason = "hard_bounce", After = OtherId });

        AssertCall("GET", "suppressions?after=" + OtherId + "&origin=bounce&reason=hard_bounce");
        Assert.AreEqual("jane@example.com", result.Data[0].Email);
    }

    [Test]
    public void TestCreateSuppression()
    {
        Respond(SuppressionJson());

        Suppression result = _marketing.CreateSuppression(new CreateSuppressionRequest { Email = "jane@example.com", Reason = "manual" });

        AssertCall("POST", "suppressions");
        Assert.AreEqual(@"{""email"":""jane@example.com"",""reason"":""manual""}", _body);
        Assert.AreEqual("manual", result.Origin);
    }

    [Test]
    public void TestGetSuppressionByEmail()
    {
        Respond(SuppressionJson());

        _marketing.GetSuppression("jane@example.com");

        AssertCall("GET", "suppressions/jane%40example.com");
    }

    [Test]
    public void TestDeleteSuppression()
    {
        Respond(Deleted("suppression", Id));

        MarketingDeletedResponse result = _marketing.DeleteSuppression(Id);

        AssertCall("DELETE", "suppressions/" + Id);
        Assert.IsTrue(result.Deleted);
    }

    [Test]
    public void TestAddSuppressions()
    {
        Respond(@"{""data"":[{""object"":""suppression"",""id"":""" + Id + @"""},{""object"":""suppression"",""id"":""" + OtherId + @"""}]}");

        MarketingList<MarketingObjectResponse> result = _marketing.AddSuppressions(new List<string> { "a@example.com", "b@example.com" });

        AssertCall("POST", "suppressions/batch/add");
        Assert.AreEqual(@"{""emails"":[""a@example.com"",""b@example.com""]}", _body);
        Assert.AreEqual(2, result.Data.Count);
        Assert.AreEqual(OtherId, result.Data[1].Id);
    }

    [Test]
    public void TestAddSuppressionsRequiresEmails()
    {
        Assert.Throws<ArgumentException>(() => _marketing.AddSuppressions(new List<string>()));
        AssertNoCall();
    }

    [Test]
    public void TestRemoveSuppressionsByIds()
    {
        Respond(@"{""data"":[{""object"":""suppression"",""id"":""" + Id + @""",""deleted"":true}]}");

        MarketingList<MarketingDeletedResponse> result = _marketing.RemoveSuppressions(new RemoveSuppressionsRequest { Ids = new List<string> { Id } });

        AssertCall("POST", "suppressions/batch/remove");
        Assert.AreEqual(@"{""ids"":[""" + Id + @"""]}", _body);
        Assert.IsTrue(result.Data[0].Deleted);
    }

    [Test]
    public void TestRemoveSuppressionsByEmails()
    {
        Respond(@"{""data"":[]}");

        _marketing.RemoveSuppressions(new RemoveSuppressionsRequest { Emails = new List<string> { "a@example.com" } });

        Assert.AreEqual(@"{""emails"":[""a@example.com""]}", _body);
    }

    [Test]
    public void TestRemoveSuppressionsNeedsExactlyOneSelector()
    {
        Assert.Throws<ArgumentException>(() => _marketing.RemoveSuppressions(new RemoveSuppressionsRequest()));
        Assert.Throws<ArgumentException>(() => _marketing.RemoveSuppressions(new RemoveSuppressionsRequest
        {
            Emails = new List<string> { "a@example.com" },
            Ids = new List<string> { Id }
        }));
        AssertNoCall();
    }
}
