#!/usr/bin/env python3
"""Show the messages waiting in a queue WITHOUT removing them (they are requeued). Dev/test only.

    python3 tools/rabbit/peek.py bagtrace.inbox [count]
    python3 tools/rabbit/peek.py bagtrace.inbox.dlq 50
"""
import json, sys
from _api import get, queue_info

queue = sys.argv[1]
count = int(sys.argv[2]) if len(sys.argv) > 2 else 20
print(f"{queue}: {queue_info(queue).get('messages')} message(s)")
for m in (get(queue, count, requeue=True) if count > 0 else []):
    props = m["properties"]
    try:
        body = json.dumps(json.loads(m["payload"]), indent=2)
    except json.JSONDecodeError:
        body = m["payload"]
    print(f"\n--- type={props.get('type')} routing_key={m['routing_key']} message_id={props.get('message_id')}")
    print(body)
