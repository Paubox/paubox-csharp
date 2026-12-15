using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingEventsTest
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

    private static string EventJson()
    {
        return @"{""object"":""event"",""id"":""" + Id + @""",""name"":""plan_upgraded"",
            ""schema"":{""plan"":""string"",""seats"":""number""},""system"":false,
            ""created_at"":""2026-12-15T08:00:00Z"",""updated_at"":""2026-12-15T08:00:00Z""}";
    }

    [Test]
    public void TestListEvents()
    {
        Respond(ListOf(EventJson()));

        MarketingList<EventDefinition> result = _marketing.ListEvents(new ListEventsParams { System = false, Search = "plan" });

        AssertCall("GET", "events?system=false&search=plan");
        Assert.AreEqual("plan_upgraded", result.Data[0].Name);
        Assert.AreEqual("number", (string)result.Data[0].Schema["seats"]);
        Assert.IsFalse(result.Data[0].System);
    }

    [Test]
    public void TestCreateEvent()
    {
        Respond(Obj("event", Id));

        _marketing.CreateEvent(new CreateEventRequest
        {
            Name = "plan_upgraded",
            Schema = new Dictionary<string, string> { ["plan"] = "string" }
        });

        AssertCall("POST", "events");
        Assert.AreEqual(@"{""name"":""plan_upgraded"",""schema"":{""plan"":""string""}}", _body);
    }

    [Test]
    public void TestSendEvent()
    {
        Respond(@"{""object"":""event"",""event"":""plan_upgraded"",""contact_id"":""" + OtherId + @""",""segment_id"":null,""contacts_count"":null}");

        SendEventResponse result = _marketing.SendEvent(new SendEventRequest
        {
            Event = "plan_upgraded",
            Email = "jane@example.com",
            Payload = new { plan = "pro", seats = 5 },
            CreateContact = true
        });

        AssertCall("POST", "events/send");
        JObject body = Body();
        Assert.AreEqual("plan_upgraded", (string)body["event"]);
        Assert.AreEqual("jane@example.com", (string)body["email"]);
        Assert.AreEqual(5, (int)body["payload"]["seats"]);
        Assert.IsTrue((bool)body["create_contact"]);
        Assert.IsFalse(body.ContainsKey("contact_id"));
        Assert.AreEqual(OtherId, result.ContactId);
        Assert.IsNull(result.ContactsCount);
    }

    [Test]
    public void TestSendEventRequiresEvent()
    {
        Assert.Throws<ArgumentException>(() => _marketing.SendEvent(new SendEventRequest { Email = "jane@example.com" }));
        AssertNoCall();
    }

    [Test]
    public void TestGetEventByName()
    {
        Respond(EventJson());

        EventDefinition result = _marketing.GetEvent("plan_upgraded");

        AssertCall("GET", "events/plan_upgraded");
        Assert.AreEqual(Id, result.Id);
    }

    [Test]
    public void TestUpdateEvent()
    {
        Respond(Obj("event", Id));

        _marketing.UpdateEvent(Id, new Dictionary<string, string> { ["plan"] = "string" });

        AssertCall("PATCH", "events/" + Id);
        Assert.AreEqual(@"{""schema"":{""plan"":""string""}}", _body);
    }

    [Test]
    public void TestUpdateEventCanClearTheSchema()
    {
        Respond(Obj("event", Id));

        _marketing.UpdateEvent("plan_upgraded", null);

        Assert.AreEqual(@"{""schema"":null}", _body);
    }

    [Test]
    public void TestDeleteEvent()
    {
        Respond(Deleted("event", Id));

        MarketingDeletedResponse result = _marketing.DeleteEvent("plan_upgraded");

        AssertCall("DELETE", "events/plan_upgraded");
        Assert.IsTrue(result.Deleted);
    }
}
