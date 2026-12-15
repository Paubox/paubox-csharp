using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Paubox
{
    [JsonConverter(typeof(OptionalJsonConverter))]
    public readonly struct Optional<T> : IOptional
    {
        public Optional(T value)
        {
            Value = value;
            IsSet = true;
        }

        public bool IsSet { get; }

        public T Value { get; }

        object IOptional.Value => Value;

        public static implicit operator Optional<T>(T value)
        {
            return new Optional<T>(value);
        }

        public override string ToString()
        {
            if (!IsSet)
                return "(unset)";
            return Value == null ? "null" : Value.ToString();
        }
    }

    internal interface IOptional
    {
        bool IsSet { get; }
        object Value { get; }
    }

    internal sealed class OptionalJsonConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType.IsGenericType && objectType.GetGenericTypeDefinition() == typeof(Optional<>);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            var optional = (IOptional)value;
            if (!optional.IsSet || optional.Value == null)
                writer.WriteNull();
            else
                serializer.Serialize(writer, optional.Value);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            object inner = serializer.Deserialize(reader, objectType.GetGenericArguments()[0]);
            return Activator.CreateInstance(objectType, new[] { inner });
        }
    }

    public class MarketingList<T>
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("has_more")]
        public bool HasMore { get; set; }

        [JsonProperty("data")]
        public List<T> Data { get; set; }
    }

    public class MarketingObjectResponse
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }
    }

    public class MarketingDeletedResponse : MarketingObjectResponse
    {
        [JsonProperty("deleted")]
        public bool Deleted { get; set; }
    }

    public class MarketingStatusResponse : MarketingObjectResponse
    {
        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("scheduled_at")]
        public string ScheduledAt { get; set; }
    }

    public class CreateContactResponse : MarketingObjectResponse
    {
        [JsonProperty("restored")]
        public bool Restored { get; set; }
    }

    public class DeleteContactResponse : MarketingDeletedResponse
    {
        [JsonProperty("restorable_until")]
        public string RestorableUntil { get; set; }
    }

    public class CreateSegmentResponse : MarketingObjectResponse
    {
        [JsonProperty("name")]
        public string Name { get; set; }
    }

    public class MarketingListParams
    {
        public int? Limit { get; set; }
        public string After { get; set; }
        public string Before { get; set; }

        internal virtual void AddQuery(List<KeyValuePair<string, string>> query)
        {
            if (Limit.HasValue)
                query.Add(new KeyValuePair<string, string>("limit", Limit.Value.ToString()));
            MarketingQuery.Add(query, "after", After);
            MarketingQuery.Add(query, "before", Before);
        }
    }

    public class ListContactsParams : MarketingListParams
    {
        public string SegmentId { get; set; }
        public string Search { get; set; }
        public bool? Deleted { get; set; }
        public List<string> Status { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "segment_id", SegmentId);
            MarketingQuery.Add(query, "search", Search);
            MarketingQuery.Add(query, "deleted", Deleted);
            MarketingQuery.Add(query, "status", Status);
        }
    }

    public class ListContactActivityParams : MarketingListParams
    {
        public string Type { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "type", Type);
        }
    }

    public class ListContactImportsParams : MarketingListParams
    {
        public string Status { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "status", Status);
        }
    }

    public class ListSegmentsParams : MarketingListParams
    {
        public string Type { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "type", Type);
        }
    }

    public class ListEventsParams : MarketingListParams
    {
        public bool? System { get; set; }
        public string Search { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "system", System);
            MarketingQuery.Add(query, "search", Search);
        }
    }

    public class ListBroadcastsParams : MarketingListParams
    {
        public string Status { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "status", Status);
        }
    }

    public class ListBroadcastRecipientsParams : MarketingListParams
    {
        public string Email { get; set; }
        public string BounceType { get; set; }
        public string Url { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "email", Email);
            MarketingQuery.Add(query, "bounce_type", BounceType);
            MarketingQuery.Add(query, "url", Url);
        }
    }

    public class ListAutomationsParams : MarketingListParams
    {
        public string Status { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "status", Status);
        }
    }

    public class ListAutomationRunsParams : MarketingListParams
    {
        public List<string> Status { get; set; }
        public string ContactId { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "status", Status);
            MarketingQuery.Add(query, "contact_id", ContactId);
        }
    }

    public class ListAuditLogParams : MarketingListParams
    {
        public string ActorType { get; set; }
        public string ActorId { get; set; }
        public string Action { get; set; }
        public string ResourceType { get; set; }
        public string ResourceId { get; set; }
        public string ResourceName { get; set; }
        public string StartDate { get; set; }
        public string EndDate { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "actor_type", ActorType);
            MarketingQuery.Add(query, "actor_id", ActorId);
            MarketingQuery.Add(query, "action", Action);
            MarketingQuery.Add(query, "resource_type", ResourceType);
            MarketingQuery.Add(query, "resource_id", ResourceId);
            MarketingQuery.Add(query, "resource_name", ResourceName);
            MarketingQuery.Add(query, "start_date", StartDate);
            MarketingQuery.Add(query, "end_date", EndDate);
        }
    }

    public class ListTemplatesParams : MarketingListParams
    {
        public string FolderId { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "folder_id", FolderId);
        }
    }

    public class ListSuppressionsParams : MarketingListParams
    {
        public string Origin { get; set; }
        public string Reason { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "origin", Origin);
            MarketingQuery.Add(query, "reason", Reason);
        }
    }

    public class SegmentMetricsParams
    {
        public List<string> Metrics { get; set; }
        public List<string> Dimensions { get; set; }
        public List<string> SegmentIds { get; set; }

        internal void AddQuery(List<KeyValuePair<string, string>> query)
        {
            MarketingQuery.Add(query, "metrics", Metrics);
            MarketingQuery.Add(query, "dimensions", Dimensions);
            MarketingQuery.Add(query, "segment_id", SegmentIds);
        }
    }

    public class MetricsParams
    {
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public string Timezone { get; set; }
        public string Granularity { get; set; }
        public List<string> Metrics { get; set; }
        public List<string> Dimensions { get; set; }

        internal virtual void AddQuery(List<KeyValuePair<string, string>> query)
        {
            MarketingQuery.Add(query, "start_date", StartDate);
            MarketingQuery.Add(query, "end_date", EndDate);
            MarketingQuery.Add(query, "timezone", Timezone);
            MarketingQuery.Add(query, "granularity", Granularity);
            MarketingQuery.Add(query, "metrics", Metrics);
            MarketingQuery.Add(query, "dimensions", Dimensions);
        }
    }

    public class BroadcastMetricsParams : MetricsParams
    {
        public List<string> BroadcastIds { get; set; }
        public List<string> Domains { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "broadcast_id", BroadcastIds);
            MarketingQuery.Add(query, "domain", Domains);
        }
    }

    public class AutomationMetricsParams : MetricsParams
    {
        public List<string> AutomationIds { get; set; }

        internal override void AddQuery(List<KeyValuePair<string, string>> query)
        {
            base.AddQuery(query);
            MarketingQuery.Add(query, "automation_id", AutomationIds);
        }
    }

    internal static class MarketingQuery
    {
        internal static void Add(List<KeyValuePair<string, string>> query, string key, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                query.Add(new KeyValuePair<string, string>(key, value));
        }

        internal static void Add(List<KeyValuePair<string, string>> query, string key, bool? value)
        {
            if (value.HasValue)
                query.Add(new KeyValuePair<string, string>(key, value.Value ? "true" : "false"));
        }

        internal static void Add(List<KeyValuePair<string, string>> query, string key, List<string> values)
        {
            if (values != null && values.Count > 0)
                query.Add(new KeyValuePair<string, string>(key, string.Join(",", values)));
        }
    }

    public class SegmentRef
    {
        [JsonProperty("id")]
        public string Id { get; set; }
    }

    public class TopicSubscription
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("subscription")]
        public string Subscription { get; set; }
    }

    public class Contact
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("first_name")]
        public string FirstName { get; set; }

        [JsonProperty("last_name")]
        public string LastName { get; set; }

        [JsonProperty("unsubscribed")]
        public bool Unsubscribed { get; set; }

        [JsonProperty("properties")]
        public Dictionary<string, ContactPropertyValue> Properties { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public string UpdatedAt { get; set; }

        [JsonProperty("deleted_at")]
        public string DeletedAt { get; set; }

        [JsonProperty("restorable_until")]
        public string RestorableUntil { get; set; }
    }

    public class ContactPropertyValue
    {
        [JsonProperty("value")]
        public JToken Value { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }
    }

    public class CreateContactRequest
    {
        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("first_name", NullValueHandling = NullValueHandling.Ignore)]
        public string FirstName { get; set; }

        [JsonProperty("last_name", NullValueHandling = NullValueHandling.Ignore)]
        public string LastName { get; set; }

        [JsonProperty("unsubscribed", NullValueHandling = NullValueHandling.Ignore)]
        public bool? Unsubscribed { get; set; }

        [JsonProperty("properties", NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, object> Properties { get; set; }

        [JsonProperty("segments", NullValueHandling = NullValueHandling.Ignore)]
        public List<SegmentRef> Segments { get; set; }

        [JsonProperty("topics", NullValueHandling = NullValueHandling.Ignore)]
        public List<TopicSubscription> Topics { get; set; }
    }

    public class UpdateContactRequest
    {
        [JsonProperty("first_name", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> FirstName { get; set; }

        [JsonProperty("last_name", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> LastName { get; set; }

        [JsonProperty("unsubscribed", NullValueHandling = NullValueHandling.Ignore)]
        public bool? Unsubscribed { get; set; }

        [JsonProperty("properties", NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, object> Properties { get; set; }
    }

    public class ContactSegment
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }
    }

    public class ContactTopic
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("subscription")]
        public string Subscription { get; set; }
    }

    public class ContactActivity
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("occurred_at")]
        public string OccurredAt { get; set; }

        [JsonProperty("data")]
        public JObject Data { get; set; }
    }

    public class ContactEngagement
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("contact_id")]
        public string ContactId { get; set; }

        [JsonProperty("window_days")]
        public int WindowDays { get; set; }

        [JsonProperty("delivered")]
        public int Delivered { get; set; }

        [JsonProperty("opened")]
        public int Opened { get; set; }

        [JsonProperty("clicked")]
        public int Clicked { get; set; }

        [JsonProperty("open_rate")]
        public double OpenRate { get; set; }

        [JsonProperty("click_rate")]
        public double ClickRate { get; set; }

        [JsonProperty("last_opened_at")]
        public string LastOpenedAt { get; set; }

        [JsonProperty("last_clicked_at")]
        public string LastClickedAt { get; set; }
    }

    public class ConsentRecord
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("occurred_at")]
        public string OccurredAt { get; set; }

        [JsonProperty("scope")]
        public string Scope { get; set; }

        [JsonProperty("topic_id")]
        public string TopicId { get; set; }

        [JsonProperty("action")]
        public string Action { get; set; }

        [JsonProperty("source")]
        public ConsentSource Source { get; set; }
    }

    public class ConsentSource
    {
        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("broadcast_id")]
        public string BroadcastId { get; set; }
    }

    public class ContactProperty
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("key")]
        public string Key { get; set; }

        [JsonProperty("label")]
        public string Label { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("fallback_value")]
        public JToken FallbackValue { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }
    }

    public class CreateContactPropertyRequest
    {
        [JsonProperty("key")]
        public string Key { get; set; }

        [JsonProperty("label", NullValueHandling = NullValueHandling.Ignore)]
        public string Label { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("fallback_value", NullValueHandling = NullValueHandling.Ignore)]
        public object FallbackValue { get; set; }
    }

    public class UpdateContactPropertyRequest
    {
        [JsonProperty("label", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Label { get; set; }

        [JsonProperty("fallback_value", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<object> FallbackValue { get; set; }
    }

    public class ContactImport
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("file_name")]
        public string FileName { get; set; }

        [JsonProperty("on_conflict")]
        public string OnConflict { get; set; }

        [JsonProperty("column_map")]
        public ContactImportColumnMap ColumnMap { get; set; }

        [JsonProperty("segments")]
        public List<SegmentRef> Segments { get; set; }

        [JsonProperty("topics")]
        public List<TopicSubscription> Topics { get; set; }

        [JsonProperty("trigger_automations")]
        public bool TriggerAutomations { get; set; }

        [JsonProperty("counts")]
        public ContactImportCounts Counts { get; set; }

        [JsonProperty("failed_rows_url")]
        public string FailedRowsUrl { get; set; }

        [JsonProperty("failure_reason")]
        public string FailureReason { get; set; }

        [JsonProperty("upload")]
        public ContactImportUpload Upload { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("started_at")]
        public string StartedAt { get; set; }

        [JsonProperty("completed_at")]
        public string CompletedAt { get; set; }
    }

    public class ContactImportCounts
    {
        [JsonProperty("total")]
        public int Total { get; set; }

        [JsonProperty("created")]
        public int Created { get; set; }

        [JsonProperty("updated")]
        public int Updated { get; set; }

        [JsonProperty("skipped")]
        public int Skipped { get; set; }

        [JsonProperty("failed")]
        public int Failed { get; set; }
    }

    public class ContactImportUpload
    {
        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("method")]
        public string Method { get; set; }

        [JsonProperty("headers")]
        public Dictionary<string, string> Headers { get; set; }

        [JsonProperty("expires_at")]
        public string ExpiresAt { get; set; }
    }

    public class ContactImportColumnMap
    {
        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("first_name", NullValueHandling = NullValueHandling.Ignore)]
        public string FirstName { get; set; }

        [JsonProperty("last_name", NullValueHandling = NullValueHandling.Ignore)]
        public string LastName { get; set; }

        [JsonProperty("unsubscribed", NullValueHandling = NullValueHandling.Ignore)]
        public string Unsubscribed { get; set; }

        [JsonProperty("properties", NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, ContactImportColumn> Properties { get; set; }
    }

    public class ContactImportColumn
    {
        [JsonProperty("column")]
        public string Column { get; set; }

        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
        public string Type { get; set; }
    }

    public class CreateContactImportRequest
    {
        [JsonProperty("file_name")]
        public string FileName { get; set; }

        [JsonProperty("content_type")]
        public string ContentType { get; set; }

        [JsonProperty("size_bytes")]
        public long SizeBytes { get; set; }
    }

    public class StartContactImportRequest
    {
        [JsonProperty("column_map")]
        public ContactImportColumnMap ColumnMap { get; set; }

        [JsonProperty("on_conflict", NullValueHandling = NullValueHandling.Ignore)]
        public string OnConflict { get; set; }

        [JsonProperty("segments", NullValueHandling = NullValueHandling.Ignore)]
        public List<SegmentRef> Segments { get; set; }

        [JsonProperty("topics", NullValueHandling = NullValueHandling.Ignore)]
        public List<TopicSubscription> Topics { get; set; }

        [JsonProperty("trigger_automations", NullValueHandling = NullValueHandling.Ignore)]
        public bool? TriggerAutomations { get; set; }
    }

    public class ContactImportPreview
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("delimiter")]
        public string Delimiter { get; set; }

        [JsonProperty("headers")]
        public List<string> Headers { get; set; }

        [JsonProperty("sample")]
        public List<List<string>> Sample { get; set; }

        [JsonProperty("suggested_column_map")]
        public ContactImportColumnMap SuggestedColumnMap { get; set; }
    }

    public class Segment
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("filter")]
        public JToken Filter { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public string UpdatedAt { get; set; }

        [JsonProperty("forms")]
        public List<SegmentForm> Forms { get; set; }
    }

    public class SegmentForm
    {
        [JsonProperty("form_id")]
        public string FormId { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }
    }

    public class SegmentRequest
    {
        [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
        public string Name { get; set; }

        [JsonProperty("filter", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<object> Filter { get; set; }
    }

    public class SegmentPreview
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("contacts_count")]
        public int ContactsCount { get; set; }

        [JsonProperty("sample")]
        public List<Contact> Sample { get; set; }
    }

    public class MarketingMetrics
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("start_date")]
        public string StartDate { get; set; }

        [JsonProperty("end_date")]
        public string EndDate { get; set; }

        [JsonProperty("granularity")]
        public string Granularity { get; set; }

        [JsonProperty("metrics")]
        public List<string> Metrics { get; set; }

        [JsonProperty("dimensions")]
        public List<string> Dimensions { get; set; }

        [JsonProperty("totals")]
        public Dictionary<string, double> Totals { get; set; }

        [JsonProperty("data")]
        public List<JObject> Data { get; set; }
    }

    public class Topic
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("default_subscription")]
        public string DefaultSubscription { get; set; }

        [JsonProperty("visibility")]
        public string Visibility { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }
    }

    public class CreateTopicRequest
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
        public string Description { get; set; }

        [JsonProperty("default_subscription")]
        public string DefaultSubscription { get; set; }

        [JsonProperty("visibility", NullValueHandling = NullValueHandling.Ignore)]
        public string Visibility { get; set; }
    }

    public class UpdateTopicRequest
    {
        [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
        public string Name { get; set; }

        [JsonProperty("description", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Description { get; set; }

        [JsonProperty("visibility", NullValueHandling = NullValueHandling.Ignore)]
        public string Visibility { get; set; }
    }

    public class EventDefinition
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("schema")]
        public JObject Schema { get; set; }

        [JsonProperty("system")]
        public bool System { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public string UpdatedAt { get; set; }
    }

    public class CreateEventRequest
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("schema", NullValueHandling = NullValueHandling.Ignore)]
        public object Schema { get; set; }
    }

    public class SendEventRequest
    {
        [JsonProperty("event")]
        public string Event { get; set; }

        [JsonProperty("contact_id", NullValueHandling = NullValueHandling.Ignore)]
        public string ContactId { get; set; }

        [JsonProperty("email", NullValueHandling = NullValueHandling.Ignore)]
        public string Email { get; set; }

        [JsonProperty("segment_id", NullValueHandling = NullValueHandling.Ignore)]
        public string SegmentId { get; set; }

        [JsonProperty("payload", NullValueHandling = NullValueHandling.Ignore)]
        public object Payload { get; set; }

        [JsonProperty("create_contact", NullValueHandling = NullValueHandling.Ignore)]
        public bool? CreateContact { get; set; }

        [JsonProperty("first_name", NullValueHandling = NullValueHandling.Ignore)]
        public string FirstName { get; set; }

        [JsonProperty("last_name", NullValueHandling = NullValueHandling.Ignore)]
        public string LastName { get; set; }
    }

    public class SendEventResponse
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("event")]
        public string Event { get; set; }

        [JsonProperty("contact_id")]
        public string ContactId { get; set; }

        [JsonProperty("segment_id")]
        public string SegmentId { get; set; }

        [JsonProperty("contacts_count")]
        public int? ContactsCount { get; set; }
    }

    public class Broadcast
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("segment_id")]
        public string SegmentId { get; set; }

        [JsonProperty("topic_id")]
        public string TopicId { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("from")]
        public string From { get; set; }

        [JsonProperty("reply_to")]
        public List<string> ReplyTo { get; set; }

        [JsonProperty("subject")]
        public string Subject { get; set; }

        [JsonProperty("preview_text")]
        public string PreviewText { get; set; }

        [JsonProperty("html")]
        public string Html { get; set; }

        [JsonProperty("text")]
        public string Text { get; set; }

        [JsonProperty("template_id")]
        public string TemplateId { get; set; }

        [JsonProperty("template_version_id")]
        public string TemplateVersionId { get; set; }

        [JsonProperty("brand_id")]
        public string BrandId { get; set; }

        [JsonProperty("recipients_count")]
        public int? RecipientsCount { get; set; }

        [JsonProperty("failure_reason")]
        public string FailureReason { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public string UpdatedAt { get; set; }

        [JsonProperty("scheduled_at")]
        public string ScheduledAt { get; set; }

        [JsonProperty("sent_at")]
        public string SentAt { get; set; }

        [JsonProperty("canceled_at")]
        public string CanceledAt { get; set; }
    }

    public class BroadcastRequest
    {
        [JsonProperty("name", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Name { get; set; }

        [JsonProperty("segment_id", NullValueHandling = NullValueHandling.Ignore)]
        public string SegmentId { get; set; }

        [JsonProperty("topic_id", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> TopicId { get; set; }

        [JsonProperty("from", NullValueHandling = NullValueHandling.Ignore)]
        public string From { get; set; }

        [JsonProperty("reply_to", NullValueHandling = NullValueHandling.Ignore)]
        public List<string> ReplyTo { get; set; }

        [JsonProperty("subject", NullValueHandling = NullValueHandling.Ignore)]
        public string Subject { get; set; }

        [JsonProperty("preview_text", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> PreviewText { get; set; }

        [JsonProperty("html", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Html { get; set; }

        [JsonProperty("text", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Text { get; set; }

        [JsonProperty("template_id", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> TemplateId { get; set; }

        [JsonProperty("brand_id", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> BrandId { get; set; }
    }

    public class NamedRef
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }
    }

    public class BroadcastAudience
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("broadcast_id")]
        public string BroadcastId { get; set; }

        [JsonProperty("segment")]
        public NamedRef Segment { get; set; }

        [JsonProperty("topic")]
        public NamedRef Topic { get; set; }

        [JsonProperty("recipients_count")]
        public int RecipientsCount { get; set; }

        [JsonProperty("excluded")]
        public BroadcastAudienceExcluded Excluded { get; set; }

        [JsonProperty("computed_at")]
        public string ComputedAt { get; set; }
    }

    public class BroadcastAudienceExcluded
    {
        [JsonProperty("unsubscribed")]
        public int Unsubscribed { get; set; }

        [JsonProperty("topic_opted_out")]
        public int TopicOptedOut { get; set; }

        [JsonProperty("suppressed")]
        public int? Suppressed { get; set; }
    }

    public class PreviewBroadcastRequest
    {
        [JsonProperty("contact_id", NullValueHandling = NullValueHandling.Ignore)]
        public string ContactId { get; set; }

        [JsonProperty("test_values", NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, object> TestValues { get; set; }
    }

    public class TestBroadcastRequest
    {
        [JsonProperty("to")]
        public List<string> To { get; set; }

        [JsonProperty("test_values", NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, object> TestValues { get; set; }
    }

    public class TestSendResult
    {
        [JsonProperty("to")]
        public string To { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("message_id")]
        public string MessageId { get; set; }

        [JsonProperty("reason")]
        public string Reason { get; set; }
    }

    public class SendBroadcastRequest
    {
        [JsonProperty("scheduled_at", NullValueHandling = NullValueHandling.Ignore)]
        public string ScheduledAt { get; set; }

        [JsonProperty("expected_recipients_count", NullValueHandling = NullValueHandling.Ignore)]
        public int? ExpectedRecipientsCount { get; set; }
    }

    public class RenderedEmail
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("subject")]
        public string Subject { get; set; }

        [JsonProperty("from")]
        public string From { get; set; }

        [JsonProperty("reply_to")]
        public string ReplyTo { get; set; }

        [JsonProperty("preview_text")]
        public string PreviewText { get; set; }

        [JsonProperty("html")]
        public string Html { get; set; }

        [JsonProperty("text")]
        public string Text { get; set; }
    }

    public class BroadcastRecipient
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("contact_id")]
        public string ContactId { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("count")]
        public int Count { get; set; }

        [JsonProperty("bounce_type")]
        public string BounceType { get; set; }

        [JsonProperty("clicked_links")]
        public List<ClickedLink> ClickedLinks { get; set; }

        [JsonProperty("first_occurred_at")]
        public string FirstOccurredAt { get; set; }
    }

    public class ClickedLink
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("clicks")]
        public int Clicks { get; set; }

        [JsonProperty("unique_clicks")]
        public int UniqueClicks { get; set; }
    }

    public class Automation
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("version")]
        public int? Version { get; set; }

        [JsonProperty("steps")]
        public List<JObject> Steps { get; set; }

        [JsonProperty("connections")]
        public List<AutomationConnection> Connections { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public string UpdatedAt { get; set; }
    }

    public class AutomationConnection
    {
        [JsonProperty("from")]
        public string From { get; set; }

        [JsonProperty("to")]
        public string To { get; set; }

        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
        public string Type { get; set; }
    }

    public class AutomationRequest
    {
        [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
        public string Name { get; set; }

        [JsonProperty("status", NullValueHandling = NullValueHandling.Ignore)]
        public string Status { get; set; }

        [JsonProperty("steps", NullValueHandling = NullValueHandling.Ignore)]
        public List<object> Steps { get; set; }

        [JsonProperty("connections", NullValueHandling = NullValueHandling.Ignore)]
        public List<AutomationConnection> Connections { get; set; }
    }

    public class AutomationRun
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("contact_id")]
        public string ContactId { get; set; }

        [JsonProperty("automation_version")]
        public int AutomationVersion { get; set; }

        [JsonProperty("started_at")]
        public string StartedAt { get; set; }

        [JsonProperty("completed_at")]
        public string CompletedAt { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("steps")]
        public List<AutomationRunStep> Steps { get; set; }
    }

    public class AutomationRunStep
    {
        [JsonProperty("key")]
        public string Key { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("started_at")]
        public string StartedAt { get; set; }

        [JsonProperty("completed_at")]
        public string CompletedAt { get; set; }

        [JsonProperty("output")]
        public JToken Output { get; set; }

        [JsonProperty("error")]
        public string Error { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }
    }

    public class Export
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("layout")]
        public string Layout { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("segment_id")]
        public string SegmentId { get; set; }

        [JsonProperty("search")]
        public string Search { get; set; }

        [JsonProperty("contact_status")]
        public string ContactStatus { get; set; }

        [JsonProperty("selected_contacts")]
        public int? SelectedContacts { get; set; }

        [JsonProperty("broadcast_id")]
        public string BroadcastId { get; set; }

        [JsonProperty("broadcast_ids")]
        public List<string> BroadcastIds { get; set; }

        [JsonProperty("start_date")]
        public string StartDate { get; set; }

        [JsonProperty("end_date")]
        public string EndDate { get; set; }

        [JsonProperty("rows")]
        public int? Rows { get; set; }

        [JsonProperty("download_url")]
        public string DownloadUrl { get; set; }

        [JsonProperty("expires_at")]
        public string ExpiresAt { get; set; }

        [JsonProperty("failure_reason")]
        public string FailureReason { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("completed_at")]
        public string CompletedAt { get; set; }
    }

    public class CreateExportRequest
    {
        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("layout", NullValueHandling = NullValueHandling.Ignore)]
        public string Layout { get; set; }

        [JsonProperty("segment_id", NullValueHandling = NullValueHandling.Ignore)]
        public string SegmentId { get; set; }

        [JsonProperty("contact_status", NullValueHandling = NullValueHandling.Ignore)]
        public string ContactStatus { get; set; }

        [JsonProperty("contact_ids", NullValueHandling = NullValueHandling.Ignore)]
        public List<string> ContactIds { get; set; }

        [JsonProperty("broadcast_id", NullValueHandling = NullValueHandling.Ignore)]
        public string BroadcastId { get; set; }

        [JsonProperty("broadcast_ids", NullValueHandling = NullValueHandling.Ignore)]
        public List<string> BroadcastIds { get; set; }

        [JsonProperty("start_date", NullValueHandling = NullValueHandling.Ignore)]
        public string StartDate { get; set; }

        [JsonProperty("end_date", NullValueHandling = NullValueHandling.Ignore)]
        public string EndDate { get; set; }

        [JsonProperty("search", NullValueHandling = NullValueHandling.Ignore)]
        public string Search { get; set; }
    }

    public class AuditEntry
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("occurred_at")]
        public string OccurredAt { get; set; }

        [JsonProperty("actor")]
        public AuditEntryRef Actor { get; set; }

        [JsonProperty("action")]
        public string Action { get; set; }

        [JsonProperty("resource")]
        public AuditEntryRef Resource { get; set; }

        [JsonProperty("ip")]
        public string Ip { get; set; }

        [JsonProperty("user_agent")]
        public string UserAgent { get; set; }
    }

    public class AuditEntryRef
    {
        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }
    }

    public class MarketingSettings
    {
        [JsonProperty("object", NullValueHandling = NullValueHandling.Ignore)]
        public string Object { get; set; }

        [JsonProperty("business", NullValueHandling = NullValueHandling.Ignore)]
        public BusinessSettings Business { get; set; }

        [JsonProperty("sending", NullValueHandling = NullValueHandling.Ignore)]
        public SendingSettings Sending { get; set; }

        [JsonProperty("unsubscribe_page", NullValueHandling = NullValueHandling.Ignore)]
        public UnsubscribePageSettings UnsubscribePage { get; set; }

        [JsonProperty("auto_pause", NullValueHandling = NullValueHandling.Ignore)]
        public AutoPauseSettings AutoPause { get; set; }

        [JsonProperty("updated_at", NullValueHandling = NullValueHandling.Ignore)]
        public string UpdatedAt { get; set; }
    }

    public class BusinessSettings
    {
        [JsonProperty("company_name", NullValueHandling = NullValueHandling.Ignore)]
        public string CompanyName { get; set; }

        [JsonProperty("physical_address", NullValueHandling = NullValueHandling.Ignore)]
        public string PhysicalAddress { get; set; }
    }

    public class SendingSettings
    {
        [JsonProperty("default_from", NullValueHandling = NullValueHandling.Ignore)]
        public string DefaultFrom { get; set; }

        [JsonProperty("default_reply_to", NullValueHandling = NullValueHandling.Ignore)]
        public string DefaultReplyTo { get; set; }
    }

    public class UnsubscribePageSettings
    {
        [JsonProperty("logo_url", NullValueHandling = NullValueHandling.Ignore)]
        public string LogoUrl { get; set; }

        [JsonProperty("primary_color", NullValueHandling = NullValueHandling.Ignore)]
        public string PrimaryColor { get; set; }

        [JsonProperty("text_color", NullValueHandling = NullValueHandling.Ignore)]
        public string TextColor { get; set; }

        [JsonProperty("background_color", NullValueHandling = NullValueHandling.Ignore)]
        public string BackgroundColor { get; set; }

        [JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
        public string Title { get; set; }

        [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
        public string Description { get; set; }
    }

    public class AutoPauseSettings
    {
        [JsonProperty("enabled", NullValueHandling = NullValueHandling.Ignore)]
        public bool? Enabled { get; set; }

        [JsonProperty("bounce_rate", NullValueHandling = NullValueHandling.Ignore)]
        public double? BounceRate { get; set; }

        [JsonProperty("complaint_rate", NullValueHandling = NullValueHandling.Ignore)]
        public double? ComplaintRate { get; set; }
    }

    public class UpdateSettingsRequest
    {
        [JsonProperty("business", NullValueHandling = NullValueHandling.Ignore)]
        public UpdateBusinessSettings Business { get; set; }

        [JsonProperty("sending", NullValueHandling = NullValueHandling.Ignore)]
        public UpdateSendingSettings Sending { get; set; }

        [JsonProperty("unsubscribe_page", NullValueHandling = NullValueHandling.Ignore)]
        public UpdateUnsubscribePageSettings UnsubscribePage { get; set; }

        [JsonProperty("auto_pause", NullValueHandling = NullValueHandling.Ignore)]
        public UpdateAutoPauseSettings AutoPause { get; set; }
    }

    public class UpdateBusinessSettings
    {
        [JsonProperty("company_name", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> CompanyName { get; set; }

        [JsonProperty("physical_address", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> PhysicalAddress { get; set; }
    }

    public class UpdateSendingSettings
    {
        [JsonProperty("default_from", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> DefaultFrom { get; set; }

        [JsonProperty("default_reply_to", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> DefaultReplyTo { get; set; }
    }

    public class UpdateUnsubscribePageSettings
    {
        [JsonProperty("primary_color", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> PrimaryColor { get; set; }

        [JsonProperty("text_color", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> TextColor { get; set; }

        [JsonProperty("background_color", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> BackgroundColor { get; set; }

        [JsonProperty("title", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Title { get; set; }

        [JsonProperty("description", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Description { get; set; }
    }

    public class UpdateAutoPauseSettings
    {
        [JsonProperty("enabled", NullValueHandling = NullValueHandling.Ignore)]
        public bool? Enabled { get; set; }

        [JsonProperty("bounce_rate", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<double?> BounceRate { get; set; }

        [JsonProperty("complaint_rate", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<double?> ComplaintRate { get; set; }
    }

    public class Template
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("alias")]
        public string Alias { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("has_unpublished_changes")]
        public bool HasUnpublishedChanges { get; set; }

        [JsonProperty("has_unpublished_versions")]
        public bool HasUnpublishedVersions { get; set; }

        [JsonProperty("current_version")]
        public int? CurrentVersion { get; set; }

        [JsonProperty("current_version_id")]
        public string CurrentVersionId { get; set; }

        [JsonProperty("folder_id")]
        public string FolderId { get; set; }

        [JsonProperty("subject")]
        public string Subject { get; set; }

        [JsonProperty("from")]
        public string From { get; set; }

        [JsonProperty("reply_to")]
        public string ReplyTo { get; set; }

        [JsonProperty("html")]
        public string Html { get; set; }

        [JsonProperty("text")]
        public string Text { get; set; }

        [JsonProperty("preview_text")]
        public string PreviewText { get; set; }

        [JsonProperty("editor_json")]
        public JToken EditorJson { get; set; }

        [JsonProperty("variables")]
        public List<TemplateVariable> Variables { get; set; }

        [JsonProperty("published_at")]
        public string PublishedAt { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public string UpdatedAt { get; set; }
    }

    public class TemplateVariable
    {
        [JsonProperty("key")]
        public string Key { get; set; }

        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
        public string Type { get; set; }

        [JsonProperty("fallback_value", NullValueHandling = NullValueHandling.Ignore)]
        public object FallbackValue { get; set; }
    }

    public class TemplateRequest
    {
        [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
        public string Name { get; set; }

        [JsonProperty("alias", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Alias { get; set; }

        [JsonProperty("subject", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Subject { get; set; }

        [JsonProperty("from", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> From { get; set; }

        [JsonProperty("reply_to", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> ReplyTo { get; set; }

        [JsonProperty("html", NullValueHandling = NullValueHandling.Ignore)]
        public string Html { get; set; }

        [JsonProperty("text", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> Text { get; set; }

        [JsonProperty("preview_text", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> PreviewText { get; set; }

        [JsonProperty("editor_json", NullValueHandling = NullValueHandling.Ignore)]
        public object EditorJson { get; set; }

        [JsonProperty("variables", NullValueHandling = NullValueHandling.Ignore)]
        public List<TemplateVariable> Variables { get; set; }

        [JsonProperty("folder_id", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public Optional<string> FolderId { get; set; }
    }

    public class RenderTemplateRequest
    {
        [JsonProperty("variables", NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, object> Variables { get; set; }

        [JsonProperty("version", NullValueHandling = NullValueHandling.Ignore)]
        public string Version { get; set; }
    }

    public class TemplateVersion
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("version")]
        public int Version { get; set; }

        [JsonProperty("subject")]
        public string Subject { get; set; }

        [JsonProperty("published")]
        public bool Published { get; set; }

        [JsonProperty("from")]
        public string From { get; set; }

        [JsonProperty("reply_to")]
        public string ReplyTo { get; set; }

        [JsonProperty("html")]
        public string Html { get; set; }

        [JsonProperty("text")]
        public string Text { get; set; }

        [JsonProperty("preview_text")]
        public string PreviewText { get; set; }

        [JsonProperty("editor_json")]
        public JToken EditorJson { get; set; }

        [JsonProperty("variables")]
        public List<TemplateVariable> Variables { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }
    }

    public class TemplateFolder
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public string UpdatedAt { get; set; }
    }

    public class Suppression
    {
        [JsonProperty("object")]
        public string Object { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("origin")]
        public string Origin { get; set; }

        [JsonProperty("source_id")]
        public string SourceId { get; set; }

        [JsonProperty("reason")]
        public string Reason { get; set; }

        [JsonProperty("source")]
        public string Source { get; set; }

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public string UpdatedAt { get; set; }
    }

    public class CreateSuppressionRequest
    {
        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("reason", NullValueHandling = NullValueHandling.Ignore)]
        public string Reason { get; set; }

        [JsonProperty("source", NullValueHandling = NullValueHandling.Ignore)]
        public string Source { get; set; }
    }

    public class RemoveSuppressionsRequest
    {
        [JsonProperty("emails", NullValueHandling = NullValueHandling.Ignore)]
        public List<string> Emails { get; set; }

        [JsonProperty("ids", NullValueHandling = NullValueHandling.Ignore)]
        public List<string> Ids { get; set; }
    }
}
