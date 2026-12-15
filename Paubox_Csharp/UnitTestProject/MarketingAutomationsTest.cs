using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Paubox;

[TestFixture]
public class MarketingAutomationsTest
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

    private static string AutomationJson()
    {
        return @"{""object"":""automation"",""id"":""" + Id + @""",""name"":""Upgrade follow-up"",""status"":""disabled"",""version"":1,
            ""steps"":[{""key"":""start"",""type"":""trigger"",""config"":{""event_name"":""plan_upgraded""}}],
            ""connections"":[{""from"":""start"",""to"":""wait"",""type"":""default""}],
            ""created_at"":""2026-12-15T08:00:00Z"",""updated_at"":""2026-12-15T08:00:00Z""}";
    }

    [Test]
    public void TestListAutomations()
    {
        Respond(ListOf(AutomationJson()));

        MarketingList<Automation> result = _marketing.ListAutomations(new ListAutomationsParams { Status = "enabled" });

        AssertCall("GET", "automations?status=enabled");
        Assert.AreEqual("Upgrade follow-up", result.Data[0].Name);
    }

    [Test]
    public void TestCreateAutomation()
    {
        Respond(Obj("automation", Id));

        _marketing.CreateAutomation(new AutomationRequest
        {
            Name = "Upgrade follow-up",
            Steps = new List<object>
            {
                new { key = "start", type = "trigger", config = new { event_name = "plan_upgraded" } },
                new { key = "wait", type = "delay", config = new { duration = "1 day" } }
            },
            Connections = new List<AutomationConnection>
            {
                new AutomationConnection { From = "start", To = "wait", Type = "default" }
            }
        });

        AssertCall("POST", "automations");
        JObject body = Body();
        Assert.AreEqual("Upgrade follow-up", (string)body["name"]);
        Assert.AreEqual("plan_upgraded", (string)body["steps"][0]["config"]["event_name"]);
        Assert.AreEqual("1 day", (string)body["steps"][1]["config"]["duration"]);
        Assert.AreEqual("wait", (string)body["connections"][0]["to"]);
        Assert.IsFalse(body.ContainsKey("status"));
    }

    [Test]
    public void TestGetAutomationMetrics()
    {
        Respond(@"{""object"":""metrics"",""start_date"":""2026-12-09T00:00:00Z"",""end_date"":""2026-12-15T23:59:59.999Z"",
            ""metrics"":[""runs_started""],""dimensions"":[],""totals"":{""runs_started"":12}}");

        MarketingMetrics result = _marketing.GetAutomationMetrics(new AutomationMetricsParams
        {
            Metrics = new List<string> { "runs_started" },
            AutomationIds = new List<string> { Id }
        });

        AssertCall("GET", "automations/metrics?metrics=runs_started&automation_id=" + Id);
        Assert.AreEqual(12d, result.Totals["runs_started"]);
    }

    [Test]
    public void TestGetAutomation()
    {
        Respond(AutomationJson());

        Automation result = _marketing.GetAutomation(Id);

        AssertCall("GET", "automations/" + Id);
        Assert.AreEqual(1, result.Version);
        Assert.AreEqual("trigger", (string)result.Steps[0]["type"]);
        Assert.AreEqual("default", result.Connections[0].Type);
    }

    [Test]
    public void TestEnableAutomation()
    {
        Respond(Obj("automation", Id));

        _marketing.UpdateAutomation(Id, new AutomationRequest { Status = "enabled" });

        AssertCall("PATCH", "automations/" + Id);
        Assert.AreEqual(@"{""status"":""enabled""}", _body);
    }

    [Test]
    public void TestDeleteAutomation()
    {
        Respond(Deleted("automation", Id));

        MarketingDeletedResponse result = _marketing.DeleteAutomation(Id);

        AssertCall("DELETE", "automations/" + Id);
        Assert.IsTrue(result.Deleted);
    }

    [Test]
    public void TestDuplicateAutomation()
    {
        Respond(Obj("automation", OtherId));

        MarketingObjectResponse result = _marketing.DuplicateAutomation(Id);

        AssertCall("POST", "automations/" + Id + "/duplicate");
        Assert.AreEqual(OtherId, result.Id);
    }

    [Test]
    public void TestStopAutomationCancellingRuns()
    {
        Respond(@"{""object"":""automation"",""id"":""" + Id + @""",""status"":""disabled""}");

        MarketingStatusResponse result = _marketing.StopAutomation(Id, cancelRuns: true);

        AssertCall("POST", "automations/" + Id + "/stop");
        Assert.AreEqual(@"{""cancel_runs"":true}", _body);
        Assert.AreEqual("disabled", result.Status);
    }

    [Test]
    public void TestStopAutomationWithoutOptions()
    {
        Respond(@"{""object"":""automation"",""id"":""" + Id + @""",""status"":""draining""}");

        _marketing.StopAutomation(Id);

        Assert.AreEqual("{}", _body);
    }

    [Test]
    public void TestListAutomationRuns()
    {
        Respond(ListOf(@"{""object"":""automation_run"",""id"":""" + OtherId + @""",""status"":""running"",""contact_id"":null,
            ""automation_version"":1,""started_at"":null,""completed_at"":null,""created_at"":""2026-12-15T08:00:00Z""}", hasMore: true));

        MarketingList<AutomationRun> result = _marketing.ListAutomationRuns(Id, new ListAutomationRunsParams
        {
            Status = new List<string> { "running", "failed" },
            ContactId = OtherId,
            Limit = 50
        });

        AssertCall("GET", "automations/" + Id + "/runs?limit=50&status=running%2Cfailed&contact_id=" + OtherId);
        Assert.IsTrue(result.HasMore);
        Assert.AreEqual(1, result.Data[0].AutomationVersion);
    }

    [Test]
    public void TestGetAutomationRun()
    {
        Respond(@"{""object"":""automation_run"",""id"":""" + OtherId + @""",""status"":""completed"",""automation_version"":1,
            ""created_at"":""2026-12-15T08:00:00Z"",""steps"":[{""key"":""start"",""type"":""trigger"",""status"":""completed"",
            ""output"":{""ok"":true},""error"":null,""created_at"":""2026-12-15T08:00:00Z""}]}");

        AutomationRun result = _marketing.GetAutomationRun(Id, OtherId);

        AssertCall("GET", "automations/" + Id + "/runs/" + OtherId);
        Assert.AreEqual("completed", result.Steps[0].Status);
        Assert.IsTrue((bool)result.Steps[0].Output["ok"]);
    }

    [Test]
    public void TestRunIdMustBeUuid()
    {
        Assert.Throws<ArgumentException>(() => _marketing.GetAutomationRun(Id, "run-1"));
        AssertNoCall();
    }
}
