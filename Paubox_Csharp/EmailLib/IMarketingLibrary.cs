using System.Collections.Generic;

namespace Paubox
{
    public interface IMarketingLibrary
    {
        MarketingList<Contact> ListContacts(ListContactsParams parameters = null);
        CreateContactResponse CreateContact(CreateContactRequest request);
        Contact GetContact(string contact);
        MarketingObjectResponse UpdateContact(string contact, UpdateContactRequest request);
        DeleteContactResponse DeleteContact(string contact);
        MarketingObjectResponse RestoreContact(string contact);
        MarketingList<ContactSegment> ListContactSegments(string contact, MarketingListParams parameters = null);
        MarketingObjectResponse AddContactToSegment(string contact, string segmentId);
        MarketingDeletedResponse RemoveContactFromSegment(string contact, string segmentId);
        MarketingList<ContactTopic> ListContactTopics(string contact, MarketingListParams parameters = null);
        MarketingObjectResponse UpdateContactTopics(string contact, List<TopicSubscription> topics);
        MarketingList<ContactActivity> ListContactActivity(string contact, ListContactActivityParams parameters = null);
        ContactEngagement GetContactEngagement(string contact);
        MarketingList<ConsentRecord> ListContactConsentHistory(string contact, MarketingListParams parameters = null);

        MarketingList<ContactProperty> ListContactProperties(MarketingListParams parameters = null);
        MarketingObjectResponse CreateContactProperty(CreateContactPropertyRequest request);
        ContactProperty GetContactProperty(string id);
        MarketingObjectResponse UpdateContactProperty(string id, UpdateContactPropertyRequest request);
        MarketingDeletedResponse DeleteContactProperty(string id);

        MarketingList<ContactImport> ListContactImports(ListContactImportsParams parameters = null);
        ContactImport CreateContactImport(CreateContactImportRequest request);
        ContactImport GetContactImport(string id);
        ContactImportPreview PreviewContactImport(string id);
        ContactImport StartContactImport(string id, StartContactImportRequest request);

        MarketingList<Segment> ListSegments(ListSegmentsParams parameters = null);
        CreateSegmentResponse CreateSegment(SegmentRequest request);
        SegmentPreview PreviewSegment(object filter);
        MarketingMetrics GetSegmentMetrics(SegmentMetricsParams parameters = null);
        Segment GetSegment(string id);
        MarketingObjectResponse UpdateSegment(string id, SegmentRequest request);
        MarketingDeletedResponse DeleteSegment(string id);
        MarketingList<Contact> ListSegmentContacts(string id, MarketingListParams parameters = null);
        MarketingObjectResponse LinkSegmentForm(string id, string formId);
        MarketingObjectResponse UnlinkSegmentForm(string id, string formId);

        MarketingList<Topic> ListTopics(MarketingListParams parameters = null);
        MarketingObjectResponse CreateTopic(CreateTopicRequest request);
        Topic GetTopic(string id);
        MarketingObjectResponse UpdateTopic(string id, UpdateTopicRequest request);
        MarketingDeletedResponse DeleteTopic(string id);

        MarketingList<EventDefinition> ListEvents(ListEventsParams parameters = null);
        MarketingObjectResponse CreateEvent(CreateEventRequest request);
        SendEventResponse SendEvent(SendEventRequest request);
        EventDefinition GetEvent(string idOrName);
        MarketingObjectResponse UpdateEvent(string idOrName, object schema);
        MarketingDeletedResponse DeleteEvent(string idOrName);

        MarketingList<Broadcast> ListBroadcasts(ListBroadcastsParams parameters = null);
        MarketingObjectResponse CreateBroadcast(BroadcastRequest request);
        MarketingMetrics GetBroadcastMetrics(BroadcastMetricsParams parameters = null);
        Broadcast GetBroadcast(string id);
        MarketingObjectResponse UpdateBroadcast(string id, BroadcastRequest request);
        MarketingDeletedResponse DeleteBroadcast(string id);
        MarketingObjectResponse DuplicateBroadcast(string id);
        BroadcastAudience GetBroadcastAudience(string id);
        RenderedEmail PreviewBroadcast(string id, PreviewBroadcastRequest request = null);
        MarketingList<TestSendResult> TestBroadcast(string id, TestBroadcastRequest request);
        MarketingStatusResponse SendBroadcast(string id, SendBroadcastRequest request = null);
        MarketingStatusResponse CancelBroadcast(string id);
        MarketingList<BroadcastRecipient> ListBroadcastRecipients(string id, string type, ListBroadcastRecipientsParams parameters = null);
        MarketingList<ClickedLink> ListBroadcastClickedLinks(string id, MarketingListParams parameters = null);

        MarketingList<Automation> ListAutomations(ListAutomationsParams parameters = null);
        MarketingObjectResponse CreateAutomation(AutomationRequest request);
        MarketingMetrics GetAutomationMetrics(AutomationMetricsParams parameters = null);
        Automation GetAutomation(string id);
        MarketingObjectResponse UpdateAutomation(string id, AutomationRequest request);
        MarketingDeletedResponse DeleteAutomation(string id);
        MarketingObjectResponse DuplicateAutomation(string id);
        MarketingStatusResponse StopAutomation(string id, bool? cancelRuns = null);
        MarketingList<AutomationRun> ListAutomationRuns(string id, ListAutomationRunsParams parameters = null);
        AutomationRun GetAutomationRun(string id, string runId);

        MarketingList<Export> ListExports(MarketingListParams parameters = null);
        Export CreateExport(CreateExportRequest request);
        Export GetExport(string id);

        MarketingList<AuditEntry> ListAuditLog(ListAuditLogParams parameters = null);

        MarketingSettings GetSettings();
        MarketingSettings UpdateSettings(UpdateSettingsRequest request);

        MarketingList<Template> ListTemplates(ListTemplatesParams parameters = null);
        Template CreateTemplate(TemplateRequest request);
        Template GetTemplate(string idOrAlias);
        Template UpdateTemplate(string idOrAlias, TemplateRequest request);
        MarketingDeletedResponse DeleteTemplate(string idOrAlias);
        Template PublishTemplate(string idOrAlias);
        Template DuplicateTemplate(string idOrAlias);
        RenderedEmail RenderTemplate(string idOrAlias, RenderTemplateRequest request = null);
        Template RevertTemplate(string idOrAlias, string versionId);
        MarketingList<TemplateVersion> ListTemplateVersions(string idOrAlias, MarketingListParams parameters = null);
        TemplateVersion GetTemplateVersion(string idOrAlias, string versionId);

        MarketingList<TemplateFolder> ListTemplateFolders(MarketingListParams parameters = null);
        TemplateFolder CreateTemplateFolder(string name);
        TemplateFolder GetTemplateFolder(string id);
        TemplateFolder UpdateTemplateFolder(string id, string name);
        MarketingDeletedResponse DeleteTemplateFolder(string id);

        MarketingList<Suppression> ListSuppressions(ListSuppressionsParams parameters = null);
        Suppression CreateSuppression(CreateSuppressionRequest request);
        Suppression GetSuppression(string idOrEmail);
        MarketingDeletedResponse DeleteSuppression(string idOrEmail);
        MarketingList<MarketingObjectResponse> AddSuppressions(List<string> emails);
        MarketingList<MarketingDeletedResponse> RemoveSuppressions(RemoveSuppressionsRequest request);
    }
}
