using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingContactsTest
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

    private static string ContactJson()
    {
        return @"{""object"":""contact"",""id"":""" + Id + @""",""email"":""jane@example.com"",
            ""first_name"":""Jane"",""last_name"":null,""unsubscribed"":false,
            ""created_at"":""2026-12-15T08:00:00.123456+00:00"",""updated_at"":""2026-12-15T09:00:00Z"",
            ""deleted_at"":null,
            ""properties"":{""plan"":{""value"":""pro"",""type"":""string""},""seats"":{""value"":5,""type"":""number""}}}";
    }

    [Test]
    public void TestListContactsWithoutParams()
    {
        Respond(ListOf(ContactJson(), hasMore: true));

        MarketingList<Contact> result = _marketing.ListContacts();

        AssertCall("GET", "contacts");
        Assert.AreEqual("list", result.Object);
        Assert.IsTrue(result.HasMore);
        Assert.AreEqual(1, result.Data.Count);
        Assert.AreEqual(Id, result.Data[0].Id);
        Assert.AreEqual("jane@example.com", result.Data[0].Email);
        Assert.AreEqual("2026-12-15T08:00:00.123456+00:00", result.Data[0].CreatedAt);
        Assert.AreEqual("pro", result.Data[0].Properties["plan"].Value.ToString());
        Assert.AreEqual(5, (int)result.Data[0].Properties["seats"].Value);
    }

    [Test]
    public void TestListContactsSendsPagingAndFilters()
    {
        Respond(ListOf(""));

        _marketing.ListContacts(new ListContactsParams
        {
            Limit = 100,
            After = Id,
            SegmentId = OtherId,
            Search = "jane",
            Deleted = true,
            Status = new List<string> { "subscribed", "unsubscribed" }
        });

        AssertCall("GET", "contacts?limit=100&after=" + Id + "&segment_id=" + OtherId
            + "&search=jane&deleted=true&status=subscribed%2Cunsubscribed");
    }

    [Test]
    public void TestListContactsSendsBefore()
    {
        Respond(ListOf(""));

        _marketing.ListContacts(new ListContactsParams { Before = Id });

        AssertCall("GET", "contacts?before=" + Id);
    }

    [Test]
    public void TestCreateContact()
    {
        Respond(@"{""object"":""contact"",""id"":""" + Id + @""",""restored"":true}");

        CreateContactResponse result = _marketing.CreateContact(new CreateContactRequest
        {
            Email = "jane@example.com",
            FirstName = "Jane",
            Properties = new Dictionary<string, object> { ["plan"] = "pro" },
            Segments = new List<SegmentRef> { new SegmentRef { Id = OtherId } },
            Topics = new List<TopicSubscription> { new TopicSubscription { Id = OtherId, Subscription = "opt_in" } }
        });

        AssertCall("POST", "contacts");
        JObject body = Body();
        Assert.AreEqual("jane@example.com", (string)body["email"]);
        Assert.AreEqual("Jane", (string)body["first_name"]);
        Assert.IsFalse(body.ContainsKey("last_name"));
        Assert.IsFalse(body.ContainsKey("unsubscribed"));
        Assert.AreEqual("pro", (string)body["properties"]["plan"]);
        Assert.AreEqual(OtherId, (string)body["segments"][0]["id"]);
        Assert.AreEqual("opt_in", (string)body["topics"][0]["subscription"]);
        Assert.AreEqual("contact", result.Object);
        Assert.AreEqual(Id, result.Id);
        Assert.IsTrue(result.Restored);
    }

    [Test]
    public void TestCreateContactRequiresEmail()
    {
        Assert.Throws<ArgumentException>(() => _marketing.CreateContact(new CreateContactRequest()));
        Assert.Throws<ArgumentNullException>(() => _marketing.CreateContact(null));
        AssertNoCall();
    }

    [Test]
    public void TestGetContactById()
    {
        Respond(ContactJson());

        Contact result = _marketing.GetContact(Id);

        AssertCall("GET", "contacts/" + Id);
        Assert.AreEqual("Jane", result.FirstName);
        Assert.IsNull(result.LastName);
        Assert.IsFalse(result.Unsubscribed);
    }

    [Test]
    public void TestGetContactByEmailEscapesThePathSegment()
    {
        Respond(ContactJson());

        _marketing.GetContact("jane+news@example.com");

        AssertCall("GET", "contacts/jane%2Bnews%40example.com");
    }

    [Test]
    public void TestContactPathRejectsTraversal()
    {
        Assert.Throws<ArgumentException>(() => _marketing.GetContact(".."));
        Assert.Throws<ArgumentException>(() => _marketing.GetContact(" "));
        AssertNoCall();
    }

    [Test]
    public void TestContactPathEscapesSlashes()
    {
        Respond(ContactJson());

        _marketing.GetContact("../segments");

        AssertCall("GET", "contacts/..%2Fsegments");
    }

    [Test]
    public void TestUpdateContact()
    {
        Respond(Obj("contact", Id));

        MarketingObjectResponse result = _marketing.UpdateContact("jane@example.com", new UpdateContactRequest
        {
            Unsubscribed = true,
            Properties = new Dictionary<string, object> { ["plan"] = null, ["seats"] = 3 }
        });

        AssertCall("PATCH", "contacts/jane%40example.com");
        JObject body = Body();
        Assert.IsTrue((bool)body["unsubscribed"]);
        Assert.AreEqual(JTokenType.Null, body["properties"]["plan"].Type);
        Assert.AreEqual(3, (int)body["properties"]["seats"]);
        Assert.IsFalse(body.ContainsKey("first_name"));
        Assert.AreEqual(Id, result.Id);
    }

    [Test]
    public void TestUpdateContactClearsNames()
    {
        Respond(Obj("contact", Id));

        _marketing.UpdateContact(Id, new UpdateContactRequest { FirstName = null, LastName = "Doe" });

        Assert.AreEqual(@"{""first_name"":null,""last_name"":""Doe""}", _body);
    }

    [Test]
    public void TestDeleteContactReturnsTheDeleteEnvelope()
    {
        Respond(@"{""object"":""contact"",""id"":""" + Id + @""",""deleted"":true,""restorable_until"":""2027-01-14T08:00:00Z""}");

        DeleteContactResponse result = _marketing.DeleteContact(Id);

        AssertCall("DELETE", "contacts/" + Id);
        Assert.AreEqual("contact", result.Object);
        Assert.AreEqual(Id, result.Id);
        Assert.IsTrue(result.Deleted);
        Assert.AreEqual("2027-01-14T08:00:00Z", result.RestorableUntil);
    }

    [Test]
    public void TestRestoreContact()
    {
        Respond(Obj("contact", Id));

        MarketingObjectResponse result = _marketing.RestoreContact(Id);

        AssertCall("POST", "contacts/" + Id + "/restore");
        Assert.AreEqual(Id, result.Id);
    }

    [Test]
    public void TestListContactSegments()
    {
        Respond(ListOf(@"{""id"":""" + OtherId + @""",""name"":""VIP"",""type"":""static"",""created_at"":""2026-12-15T08:00:00Z""}"));

        MarketingList<ContactSegment> result = _marketing.ListContactSegments(Id, new MarketingListParams { Limit = 5 });

        AssertCall("GET", "contacts/" + Id + "/segments?limit=5");
        Assert.AreEqual("VIP", result.Data[0].Name);
        Assert.AreEqual("static", result.Data[0].Type);
    }

    [Test]
    public void TestAddContactToSegment()
    {
        Respond(@"{""id"":""" + OtherId + @"""}");

        MarketingObjectResponse result = _marketing.AddContactToSegment(Id, OtherId);

        AssertCall("POST", "contacts/" + Id + "/segments/" + OtherId);
        Assert.AreEqual(OtherId, result.Id);
    }

    [Test]
    public void TestAddContactToSegmentRejectsNonUuidSegment()
    {
        Assert.Throws<ArgumentException>(() => _marketing.AddContactToSegment(Id, "../../topics"));
        AssertNoCall();
    }

    [Test]
    public void TestRemoveContactFromSegment()
    {
        Respond(Deleted("contact_segment", OtherId));

        MarketingDeletedResponse result = _marketing.RemoveContactFromSegment(Id, OtherId);

        AssertCall("DELETE", "contacts/" + Id + "/segments/" + OtherId);
        Assert.AreEqual("contact_segment", result.Object);
        Assert.IsTrue(result.Deleted);
    }

    [Test]
    public void TestListContactTopics()
    {
        Respond(ListOf(@"{""id"":""" + OtherId + @""",""name"":""News"",""description"":null,""subscription"":""opt_out""}"));

        MarketingList<ContactTopic> result = _marketing.ListContactTopics(Id);

        AssertCall("GET", "contacts/" + Id + "/topics");
        Assert.AreEqual("opt_out", result.Data[0].Subscription);
    }

    [Test]
    public void TestUpdateContactTopics()
    {
        Respond(Obj("contact_topics", Id));

        _marketing.UpdateContactTopics(Id, new List<TopicSubscription>
        {
            new TopicSubscription { Id = OtherId, Subscription = "opt_out" }
        });

        AssertCall("PATCH", "contacts/" + Id + "/topics");
        JObject body = Body();
        Assert.AreEqual(OtherId, (string)body["topics"][0]["id"]);
        Assert.AreEqual("opt_out", (string)body["topics"][0]["subscription"]);
    }

    [Test]
    public void TestListContactActivity()
    {
        Respond(ListOf(@"{""id"":""" + OtherId + @""",""type"":""email.opened"",""occurred_at"":""2026-12-15T08:00:00Z"",""data"":{""broadcast_id"":""" + Id + @"""}}"));

        MarketingList<ContactActivity> result = _marketing.ListContactActivity(Id, new ListContactActivityParams { Type = "email.opened" });

        AssertCall("GET", "contacts/" + Id + "/activity?type=email.opened");
        Assert.AreEqual("email.opened", result.Data[0].Type);
        Assert.AreEqual(Id, (string)result.Data[0].Data["broadcast_id"]);
    }

    [Test]
    public void TestGetContactEngagement()
    {
        Respond(@"{""object"":""contact_engagement"",""contact_id"":""" + Id + @""",""window_days"":90,
            ""delivered"":10,""opened"":4,""clicked"":1,""open_rate"":0.4,""click_rate"":0.1,
            ""last_opened_at"":null,""last_clicked_at"":null}");

        ContactEngagement result = _marketing.GetContactEngagement(Id);

        AssertCall("GET", "contacts/" + Id + "/engagement");
        Assert.AreEqual(90, result.WindowDays);
        Assert.AreEqual(0.4, result.OpenRate);
    }

    [Test]
    public void TestListContactConsentHistory()
    {
        Respond(ListOf(@"{""id"":""" + OtherId + @""",""occurred_at"":""2026-12-15T08:00:00Z"",""scope"":""topic"",
            ""topic_id"":""" + Id + @""",""action"":""opted_out"",""source"":{""type"":""preferences_page"",""id"":null,""broadcast_id"":null}}"));

        MarketingList<ConsentRecord> result = _marketing.ListContactConsentHistory(Id, new MarketingListParams { After = OtherId });

        AssertCall("GET", "contacts/" + Id + "/consent-history?after=" + OtherId);
        Assert.AreEqual("opted_out", result.Data[0].Action);
        Assert.AreEqual("preferences_page", result.Data[0].Source.Type);
    }
}
