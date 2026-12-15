using NUnit.Framework;
using Paubox;

[TestFixture]
public class PauboxApiExceptionTest
{
    [Test]
    public void ExposesStatusVerbEndpointAndBody()
    {
        var ex = new PauboxApiException(403, "GET", "api/forms?customer_id=20147", "{\"error\":\"forbidden\"}");

        Assert.AreEqual(403, ex.StatusCode);
        Assert.AreEqual("GET", ex.Verb);
        Assert.AreEqual("api/forms?customer_id=20147", ex.Endpoint);
        Assert.AreEqual("{\"error\":\"forbidden\"}", ex.Body);
    }

    [Test]
    public void MessageIsVerbEndpointAndStatusOnly()
    {
        // Body content — potentially submitter-supplied — must NOT land in Message,
        // which structured loggers and error reporters (Sentry/App Insights/etc.)
        // capture by default. Keeping the body on a dedicated property makes it opt-in.
        string body = "{\"submitter_email\":\"patient@example.com\",\"error\":\"forbidden\"}";
        var ex = new PauboxApiException(403, "GET", "api/forms/stats", body);

        Assert.AreEqual("GET api/forms/stats -> 403", ex.Message);
        StringAssert.DoesNotContain("patient@example.com", ex.Message);
        StringAssert.DoesNotContain("error", ex.Message);
    }

    [Test]
    public void NameComesFromTheErrorEnvelope()
    {
        var ex = new PauboxApiException(422, "POST", "contacts",
            "{\"statusCode\":422,\"name\":\"validation_error\",\"message\":\"`email`: is required\"}");

        Assert.AreEqual("validation_error", ex.Name);
        Assert.AreEqual("POST contacts -> 422", ex.Message);
    }

    [Test]
    public void NameIsNullWhenTheBodyHasNone()
    {
        Assert.IsNull(new PauboxApiException(403, "GET", "api/forms", "{\"error\":\"forbidden\"}").Name);
        Assert.IsNull(new PauboxApiException(502, "GET", "contacts", "<html>Bad Gateway</html>").Name);
        Assert.IsNull(new PauboxApiException(500, "GET", "contacts", "").Name);
        Assert.IsNull(new PauboxApiException(500, "GET", "contacts", null).Name);
        Assert.IsNull(new PauboxApiException(500, "GET", "contacts", "[1,2]").Name);
    }

    [Test]
    public void MarketingErrorBodyMapsNameAndDetail()
    {
        var ex = new PauboxApiException(403, "GET", "contacts",
            "{\"statusCode\":403,\"name\":\"invalid_api_key\",\"message\":\"API key is invalid\"}");

        Assert.AreEqual("invalid_api_key", ex.Name);
        Assert.AreEqual("API key is invalid", ex.Detail);
        Assert.IsNull(ex.ErrorCode);
    }

    [Test]
    public void EmailApiErrorsArrayFallsBackToTitleDetailsAndCode()
    {
        var ex = new PauboxApiException(401, "GET", "templates",
            "{\"errors\":[{\"code\":401,\"details\":\"Access token is missing or does not match endpoint username\",\"title\":\"Invalid Access Token\"}]}");

        Assert.AreEqual(401, ex.StatusCode);
        Assert.AreEqual("Invalid Access Token", ex.Name);
        Assert.AreEqual("Access token is missing or does not match endpoint username", ex.Detail);
        Assert.AreEqual("401", ex.ErrorCode);
        Assert.AreEqual("GET templates -> 401", ex.Message);
    }

    [Test]
    public void ErrorFieldsAreNullForUnrecognisedBodies()
    {
        foreach (string body in new[] { "{\"errors\":[]}", "{\"errors\":\"x\"}", "{\"errors\":[\"x\"]}", "{\"error\":\"forbidden\"}", "<html></html>", "", null })
        {
            var ex = new PauboxApiException(401, "GET", "suppressions", body);
            Assert.IsNull(ex.Name, body);
            Assert.IsNull(ex.Detail, body);
            Assert.IsNull(ex.ErrorCode, body);
        }
    }

    [Test]
    public void MessageRedactsPathIdsAndQuery()
    {
        var ex = new PauboxApiException(404, "DELETE", "contacts/patient%40example.com/segments/0193b6a2-7c1e-7d4a-9f00-000000000001", "{}");

        Assert.AreEqual("DELETE contacts/:id/segments/:id -> 404", ex.Message);
        StringAssert.DoesNotContain("patient", ex.Message);
        Assert.AreEqual("contacts/patient%40example.com/segments/0193b6a2-7c1e-7d4a-9f00-000000000001", ex.Endpoint);
    }

    [Test]
    public void MessageDropsTheQueryString()
    {
        var ex = new PauboxApiException(403, "GET", "broadcasts/0193b6a2-7c1e-7d4a-9f00-000000000001/recipients?type=opened&email=patient%40example.com", "{}");

        Assert.AreEqual("GET broadcasts/:id/recipients -> 403", ex.Message);
        Assert.AreEqual("GET api/forms -> 403", new PauboxApiException(403, "GET", "api/forms?customer_id=20147", "{}").Message);
        Assert.AreEqual("GET suppressions/:id -> 404", new PauboxApiException(404, "GET", "suppressions/jane%40example.com", "{}").Message);
        Assert.AreEqual("GET contact-properties -> 500", new PauboxApiException(500, "GET", "contact-properties", "{}").Message);
    }
}
