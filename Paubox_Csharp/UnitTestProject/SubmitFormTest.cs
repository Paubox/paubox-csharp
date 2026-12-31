using System;
using System.Collections.Generic;
using NUnit.Framework;
using Moq;
using Paubox;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

[TestFixture]
public class SubmitFormTest
{
    private Mock<IAPIHelper> _mockApiHelper;
    private FormsLibrary _formsLibrary;

    private const string FormId = "550e8400-e29b-41d4-a716-446655440000";

    [SetUp]
    public void Setup()
    {
        _mockApiHelper = new Mock<IAPIHelper>();
        _formsLibrary = new FormsLibrary(_mockApiHelper.Object);
    }

    [Test]
    public void TestSubmitFormHappyCaseNoException()
    {
        MockApiResponse("");

        Assert.DoesNotThrow(() => _formsLibrary.SubmitForm(FormId, new Dictionary<string, object>
        {
            ["first_name"] = "Jane",
            ["last_name"] = "Smith",
            ["email"] = "jane@example.com"
        }));
    }

    [Test]
    public void TestSubmitFormPayloadVerification()
    {
        string capturedBody = null;
        _mockApiHelper
            .Setup(x => x.CallToAPI(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                "POST",
                It.IsAny<string>()))
            .Callback<string, string, string, string, string>(
                (baseUrl, uri, auth, verb, body) => { capturedBody = body; })
            .Returns("");

        _formsLibrary.SubmitForm(FormId, new Dictionary<string, object>
        {
            ["first_name"] = "Jane",
            ["email"] = "jane@example.com"
        });

        Assert.IsNotNull(capturedBody);
        var json = JObject.Parse(capturedBody);
        Assert.IsNotNull(json["form_data"]);
        Assert.AreEqual("Jane", json["form_data"]["first_name"].ToString());
        Assert.AreEqual("jane@example.com", json["form_data"]["email"].ToString());
        Assert.IsNull(json["attachments"]);
    }

    [Test]
    public void TestSubmitFormWithAttachments()
    {
        string capturedBody = null;
        _mockApiHelper
            .Setup(x => x.CallToAPI(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                "POST",
                It.IsAny<string>()))
            .Callback<string, string, string, string, string>(
                (baseUrl, uri, auth, verb, body) => { capturedBody = body; })
            .Returns("");

        var attachments = new[]
        {
            new FormAttachment { Name = "consent.pdf", Content = "JVBERi0xLjQ..." }
        };

        _formsLibrary.SubmitForm(FormId, new Dictionary<string, object>
        {
            ["first_name"] = "Jane"
        }, attachments);

        Assert.IsNotNull(capturedBody);
        var json = JObject.Parse(capturedBody);
        Assert.IsNotNull(json["attachments"]);
        Assert.AreEqual(1, json["attachments"].ToObject<JArray>().Count);
        Assert.AreEqual("consent.pdf", json["attachments"][0]["name"].ToString());
        Assert.AreEqual("JVBERi0xLjQ...", json["attachments"][0]["content"].ToString());
    }

    [Test]
    public void TestSubmitFormCallsCorrectUrl()
    {
        string capturedBaseUrl = null;
        string capturedRequestUri = null;

        _mockApiHelper
            .Setup(x => x.CallToAPI(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Callback<string, string, string, string, string>(
                (baseUrl, uri, auth, verb, body) =>
                {
                    capturedBaseUrl = baseUrl;
                    capturedRequestUri = uri;
                })
            .Returns("");

        _formsLibrary.SubmitForm(FormId, new Dictionary<string, object> { ["key"] = "value" });

        Assert.AreEqual("https://api.paubox.com/v1/forms/", capturedBaseUrl);
        Assert.AreEqual($"api/forms/{FormId}/submissions", capturedRequestUri);
    }

    [Test]
    public void TestSubmitFormNullFormDataThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _formsLibrary.SubmitForm(FormId, null));
    }

    [Test]
    public void TestSubmitFormNullFormIdThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _formsLibrary.SubmitForm(null,
            new Dictionary<string, object> { ["key"] = "value" }));
    }

    [Test]
    public void TestSubmitFormEmptyFormIdThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _formsLibrary.SubmitForm("",
            new Dictionary<string, object> { ["key"] = "value" }));
    }

    // Removed TestSubmitFormErrorResponseThrowsPauboxApiException — the old SDK threw on any
    // non-empty response body as a defensive check. In practice the server returns 201 with
    // no body on success and 4xx with a body on error; the 4xx now throws inside APIHelper
    // via IsSuccessStatusCode, and the mock in this file bypasses that layer entirely.

    [Test]
    public void TestSubmitFormPassesNoAuthorizationHeader()
    {
        string capturedAuth = "sentinel";

        _mockApiHelper
            .Setup(x => x.CallToAPI(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Callback<string, string, string, string, string>(
                (baseUrl, uri, auth, verb, body) => { capturedAuth = auth; })
            .Returns("");

        _formsLibrary.SubmitForm(FormId, new Dictionary<string, object> { ["key"] = "value" });

        Assert.IsNull(capturedAuth);
    }

    private const string CaptchaRequired =
        "{\"message\":\"This form needs an hCaptcha check.\",\"code\":\"captcha_required\"}";

    // Answers the first request with the given refusal, and a request with a key as told.
    private List<string> SubmitAgainst(string apiKey, int status, string body, bool keyAccepted,
                                       out PauboxApiException error)
    {
        var sent = new List<string>();
        var bodies = new List<string>();
        var helper = new Mock<IAPIHelper>();
        helper
            .Setup(x => x.CallToAPI(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), "POST", It.IsAny<string>()))
            .Returns<string, string, string, string, string>((baseUrl, uri, auth, verb, requestBody) =>
            {
                sent.Add(auth);
                bodies.Add(requestBody);
                if (auth != null && keyAccepted) return "";
                throw new PauboxApiException(status, verb, uri, body);
            });

        error = null;
        try
        {
            new FormsLibrary(helper.Object, apiKey).SubmitForm(FormId, new Dictionary<string, object> { ["key"] = "value" });
        }
        catch (PauboxApiException e)
        {
            error = e;
        }
        Assert.IsTrue(bodies.TrueForAll(b => b == bodies[0]));
        return sent;
    }

    [Test]
    public void TestSubmitFormSendsKeyOnceFormRequiresCaptcha()
    {
        var sent = SubmitAgainst("test-key", 422, CaptchaRequired, true, out var error);
        Assert.IsNull(error);
        CollectionAssert.AreEqual(new[] { null, "Bearer test-key" }, sent);
    }

    [Test]
    public void TestSubmitFormThrowsWhenKeyCannotAccessCaptchaForm()
    {
        var sent = SubmitAgainst("test-key", 422, CaptchaRequired, false, out var error);
        Assert.AreEqual(2, sent.Count);
        Assert.AreEqual(422, error.StatusCode);
        Assert.AreEqual("captcha_required", error.ErrorCode);
    }

    [TestCase(null, 422, CaptchaRequired)]
    [TestCase(" ", 422, CaptchaRequired)]
    [TestCase("test-key", 422, "{\"message\":\"x\",\"code\":\"captcha_failed\"}")]
    [TestCase("test-key", 422, "not json")]
    [TestCase("test-key", 404, CaptchaRequired)]
    [TestCase("test-key", 500, "")]
    public void TestSubmitFormDoesNotSendKeyOtherwise(string apiKey, int status, string body)
    {
        var sent = SubmitAgainst(apiKey, status, body, true, out var error);
        CollectionAssert.AreEqual(new string[] { null }, sent);
        Assert.AreEqual(status, error.StatusCode);
    }

    // ------------------------------------------------------------
    // Helper methods

    private void MockApiResponse(string response)
    {
        _mockApiHelper
            .Setup(x => x.CallToAPI(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                "POST",
                It.IsAny<string>()))
            .Returns(response);
    }
}
