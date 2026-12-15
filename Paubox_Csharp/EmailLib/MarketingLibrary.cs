using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

namespace Paubox
{
    public class MarketingLibrary : IMarketingLibrary
    {
        private readonly string _apiKey;
        private readonly string _apiBaseURL;
        private readonly IAPIHelper _apiHelper;

        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            DateParseHandling = DateParseHandling.None
        };

        public MarketingLibrary(string apiKey) : this(apiKey, new APIHelper())
        {
        }

        public MarketingLibrary(string apiKey, IAPIHelper apiHelper)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("API key cannot be null or empty", nameof(apiKey));

            _apiKey = apiKey;
            _apiBaseURL = "https://api.paubox.com/v1/email/";
            _apiHelper = apiHelper ?? throw new ArgumentNullException(nameof(apiHelper));
        }

        public MarketingLibrary(IConfiguration configuration) : this(configuration, new APIHelper())
        {
        }

        public MarketingLibrary(IConfiguration configuration, IAPIHelper apiHelper)
        {
            if (configuration == null)
                throw new ArgumentNullException(nameof(configuration));

            var apiKey = configuration["APIKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("APIKey not found in configuration", nameof(configuration));

            _apiKey = apiKey;
            _apiBaseURL = "https://api.paubox.com/v1/email/";
            _apiHelper = apiHelper ?? throw new ArgumentNullException(nameof(apiHelper));
        }

        public MarketingList<Contact> ListContacts(ListContactsParams parameters = null)
        {
            return Get<MarketingList<Contact>>(WithQuery("contacts", q => parameters?.AddQuery(q)));
        }

        public CreateContactResponse CreateContact(CreateContactRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Email, "Email");
            return Send<CreateContactResponse>("POST", "contacts", request);
        }

        public Contact GetContact(string contact)
        {
            return Get<Contact>("contacts/" + PathValue(contact, nameof(contact)));
        }

        public MarketingObjectResponse UpdateContact(string contact, UpdateContactRequest request)
        {
            Require(request, nameof(request));
            return Send<MarketingObjectResponse>("PATCH", "contacts/" + PathValue(contact, nameof(contact)), request);
        }

        public DeleteContactResponse DeleteContact(string contact)
        {
            return Send<DeleteContactResponse>("DELETE", "contacts/" + PathValue(contact, nameof(contact)), null);
        }

        public MarketingObjectResponse RestoreContact(string contact)
        {
            return Send<MarketingObjectResponse>("POST", "contacts/" + PathValue(contact, nameof(contact)) + "/restore", null);
        }

        public MarketingList<ContactSegment> ListContactSegments(string contact, MarketingListParams parameters = null)
        {
            string path = "contacts/" + PathValue(contact, nameof(contact)) + "/segments";
            return Get<MarketingList<ContactSegment>>(WithQuery(path, q => parameters?.AddQuery(q)));
        }

        public MarketingObjectResponse AddContactToSegment(string contact, string segmentId)
        {
            string path = "contacts/" + PathValue(contact, nameof(contact)) + "/segments/" + Uuid(segmentId, nameof(segmentId));
            return Send<MarketingObjectResponse>("POST", path, null);
        }

        public MarketingDeletedResponse RemoveContactFromSegment(string contact, string segmentId)
        {
            string path = "contacts/" + PathValue(contact, nameof(contact)) + "/segments/" + Uuid(segmentId, nameof(segmentId));
            return Send<MarketingDeletedResponse>("DELETE", path, null);
        }

        public MarketingList<ContactTopic> ListContactTopics(string contact, MarketingListParams parameters = null)
        {
            string path = "contacts/" + PathValue(contact, nameof(contact)) + "/topics";
            return Get<MarketingList<ContactTopic>>(WithQuery(path, q => parameters?.AddQuery(q)));
        }

        public MarketingObjectResponse UpdateContactTopics(string contact, List<TopicSubscription> topics)
        {
            if (topics == null || topics.Count == 0)
                throw new ArgumentException("topics cannot be null or empty", nameof(topics));
            string path = "contacts/" + PathValue(contact, nameof(contact)) + "/topics";
            return Send<MarketingObjectResponse>("PATCH", path, new { topics });
        }

        public MarketingList<ContactActivity> ListContactActivity(string contact, ListContactActivityParams parameters = null)
        {
            string path = "contacts/" + PathValue(contact, nameof(contact)) + "/activity";
            return Get<MarketingList<ContactActivity>>(WithQuery(path, q => parameters?.AddQuery(q)));
        }

        public ContactEngagement GetContactEngagement(string contact)
        {
            return Get<ContactEngagement>("contacts/" + PathValue(contact, nameof(contact)) + "/engagement");
        }

        public MarketingList<ConsentRecord> ListContactConsentHistory(string contact, MarketingListParams parameters = null)
        {
            string path = "contacts/" + PathValue(contact, nameof(contact)) + "/consent-history";
            return Get<MarketingList<ConsentRecord>>(WithQuery(path, q => parameters?.AddQuery(q)));
        }

        public MarketingList<ContactProperty> ListContactProperties(MarketingListParams parameters = null)
        {
            return Get<MarketingList<ContactProperty>>(WithQuery("contact-properties", q => parameters?.AddQuery(q)));
        }

        public MarketingObjectResponse CreateContactProperty(CreateContactPropertyRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Key, "Key");
            RequireText(request.Type, "Type");
            return Send<MarketingObjectResponse>("POST", "contact-properties", request);
        }

        public ContactProperty GetContactProperty(string id)
        {
            return Get<ContactProperty>("contact-properties/" + Uuid(id, nameof(id)));
        }

        public MarketingObjectResponse UpdateContactProperty(string id, UpdateContactPropertyRequest request)
        {
            Require(request, nameof(request));
            return Send<MarketingObjectResponse>("PATCH", "contact-properties/" + Uuid(id, nameof(id)), request);
        }

        public MarketingDeletedResponse DeleteContactProperty(string id)
        {
            return Send<MarketingDeletedResponse>("DELETE", "contact-properties/" + Uuid(id, nameof(id)), null);
        }

        public MarketingList<ContactImport> ListContactImports(ListContactImportsParams parameters = null)
        {
            return Get<MarketingList<ContactImport>>(WithQuery("contacts/imports", q => parameters?.AddQuery(q)));
        }

        public ContactImport CreateContactImport(CreateContactImportRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.FileName, "FileName");
            RequireText(request.ContentType, "ContentType");
            return Send<ContactImport>("POST", "contacts/imports", request);
        }

        public ContactImport GetContactImport(string id)
        {
            return Get<ContactImport>("contacts/imports/" + Uuid(id, nameof(id)));
        }

        public ContactImportPreview PreviewContactImport(string id)
        {
            return Get<ContactImportPreview>("contacts/imports/" + Uuid(id, nameof(id)) + "/preview");
        }

        public ContactImport StartContactImport(string id, StartContactImportRequest request)
        {
            Require(request, nameof(request));
            Require(request.ColumnMap, "ColumnMap");
            return Send<ContactImport>("POST", "contacts/imports/" + Uuid(id, nameof(id)) + "/start", request);
        }

        public MarketingList<Segment> ListSegments(ListSegmentsParams parameters = null)
        {
            return Get<MarketingList<Segment>>(WithQuery("segments", q => parameters?.AddQuery(q)));
        }

        public CreateSegmentResponse CreateSegment(SegmentRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Name, "Name");
            return Send<CreateSegmentResponse>("POST", "segments", request);
        }

        public SegmentPreview PreviewSegment(object filter)
        {
            Require(filter, nameof(filter));
            return Send<SegmentPreview>("POST", "segments/preview", new { filter });
        }

        public MarketingMetrics GetSegmentMetrics(SegmentMetricsParams parameters = null)
        {
            return Get<MarketingMetrics>(WithQuery("segments/metrics", q => parameters?.AddQuery(q)));
        }

        public Segment GetSegment(string id)
        {
            return Get<Segment>("segments/" + Uuid(id, nameof(id)));
        }

        public MarketingObjectResponse UpdateSegment(string id, SegmentRequest request)
        {
            Require(request, nameof(request));
            return Send<MarketingObjectResponse>("PATCH", "segments/" + Uuid(id, nameof(id)), request);
        }

        public MarketingDeletedResponse DeleteSegment(string id)
        {
            return Send<MarketingDeletedResponse>("DELETE", "segments/" + Uuid(id, nameof(id)), null);
        }

        public MarketingList<Contact> ListSegmentContacts(string id, MarketingListParams parameters = null)
        {
            string path = "segments/" + Uuid(id, nameof(id)) + "/contacts";
            return Get<MarketingList<Contact>>(WithQuery(path, q => parameters?.AddQuery(q)));
        }

        public MarketingObjectResponse LinkSegmentForm(string id, string formId)
        {
            RequireText(formId, nameof(formId));
            return Send<MarketingObjectResponse>("POST", "segments/" + Uuid(id, nameof(id)) + "/forms", new { form_id = formId });
        }

        public MarketingObjectResponse UnlinkSegmentForm(string id, string formId)
        {
            string path = "segments/" + Uuid(id, nameof(id)) + "/forms/" + PathValue(formId, nameof(formId));
            return Send<MarketingObjectResponse>("DELETE", path, null);
        }

        public MarketingList<Topic> ListTopics(MarketingListParams parameters = null)
        {
            return Get<MarketingList<Topic>>(WithQuery("topics", q => parameters?.AddQuery(q)));
        }

        public MarketingObjectResponse CreateTopic(CreateTopicRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Name, "Name");
            RequireText(request.DefaultSubscription, "DefaultSubscription");
            return Send<MarketingObjectResponse>("POST", "topics", request);
        }

        public Topic GetTopic(string id)
        {
            return Get<Topic>("topics/" + Uuid(id, nameof(id)));
        }

        public MarketingObjectResponse UpdateTopic(string id, UpdateTopicRequest request)
        {
            Require(request, nameof(request));
            return Send<MarketingObjectResponse>("PATCH", "topics/" + Uuid(id, nameof(id)), request);
        }

        public MarketingDeletedResponse DeleteTopic(string id)
        {
            return Send<MarketingDeletedResponse>("DELETE", "topics/" + Uuid(id, nameof(id)), null);
        }

        public MarketingList<EventDefinition> ListEvents(ListEventsParams parameters = null)
        {
            return Get<MarketingList<EventDefinition>>(WithQuery("events", q => parameters?.AddQuery(q)));
        }

        public MarketingObjectResponse CreateEvent(CreateEventRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Name, "Name");
            return Send<MarketingObjectResponse>("POST", "events", request);
        }

        public SendEventResponse SendEvent(SendEventRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Event, "Event");
            return Send<SendEventResponse>("POST", "events/send", request);
        }

        public EventDefinition GetEvent(string idOrName)
        {
            return Get<EventDefinition>("events/" + PathValue(idOrName, nameof(idOrName)));
        }

        public MarketingObjectResponse UpdateEvent(string idOrName, object schema)
        {
            return Send<MarketingObjectResponse>("PATCH", "events/" + PathValue(idOrName, nameof(idOrName)), new { schema });
        }

        public MarketingDeletedResponse DeleteEvent(string idOrName)
        {
            return Send<MarketingDeletedResponse>("DELETE", "events/" + PathValue(idOrName, nameof(idOrName)), null);
        }

        public MarketingList<Broadcast> ListBroadcasts(ListBroadcastsParams parameters = null)
        {
            return Get<MarketingList<Broadcast>>(WithQuery("broadcasts", q => parameters?.AddQuery(q)));
        }

        public MarketingObjectResponse CreateBroadcast(BroadcastRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.SegmentId, "SegmentId");
            RequireText(request.From, "From");
            RequireText(request.Subject, "Subject");
            return Send<MarketingObjectResponse>("POST", "broadcasts", request);
        }

        public MarketingMetrics GetBroadcastMetrics(BroadcastMetricsParams parameters = null)
        {
            return Get<MarketingMetrics>(WithQuery("broadcasts/metrics", q => parameters?.AddQuery(q)));
        }

        public Broadcast GetBroadcast(string id)
        {
            return Get<Broadcast>("broadcasts/" + Uuid(id, nameof(id)));
        }

        public MarketingObjectResponse UpdateBroadcast(string id, BroadcastRequest request)
        {
            Require(request, nameof(request));
            return Send<MarketingObjectResponse>("PATCH", "broadcasts/" + Uuid(id, nameof(id)), request);
        }

        public MarketingDeletedResponse DeleteBroadcast(string id)
        {
            return Send<MarketingDeletedResponse>("DELETE", "broadcasts/" + Uuid(id, nameof(id)), null);
        }

        public MarketingObjectResponse DuplicateBroadcast(string id)
        {
            return Send<MarketingObjectResponse>("POST", "broadcasts/" + Uuid(id, nameof(id)) + "/duplicate", null);
        }

        public BroadcastAudience GetBroadcastAudience(string id)
        {
            return Get<BroadcastAudience>("broadcasts/" + Uuid(id, nameof(id)) + "/audience");
        }

        public RenderedEmail PreviewBroadcast(string id, PreviewBroadcastRequest request = null)
        {
            return Send<RenderedEmail>("POST", "broadcasts/" + Uuid(id, nameof(id)) + "/preview", request);
        }

        public MarketingList<TestSendResult> TestBroadcast(string id, TestBroadcastRequest request)
        {
            Require(request, nameof(request));
            if (request.To == null || request.To.Count == 0)
                throw new ArgumentException("To cannot be null or empty", nameof(request));
            return Send<MarketingList<TestSendResult>>("POST", "broadcasts/" + Uuid(id, nameof(id)) + "/test", request);
        }

        public MarketingStatusResponse SendBroadcast(string id, SendBroadcastRequest request = null)
        {
            return Send<MarketingStatusResponse>("POST", "broadcasts/" + Uuid(id, nameof(id)) + "/send", request);
        }

        public MarketingStatusResponse CancelBroadcast(string id)
        {
            return Send<MarketingStatusResponse>("POST", "broadcasts/" + Uuid(id, nameof(id)) + "/cancel", null);
        }

        public MarketingList<BroadcastRecipient> ListBroadcastRecipients(string id, ListBroadcastRecipientsParams parameters = null)
        {
            string path = "broadcasts/" + Uuid(id, nameof(id)) + "/recipients";
            return Get<MarketingList<BroadcastRecipient>>(WithQuery(path, q => parameters?.AddQuery(q)));
        }

        public MarketingList<ClickedLink> ListBroadcastClickedLinks(string id, MarketingListParams parameters = null)
        {
            string path = "broadcasts/" + Uuid(id, nameof(id)) + "/clicked-links";
            return Get<MarketingList<ClickedLink>>(WithQuery(path, q => parameters?.AddQuery(q)));
        }

        public MarketingList<Automation> ListAutomations(ListAutomationsParams parameters = null)
        {
            return Get<MarketingList<Automation>>(WithQuery("automations", q => parameters?.AddQuery(q)));
        }

        public MarketingObjectResponse CreateAutomation(AutomationRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Name, "Name");
            return Send<MarketingObjectResponse>("POST", "automations", request);
        }

        public MarketingMetrics GetAutomationMetrics(AutomationMetricsParams parameters = null)
        {
            return Get<MarketingMetrics>(WithQuery("automations/metrics", q => parameters?.AddQuery(q)));
        }

        public Automation GetAutomation(string id)
        {
            return Get<Automation>("automations/" + Uuid(id, nameof(id)));
        }

        public MarketingObjectResponse UpdateAutomation(string id, AutomationRequest request)
        {
            Require(request, nameof(request));
            return Send<MarketingObjectResponse>("PATCH", "automations/" + Uuid(id, nameof(id)), request);
        }

        public MarketingDeletedResponse DeleteAutomation(string id)
        {
            return Send<MarketingDeletedResponse>("DELETE", "automations/" + Uuid(id, nameof(id)), null);
        }

        public MarketingObjectResponse DuplicateAutomation(string id)
        {
            return Send<MarketingObjectResponse>("POST", "automations/" + Uuid(id, nameof(id)) + "/duplicate", null);
        }

        public MarketingStatusResponse StopAutomation(string id, bool? cancelRuns = null)
        {
            object body = cancelRuns.HasValue ? new { cancel_runs = cancelRuns.Value } : null;
            return Send<MarketingStatusResponse>("POST", "automations/" + Uuid(id, nameof(id)) + "/stop", body);
        }

        public MarketingList<AutomationRun> ListAutomationRuns(string id, ListAutomationRunsParams parameters = null)
        {
            string path = "automations/" + Uuid(id, nameof(id)) + "/runs";
            return Get<MarketingList<AutomationRun>>(WithQuery(path, q => parameters?.AddQuery(q)));
        }

        public AutomationRun GetAutomationRun(string id, string runId)
        {
            return Get<AutomationRun>("automations/" + Uuid(id, nameof(id)) + "/runs/" + Uuid(runId, nameof(runId)));
        }

        public MarketingList<Export> ListExports(MarketingListParams parameters = null)
        {
            return Get<MarketingList<Export>>(WithQuery("exports", q => parameters?.AddQuery(q)));
        }

        public Export CreateExport(CreateExportRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Type, "Type");
            return Send<Export>("POST", "exports", request);
        }

        public Export GetExport(string id)
        {
            return Get<Export>("exports/" + Uuid(id, nameof(id)));
        }

        public MarketingList<AuditEntry> ListAuditLog(ListAuditLogParams parameters = null)
        {
            return Get<MarketingList<AuditEntry>>(WithQuery("audit-log", q => parameters?.AddQuery(q)));
        }

        public MarketingSettings GetSettings()
        {
            return Get<MarketingSettings>("settings");
        }

        public MarketingSettings UpdateSettings(MarketingSettings settings)
        {
            Require(settings, nameof(settings));
            var body = new MarketingSettings
            {
                Business = settings.Business,
                Sending = settings.Sending,
                UnsubscribePage = settings.UnsubscribePage == null ? null : new UnsubscribePageSettings
                {
                    PrimaryColor = settings.UnsubscribePage.PrimaryColor,
                    TextColor = settings.UnsubscribePage.TextColor,
                    BackgroundColor = settings.UnsubscribePage.BackgroundColor,
                    Title = settings.UnsubscribePage.Title,
                    Description = settings.UnsubscribePage.Description
                },
                AutoPause = settings.AutoPause
            };
            return Send<MarketingSettings>("PATCH", "settings", body);
        }

        public MarketingList<Template> ListTemplates(ListTemplatesParams parameters = null)
        {
            return Get<MarketingList<Template>>(WithQuery("templates", q => parameters?.AddQuery(q)));
        }

        public Template CreateTemplate(TemplateRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Name, "Name");
            RequireText(request.Html, "Html");
            return Send<Template>("POST", "templates", request);
        }

        public Template GetTemplate(string idOrAlias)
        {
            return Get<Template>("templates/" + PathValue(idOrAlias, nameof(idOrAlias)));
        }

        public Template UpdateTemplate(string idOrAlias, TemplateRequest request)
        {
            Require(request, nameof(request));
            return Send<Template>("PATCH", "templates/" + PathValue(idOrAlias, nameof(idOrAlias)), request);
        }

        public MarketingDeletedResponse DeleteTemplate(string idOrAlias)
        {
            return Send<MarketingDeletedResponse>("DELETE", "templates/" + PathValue(idOrAlias, nameof(idOrAlias)), null);
        }

        public Template PublishTemplate(string idOrAlias)
        {
            return Send<Template>("POST", "templates/" + PathValue(idOrAlias, nameof(idOrAlias)) + "/publish", null);
        }

        public Template DuplicateTemplate(string idOrAlias)
        {
            return Send<Template>("POST", "templates/" + PathValue(idOrAlias, nameof(idOrAlias)) + "/duplicate", null);
        }

        public RenderedEmail RenderTemplate(string idOrAlias, RenderTemplateRequest request = null)
        {
            return Send<RenderedEmail>("POST", "templates/" + PathValue(idOrAlias, nameof(idOrAlias)) + "/render", request);
        }

        public Template RevertTemplate(string idOrAlias, string versionId)
        {
            string path = "templates/" + PathValue(idOrAlias, nameof(idOrAlias)) + "/revert";
            return Send<Template>("POST", path, new { version_id = Uuid(versionId, nameof(versionId)) });
        }

        public MarketingList<TemplateVersion> ListTemplateVersions(string idOrAlias, MarketingListParams parameters = null)
        {
            string path = "templates/" + PathValue(idOrAlias, nameof(idOrAlias)) + "/versions";
            return Get<MarketingList<TemplateVersion>>(WithQuery(path, q => parameters?.AddQuery(q)));
        }

        public TemplateVersion GetTemplateVersion(string idOrAlias, string versionId)
        {
            string path = "templates/" + PathValue(idOrAlias, nameof(idOrAlias)) + "/versions/" + Uuid(versionId, nameof(versionId));
            return Get<TemplateVersion>(path);
        }

        public MarketingList<TemplateFolder> ListTemplateFolders(MarketingListParams parameters = null)
        {
            return Get<MarketingList<TemplateFolder>>(WithQuery("template-folders", q => parameters?.AddQuery(q)));
        }

        public TemplateFolder CreateTemplateFolder(string name)
        {
            RequireText(name, nameof(name));
            return Send<TemplateFolder>("POST", "template-folders", new { name });
        }

        public TemplateFolder GetTemplateFolder(string id)
        {
            return Get<TemplateFolder>("template-folders/" + Uuid(id, nameof(id)));
        }

        public TemplateFolder UpdateTemplateFolder(string id, string name)
        {
            RequireText(name, nameof(name));
            return Send<TemplateFolder>("PATCH", "template-folders/" + Uuid(id, nameof(id)), new { name });
        }

        public MarketingDeletedResponse DeleteTemplateFolder(string id)
        {
            return Send<MarketingDeletedResponse>("DELETE", "template-folders/" + Uuid(id, nameof(id)), null);
        }

        public MarketingList<Suppression> ListSuppressions(ListSuppressionsParams parameters = null)
        {
            return Get<MarketingList<Suppression>>(WithQuery("suppressions", q => parameters?.AddQuery(q)));
        }

        public Suppression CreateSuppression(CreateSuppressionRequest request)
        {
            Require(request, nameof(request));
            RequireText(request.Email, "Email");
            return Send<Suppression>("POST", "suppressions", request);
        }

        public Suppression GetSuppression(string idOrEmail)
        {
            return Get<Suppression>("suppressions/" + PathValue(idOrEmail, nameof(idOrEmail)));
        }

        public MarketingDeletedResponse DeleteSuppression(string idOrEmail)
        {
            return Send<MarketingDeletedResponse>("DELETE", "suppressions/" + PathValue(idOrEmail, nameof(idOrEmail)), null);
        }

        public MarketingList<MarketingObjectResponse> AddSuppressions(List<string> emails)
        {
            if (emails == null || emails.Count == 0)
                throw new ArgumentException("emails cannot be null or empty", nameof(emails));
            return Send<MarketingList<MarketingObjectResponse>>("POST", "suppressions/batch/add", new { emails });
        }

        public MarketingList<MarketingDeletedResponse> RemoveSuppressions(RemoveSuppressionsRequest request)
        {
            Require(request, nameof(request));
            bool hasEmails = request.Emails != null && request.Emails.Count > 0;
            bool hasIds = request.Ids != null && request.Ids.Count > 0;
            if (hasEmails == hasIds)
                throw new ArgumentException("Set exactly one of Emails or Ids", nameof(request));
            return Send<MarketingList<MarketingDeletedResponse>>("POST", "suppressions/batch/remove", request);
        }

        private T Get<T>(string requestURI) where T : class
        {
            string response = _apiHelper.CallToAPI(_apiBaseURL, requestURI, GetAuthorizationHeader(), "GET");
            return Deserialize<T>(response, "GET", requestURI);
        }

        private T Send<T>(string verb, string requestURI, object body) where T : class
        {
            string response;
            if (verb == "DELETE")
                response = _apiHelper.CallToAPI(_apiBaseURL, requestURI, GetAuthorizationHeader(), verb);
            else
            {
                string requestBody = body == null ? "{}" : JsonConvert.SerializeObject(body, JsonSettings);
                response = _apiHelper.CallToAPI(_apiBaseURL, requestURI, GetAuthorizationHeader(), verb, requestBody);
            }
            return Deserialize<T>(response, verb, requestURI);
        }

        private static T Deserialize<T>(string response, string verb, string endpoint) where T : class
        {
            T parsed = JsonConvert.DeserializeObject<T>(response ?? string.Empty, JsonSettings);
            if (parsed == null)
                throw new PauboxApiException(200, verb, endpoint, response);
            return parsed;
        }

        private static string WithQuery(string path, Action<List<KeyValuePair<string, string>>> addParams)
        {
            var query = new List<KeyValuePair<string, string>>();
            addParams(query);
            if (query.Count == 0)
                return path;
            return path + "?" + string.Join("&", query.Select(p => p.Key + "=" + Uri.EscapeDataString(p.Value)));
        }

        private static string Uuid(string value, string paramName)
        {
            RequireText(value, paramName);
            if (!Guid.TryParse(value, out _))
                throw new ArgumentException(paramName + " must be a valid UUID; got: " + value, paramName);
            return value;
        }

        private static string PathValue(string value, string paramName)
        {
            RequireText(value, paramName);
            if (value == "." || value == "..")
                throw new ArgumentException(paramName + " is not a valid path value", paramName);
            return Uri.EscapeDataString(value);
        }

        private static void Require(object value, string paramName)
        {
            if (value == null)
                throw new ArgumentNullException(paramName);
        }

        private static void RequireText(string value, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException(paramName + " cannot be null or empty", paramName);
        }

        private string GetAuthorizationHeader()
        {
            return string.Format("Token token={0}", _apiKey);
        }
    }
}
