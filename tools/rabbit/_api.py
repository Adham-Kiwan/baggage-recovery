"""Tiny client for the RabbitMQ management HTTP API (http://localhost:15672). Dev/test use only.
Credentials come from RABBITMQ_USER / RABBITMQ_PASSWORD (defaults: the local dev values from .env.example)."""
import base64, json, os, urllib.parse, urllib.request

BASE = os.environ.get("RABBITMQ_API", "http://localhost:15672/api")
USER = os.environ.get("RABBITMQ_USER", "baggage")
PASSWORD = os.environ.get("RABBITMQ_PASSWORD", "baggage_dev_pw")
VHOST = urllib.parse.quote(os.environ.get("RABBITMQ_VHOST", "/"), safe="")


def call(method, path, body=None):
    req = urllib.request.Request(
        f"{BASE}{path}", method=method,
        data=None if body is None else json.dumps(body).encode(),
        headers={"Content-Type": "application/json",
                 "Authorization": "Basic " + base64.b64encode(f"{USER}:{PASSWORD}".encode()).decode()})
    with urllib.request.urlopen(req) as r:
        raw = r.read()
        return json.loads(raw) if raw else None


def publish(exchange, routing_key, payload, properties):
    """exchange "" = default exchange (routing_key is then the queue name)."""
    name = "amq.default" if exchange == "" else exchange
    return call("POST", f"/exchanges/{VHOST}/{urllib.parse.quote(name, safe='')}/publish",
                {"properties": properties, "routing_key": routing_key, "payload": payload, "payload_encoding": "string"})


def get(queue, count, requeue=True):
    return call("POST", f"/queues/{VHOST}/{urllib.parse.quote(queue, safe='')}/get",
                {"count": count, "ackmode": "ack_requeue_true" if requeue else "ack_requeue_false", "encoding": "auto"})


def queue_info(queue):
    return call("GET", f"/queues/{VHOST}/{urllib.parse.quote(queue, safe='')}")
