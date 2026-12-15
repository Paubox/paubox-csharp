using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingContactImportsTest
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

    private static string ImportJson(string status)
    {
        return @"{""object"":""contact_import"",""id"":""" + Id + @""",""status"":""" + status + @""",
            ""file_name"":""contacts.csv"",""on_conflict"":""upsert"",""column_map"":null,""segments"":[],""topics"":[],
            ""trigger_automations"":false,""counts"":{""total"":10,""created"":7,""updated"":2,""skipped"":1,""failed"":0},
            ""failed_rows_url"":null,""failure_reason"":null,
            ""upload"":{""url"":""https://uploads.example.com/abc"",""method"":""PUT"",""headers"":{""Content-Type"":""text/csv""},""expires_at"":""2026-12-15T09:00:00Z""},
            ""created_at"":""2026-12-15T08:00:00Z"",""started_at"":null,""completed_at"":null}";
    }

    [Test]
    public void TestListContactImports()
    {
        Respond(ListOf(ImportJson("completed")));

        MarketingList<ContactImport> result = _marketing.ListContactImports(new ListContactImportsParams { Status = "completed", Limit = 10 });

        AssertCall("GET", "contacts/imports?limit=10&status=completed");
        Assert.AreEqual(7, result.Data[0].Counts.Created);
    }

    [Test]
    public void TestCreateContactImport()
    {
        Respond(ImportJson("awaiting_upload"));

        ContactImport result = _marketing.CreateContactImport(new CreateContactImportRequest
        {
            FileName = "contacts.csv",
            ContentType = "text/csv",
            SizeBytes = 48213
        });

        AssertCall("POST", "contacts/imports");
        JObject body = Body();
        Assert.AreEqual("contacts.csv", (string)body["file_name"]);
        Assert.AreEqual("text/csv", (string)body["content_type"]);
        Assert.AreEqual(48213, (long)body["size_bytes"]);
        Assert.AreEqual("awaiting_upload", result.Status);
        Assert.AreEqual("PUT", result.Upload.Method);
        Assert.AreEqual("text/csv", result.Upload.Headers["Content-Type"]);
    }

    [Test]
    public void TestGetContactImport()
    {
        Respond(ImportJson("in_progress"));

        ContactImport result = _marketing.GetContactImport(Id);

        AssertCall("GET", "contacts/imports/" + Id);
        Assert.AreEqual("in_progress", result.Status);
    }

    [Test]
    public void TestPreviewContactImport()
    {
        Respond(@"{""object"":""contact_import_preview"",""id"":""" + Id + @""",""delimiter"":"","",
            ""headers"":[""Email"",""Plan""],""sample"":[[""jane@example.com"",""pro""]],
            ""suggested_column_map"":{""email"":""Email"",""properties"":{""plan"":{""column"":""Plan"",""type"":""string""}}}}");

        ContactImportPreview result = _marketing.PreviewContactImport(Id);

        AssertCall("GET", "contacts/imports/" + Id + "/preview");
        Assert.AreEqual("Email", result.SuggestedColumnMap.Email);
        Assert.AreEqual("Plan", result.SuggestedColumnMap.Properties["plan"].Column);
        Assert.AreEqual("pro", result.Sample[0][1]);
    }

    [Test]
    public void TestStartContactImport()
    {
        Respond(ImportJson("queued"));

        ContactImport result = _marketing.StartContactImport(Id, new StartContactImportRequest
        {
            ColumnMap = new ContactImportColumnMap
            {
                Email = "Email",
                FirstName = "First name",
                Properties = new Dictionary<string, ContactImportColumn> { ["plan"] = new ContactImportColumn { Column = "Plan" } }
            },
            OnConflict = "upsert"
        });

        AssertCall("POST", "contacts/imports/" + Id + "/start");
        JObject body = Body();
        Assert.AreEqual("Email", (string)body["column_map"]["email"]);
        Assert.AreEqual("First name", (string)body["column_map"]["first_name"]);
        Assert.IsFalse(((JObject)body["column_map"]).ContainsKey("last_name"));
        Assert.AreEqual("Plan", (string)body["column_map"]["properties"]["plan"]["column"]);
        Assert.IsFalse(((JObject)body["column_map"]["properties"]["plan"]).ContainsKey("type"));
        Assert.AreEqual("upsert", (string)body["on_conflict"]);
        Assert.IsFalse(body.ContainsKey("trigger_automations"));
        Assert.AreEqual("queued", result.Status);
    }

    [Test]
    public void TestStartContactImportRequiresColumnMap()
    {
        Assert.Throws<ArgumentNullException>(() => _marketing.StartContactImport(Id, new StartContactImportRequest()));
        AssertNoCall();
    }
}
