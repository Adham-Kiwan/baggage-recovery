#!/usr/bin/env python3
"""Move dead-lettered messages back into their inbox so the consumer tries them again (dev/test only).
Use it AFTER the handler that was missing (or broken) is fixed, otherwise they just dead-letter again.

    python3 tools/rabbit/move_dlq.py bagtrace.inbox.dlq bagtrace.inbox --dry-run      # list what would move
    python3 tools/rabbit/move_dlq.py bagtrace.inbox.dlq bagtrace.inbox                # move everything
    python3 tools/rabbit/move_dlq.py bagtrace.inbox.dlq bagtrace.inbox --skip TotallyUnknownEvent

Each message keeps its properties (type, message_id), so duplicates are still detected. Skipped types stay in the DLQ.
(The RabbitMQ UI's "Move messages" button needs the shovel plugin, which is not enabled in our container.)"""
import argparse, json
from _api import get, publish, queue_info

p = argparse.ArgumentParser()
p.add_argument("dlq"); p.add_argument("target")
p.add_argument("--skip", nargs="*", default=[], help="message types to leave in the DLQ")
p.add_argument("--dry-run", action="store_true")
a = p.parse_args()

total = queue_info(a.dlq).get("messages", 0)
print(f"{a.dlq}: {total} message(s)")
if a.dry_run:
    for m in get(a.dlq, total or 1, requeue=True):
        t = m["properties"].get("type")
        print(f"  {'SKIP' if t in a.skip else 'move'}  {t:<28} {m['properties'].get('message_id')}")
    raise SystemExit(0)

moved = skipped = 0
for _ in range(total):
    batch = get(a.dlq, 1, requeue=False)  # take one message off the DLQ
    if not batch:
        break
    m = batch[0]
    props = {k: v for k, v in m["properties"].items() if k in ("type", "message_id", "content_type", "delivery_mode", "correlation_id")}
    props.setdefault("delivery_mode", 2)
    # Skipped messages go back to the end of the DLQ; the others to the target inbox (via the default exchange).
    target = a.dlq if props.get("type") in a.skip else a.target
    try:
        publish("", target, m["payload"], props)
    except Exception as ex:  # keep the message recoverable if the publish fails
        print(f"FAILED to republish {props.get('type')} {props.get('message_id')}: {ex}\npayload: {m['payload']}")
        raise
    if target == a.dlq:
        skipped += 1
    else:
        moved += 1
print(f"moved {moved} to {a.target}, left {skipped} in {a.dlq}")
