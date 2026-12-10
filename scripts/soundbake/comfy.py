"""Runs a workflow on a local ComfyUI through its HTTP API and fetches the sound it saved."""

import json
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid

from result import fail, ok

POLL_SECONDS = 0.5
TIMEOUT_SECONDS = 20 * 60
REQUEST_SECONDS = 30


class Comfy:
    def __init__(self, address):
        self.address = address.rstrip("/")
        self.client_id = uuid.uuid4().hex

    def request(self, path, payload=None):
        data = json.dumps(payload).encode("utf-8") if payload is not None else None
        headers = {"Content-Type": "application/json"} if data else {}
        request = urllib.request.Request(self.address + path, data=data, headers=headers)
        try:
            with urllib.request.urlopen(request, timeout=REQUEST_SECONDS) as response:
                return ok(response.read())
        except urllib.error.HTTPError as error:
            return fail(f"ComfyUI answered {error.code} to {path}: {error.read().decode('utf-8', 'replace')}")
        except (urllib.error.URLError, TimeoutError, ConnectionError) as error:
            return fail(f"ComfyUI is not reachable at {self.address}: {error}")

    def queue(self, graph):
        sent = self.request("/prompt", {"prompt": graph, "client_id": self.client_id})
        if sent.failed:
            return sent
        return ok(json.loads(sent.value)["prompt_id"])

    def wait(self, prompt_id):
        """The run's history entry once it has finished.

        ComfyUI can be slow to answer while it swaps a model in or out of memory, so a failed poll is printed and
        polled again until the deadline, not counted as a failed render.
        """
        deadline = time.monotonic() + TIMEOUT_SECONDS
        while time.monotonic() < deadline:
            answer = self.request(f"/history/{prompt_id}")
            if answer.failed:
                print(f"  {answer.error}; polling again", flush=True)
                time.sleep(POLL_SECONDS)
                continue
            entry = json.loads(answer.value).get(prompt_id)
            if entry and entry.get("status", {}).get("completed") is not None:
                return run_outcome(entry)
            time.sleep(POLL_SECONDS)
        return fail(f"ComfyUI did not finish within {TIMEOUT_SECONDS // 60} minutes.")

    def fetch(self, saved):
        query = urllib.parse.urlencode({"filename": saved["filename"], "subfolder": saved["subfolder"], "type": saved["type"]})
        return self.request(f"/view?{query}")

    def run(self, graph):
        """Queues the graph, waits for it and returns the bytes of the first sound it saved."""
        queued = self.queue(graph)
        if queued.failed:
            return queued
        finished = self.wait(queued.value)
        if finished.failed:
            return finished
        saved = [audio for output in finished.value.values() for audio in output.get("audio", [])]
        if not saved:
            return fail("The workflow saved no sound.")
        return self.fetch(saved[0])


def run_outcome(entry):
    status = entry["status"]
    if status.get("status_str") == "error":
        errors = [data.get("exception_message", "").strip() for kind, data in status.get("messages", []) if kind == "execution_error"]
        return fail("ComfyUI failed: " + ("; ".join(errors) or "no message"))
    return ok(entry.get("outputs", {}))
