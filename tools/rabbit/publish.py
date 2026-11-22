#!/usr/bin/env python3
"""Publish a test message the way the apps do (dev/test only).

    python3 tools/rabbit/publish.py <exchange> <Type> <routing.key> '<json body>' [--message-id GUID]

Examples:
    # pretend to be BagTrace (SkyBook consumes it):
    python3 tools/rabbit/publish.py bagtrace.events LostReportStatusChanged lostreport.status.changed \\
        '{"reportId":"<report id>","newStatus":"Received","changedBy":"Sam"}'
    # pretend to be SkyBook (BagTrace consumes it):
    python3 tools/rabbit/publish.py skybook.events LostBagReportCancelled lostreport.cancelled '{"reportId":"<id>"}'

It sets the AMQP properties `type` (= class name) and `message_id`, and also puts `messageId` and `occurredAtUtc` (now, UTC) into
the JSON body if missing. The consumer's duplicate check uses the BODY's messageId, so reuse --message-id to test duplicates.
A body that isn't valid JSON is sent unchanged (to test the poison-message path → <inbox>.dlq)."""
import argparse, datetime, json, uuid
from _api import publish

p = argparse.ArgumentParser()
p.add_argument("exchange"); p.add_argument("type"); p.add_argument("routing_key"); p.add_argument("body")
p.add_argument("--message-id", default=str(uuid.uuid4()))
a = p.parse_args()

payload = a.body
try:
    body = json.loads(a.body)
    body.setdefault("messageId", a.message_id)
    body.setdefault("occurredAtUtc", datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%S.%fZ"))
    payload = json.dumps(body)
except json.JSONDecodeError:
    print("warning: body is not valid JSON, sending it as is (poison test)")

r = publish(a.exchange, a.routing_key, payload,
            {"type": a.type, "message_id": a.message_id, "delivery_mode": 2, "content_type": "application/json"})
print(f"message_id={a.message_id} routed={r.get('routed')}")
if not r.get("routed"):
    print("NOT ROUTED: no queue is bound for this exchange/routing key (check the key in docs/message-catalogue.md)")
