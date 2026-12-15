using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingLibraryTest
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
    public void TestUsesTheEmailApiBaseUrlAndKey()
    {
        Respond(ListOf(""));

        _marketing.ListTopics();

        AssertCall("GET", "topics");
    }

    [Test]
    public void TestConstructorRejectsMissingKey()
    {
        Assert.Throws<ArgumentException>(() => new MarketingLibrary("", _mockApiHelper.Object));
        Assert.Throws<ArgumentNullException>(() => new MarketingLibrary("key", (IAPIHelper)null));
    }

    [Test]
    public void TestConstructorReadsApiKeyFromConfiguration()
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string> { ["APIKey"] = "configKey" })
            .Build();
        var marketing = new MarketingLibrary(configuration, _mockApiHelper.Object);
        Respond(ListOf(""));

        marketing.ListTopics();

        Assert.AreEqual("Token token=configKey", _auth);
    }

    [Test]
    public void TestConstructorRequiresApiKeyInConfiguration()
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();

        Assert.Throws<ArgumentException>(() => new MarketingLibrary(configuration, _mockApiHelper.Object));
    }

    [Test]
    public void TestErrorsSurfaceAsPauboxApiExceptionWithName()
    {
        string errorBody = @"{""statusCode"":409,""name"":""conflict"",""message"":""a contact with this email already exists""}";
        _mockApiHelper
            .Setup(x => x.CallToAPI(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                                    It.IsAny<string>(), It.IsAny<string>()))
            .Throws(new PauboxApiException(409, "POST", "contacts", errorBody));

        var ex = Assert.Throws<PauboxApiException>(() =>
            _marketing.CreateContact(new CreateContactRequest { Email = "jane@example.com" }));

        Assert.AreEqual(409, ex.StatusCode);
        Assert.AreEqual("conflict", ex.Name);
        Assert.AreEqual(errorBody, ex.Body);
    }

    [Test]
    public void TestEmptySuccessBodyThrows()
    {
        Respond("");

        var ex = Assert.Throws<PauboxApiException>(() => _marketing.GetTopic(Id));

        Assert.AreEqual(200, ex.StatusCode);
        Assert.AreEqual("topics/" + Id, ex.Endpoint);
    }

    [Test]
    public void TestTimestampsAreKeptVerbatim()
    {
        Respond(@"{""object"":""topic"",""id"":""" + Id + @""",""name"":""News"",""default_subscription"":""opt_in"",
            ""visibility"":""public"",""created_at"":""2026-12-15T08:00:00.123456+00:00""}");

        Topic result = _marketing.GetTopic(Id);

        Assert.AreEqual("2026-12-15T08:00:00.123456+00:00", result.CreatedAt);
    }

    [Test]
    public void TestPagingParamsAreSentOnEveryList()
    {
        Respond(ListOf(""));

        _marketing.ListTopics(new MarketingListParams { Limit = 1, After = Id });
        Assert.AreEqual("topics?limit=1&after=" + Id, _uri);

        _marketing.ListContactProperties(new MarketingListParams { Before = OtherId });
        Assert.AreEqual("contact-properties?before=" + OtherId, _uri);

        _marketing.ListExports(new MarketingListParams());
        Assert.AreEqual("exports", _uri);
    }

    [Test]
    public void TestOptionalDistinguishesUnsetNullAndValue()
    {
        Optional<string> unset = default;
        Optional<string> cleared = null;
        Optional<string> value = "x";

        Assert.IsFalse(unset.IsSet);
        Assert.IsTrue(cleared.IsSet);
        Assert.IsNull(cleared.Value);
        Assert.IsTrue(value.IsSet);
        Assert.AreEqual("x", value.Value);
    }

    [Test]
    public void TestOptionalSerializesOnlyWhenSet()
    {
        Assert.AreEqual("{}", Newtonsoft.Json.JsonConvert.SerializeObject(new UpdateTopicRequest()));
        Assert.AreEqual(@"{""description"":null}", Newtonsoft.Json.JsonConvert.SerializeObject(new UpdateTopicRequest { Description = null }));
        Assert.AreEqual(@"{""description"":""d""}", Newtonsoft.Json.JsonConvert.SerializeObject(new UpdateTopicRequest { Description = "d" }));
    }

    [Test]
    public void TestOptionalDeserializesUnsetNullAndValue()
    {
        var parsed = Newtonsoft.Json.JsonConvert.DeserializeObject<UpdateContactRequest>(@"{""first_name"":null,""last_name"":""Doe""}");
        var empty = Newtonsoft.Json.JsonConvert.DeserializeObject<UpdateContactRequest>("{}");

        Assert.IsTrue(parsed.FirstName.IsSet);
        Assert.IsNull(parsed.FirstName.Value);
        Assert.AreEqual("Doe", parsed.LastName.Value);
        Assert.IsFalse(empty.FirstName.IsSet);
    }

    [Test]
    public void TestEveryFreeFormPathValueRejectsDotSegments()
    {
        foreach (string bad in new[] { ".", "..", "", " " })
        {
            Assert.Throws<ArgumentException>(() => _marketing.RemoveContactFromSegment(bad, Id), bad);
            Assert.Throws<ArgumentException>(() => _marketing.UnlinkSegmentForm(Id, bad), bad);
            Assert.Throws<ArgumentException>(() => _marketing.DeleteEvent(bad), bad);
            Assert.Throws<ArgumentException>(() => _marketing.UpdateTemplate(bad, new TemplateRequest()), bad);
            Assert.Throws<ArgumentException>(() => _marketing.DeleteSuppression(bad), bad);
        }
        AssertNoCall();
    }

    [Test]
    public void TestSpacesInPathValuesArePercentEncoded()
    {
        Respond(Obj("event", Id));

        _marketing.GetEvent("plan upgraded");

        AssertCall("GET", "events/plan%20upgraded");
    }

    [Test]
    public void TestApiErrorsArrayIsMappedForTemplateAuthFailures()
    {
        string errorBody = @"{""errors"":[{""code"":401,""details"":""Access token is missing or does not match endpoint username"",""title"":""Invalid Access Token""}]}";
        _mockApiHelper
            .Setup(x => x.CallToAPI(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                                    It.IsAny<string>(), It.IsAny<string>()))
            .Throws(new PauboxApiException(401, "GET", "templates/welcome%20email", errorBody));

        var ex = Assert.Throws<PauboxApiException>(() => _marketing.GetTemplate("welcome email"));

        Assert.AreEqual(401, ex.StatusCode);
        Assert.AreEqual("Invalid Access Token", ex.Name);
        Assert.AreEqual("Access token is missing or does not match endpoint username", ex.Detail);
        Assert.AreEqual("401", ex.ErrorCode);
        Assert.AreEqual("GET templates/:id -> 401", ex.Message);
    }
}
