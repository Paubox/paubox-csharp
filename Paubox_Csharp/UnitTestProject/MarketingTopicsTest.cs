using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingTopicsTest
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
    public void TestListTopics()
    {
        Respond(ListOf(@"{""object"":""topic"",""id"":""" + Id + @""",""name"":""Product news"",""description"":null,
            ""default_subscription"":""opt_in"",""visibility"":""public"",""created_at"":""2026-12-15T08:00:00Z""}"));

        MarketingList<Topic> result = _marketing.ListTopics();

        AssertCall("GET", "topics");
        Assert.AreEqual("opt_in", result.Data[0].DefaultSubscription);
        Assert.AreEqual("public", result.Data[0].Visibility);
    }

    [Test]
    public void TestCreateTopic()
    {
        Respond(Obj("topic", Id));

        MarketingObjectResponse result = _marketing.CreateTopic(new CreateTopicRequest
        {
            Name = "Product news",
            DefaultSubscription = "opt_in",
            Visibility = "public"
        });

        AssertCall("POST", "topics");
        Assert.AreEqual(@"{""name"":""Product news"",""default_subscription"":""opt_in"",""visibility"":""public""}", _body);
        Assert.AreEqual(Id, result.Id);
    }

    [Test]
    public void TestCreateTopicRequiresDefaultSubscription()
    {
        Assert.Throws<ArgumentException>(() => _marketing.CreateTopic(new CreateTopicRequest { Name = "News" }));
        AssertNoCall();
    }

    [Test]
    public void TestGetTopic()
    {
        Respond(@"{""object"":""topic"",""id"":""" + Id + @""",""name"":""Product news"",""default_subscription"":""opt_out"",""visibility"":""private"",""created_at"":""2026-12-15T08:00:00Z""}");

        Topic result = _marketing.GetTopic(Id);

        AssertCall("GET", "topics/" + Id);
        Assert.AreEqual("private", result.Visibility);
    }

    [Test]
    public void TestUpdateTopic()
    {
        Respond(Obj("topic", Id));

        _marketing.UpdateTopic(Id, new UpdateTopicRequest { Description = "Monthly" });

        AssertCall("PATCH", "topics/" + Id);
        Assert.AreEqual(@"{""description"":""Monthly""}", _body);
    }

    [Test]
    public void TestUpdateTopicClearsTheDescription()
    {
        Respond(Obj("topic", Id));

        _marketing.UpdateTopic(Id, new UpdateTopicRequest { Description = null });

        Assert.AreEqual(@"{""description"":null}", _body);
    }

    [Test]
    public void TestDeleteTopic()
    {
        Respond(Deleted("topic", Id));

        MarketingDeletedResponse result = _marketing.DeleteTopic(Id);

        AssertCall("DELETE", "topics/" + Id);
        Assert.IsTrue(result.Deleted);
    }
}
