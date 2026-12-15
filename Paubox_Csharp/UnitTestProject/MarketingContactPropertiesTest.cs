using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingContactPropertiesTest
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

    [Test]
    public void TestListContactProperties()
    {
        Respond(ListOf(@"{""object"":""contact_property"",""id"":""" + Id + @""",""key"":""plan"",""label"":""Plan"",
            ""type"":""string"",""fallback_value"":""free"",""created_at"":""2026-12-15T08:00:00Z""}", hasMore: true));

        MarketingList<ContactProperty> result = _marketing.ListContactProperties(new MarketingListParams { Limit = 1 });

        AssertCall("GET", "contact-properties?limit=1");
        Assert.IsTrue(result.HasMore);
        Assert.AreEqual("plan", result.Data[0].Key);
        Assert.AreEqual("free", (string)result.Data[0].FallbackValue);
    }

    [Test]
    public void TestCreateContactProperty()
    {
        Respond(Obj("contact_property", Id));

        MarketingObjectResponse result = _marketing.CreateContactProperty(new CreateContactPropertyRequest
        {
            Key = "seats",
            Type = "number",
            FallbackValue = 1
        });

        AssertCall("POST", "contact-properties");
        JObject body = Body();
        Assert.AreEqual("seats", (string)body["key"]);
        Assert.AreEqual("number", (string)body["type"]);
        Assert.AreEqual(1, (int)body["fallback_value"]);
        Assert.IsFalse(body.ContainsKey("label"));
        Assert.AreEqual("contact_property", result.Object);
    }

    [Test]
    public void TestCreateContactPropertyRequiresKeyAndType()
    {
        Assert.Throws<ArgumentException>(() => _marketing.CreateContactProperty(new CreateContactPropertyRequest { Key = "plan" }));
        Assert.Throws<ArgumentException>(() => _marketing.CreateContactProperty(new CreateContactPropertyRequest { Type = "string" }));
        AssertNoCall();
    }

    [Test]
    public void TestGetContactProperty()
    {
        Respond(@"{""object"":""contact_property"",""id"":""" + Id + @""",""key"":""active"",""type"":""boolean"",
            ""fallback_value"":true,""created_at"":""2026-12-15T08:00:00Z""}");

        ContactProperty result = _marketing.GetContactProperty(Id);

        AssertCall("GET", "contact-properties/" + Id);
        Assert.IsTrue((bool)result.FallbackValue);
    }

    [Test]
    public void TestGetContactPropertyRejectsNonUuid()
    {
        Assert.Throws<ArgumentException>(() => _marketing.GetContactProperty("plan"));
        AssertNoCall();
    }

    [Test]
    public void TestUpdateContactProperty()
    {
        Respond(Obj("contact_property", Id));

        _marketing.UpdateContactProperty(Id, new UpdateContactPropertyRequest { Label = "Plan name" });

        AssertCall("PATCH", "contact-properties/" + Id);
        Assert.AreEqual(@"{""label"":""Plan name""}", _body);
    }

    [Test]
    public void TestUpdateContactPropertyClearsLabelAndFallback()
    {
        Respond(Obj("contact_property", Id));

        _marketing.UpdateContactProperty(Id, new UpdateContactPropertyRequest { Label = null, FallbackValue = null });

        Assert.AreEqual(@"{""label"":null,""fallback_value"":null}", _body);
    }

    [Test]
    public void TestUpdateContactPropertySendsATypedFallback()
    {
        Respond(Obj("contact_property", Id));

        _marketing.UpdateContactProperty(Id, new UpdateContactPropertyRequest { FallbackValue = 5 });

        Assert.AreEqual(@"{""fallback_value"":5}", _body);
    }

    [Test]
    public void TestDeleteContactProperty()
    {
        Respond(Deleted("contact_property", Id));

        MarketingDeletedResponse result = _marketing.DeleteContactProperty(Id);

        AssertCall("DELETE", "contact-properties/" + Id);
        Assert.IsTrue(result.Deleted);
        Assert.AreEqual(Id, result.Id);
    }
}
