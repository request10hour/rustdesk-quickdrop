"""Local pipes separate the UI from native callbacks. EOF cancels a batch."""
import json
import os
import queue
import subprocess
import sys
import threading
import time
from pathlib import Path
from . import Cancelled, Problem, translate, tr, reject
from .bridge import Bridge
from .engine import Engine
from .peers import discover

PREFIX = b"QD2 "
MAX_REQUEST = 2 * 1024 * 1024
ERROR = "전송을 완료하지 못했습니다. 잠시 후 다시 시도하세요."


def encode(value):
    return json.dumps(value, ensure_ascii=True, separators=(",", ":")).encode("ascii") + b"\n"


def worker():
    # Keep the protocol pipe separate from native stdout, including Rust logs.
    pipe = os.fdopen(os.dup(sys.stdout.fileno()), "wb", buffering=0)
    os.dup2(sys.stderr.fileno(), sys.stdout.fileno())
    inp = sys.stdin.buffer
    stopped = threading.Event()
    answers = queue.SimpleQueue()

    def emit(kind, value):
        pipe.write(PREFIX + encode([kind, value]))

    def listen():
        try:
            while True:
                line = inp.readline(16384)
                if not line or not line.endswith(b"\n"):
                    break
                message = json.loads(line)
                if message.get("cancel"):
                    break
                if isinstance(message.get("answer"), str):
                    answers.put(message["answer"])
        except (OSError, ValueError, AttributeError):
            pass
        finally:
            stopped.set()

    def answer():
        try:
            return answers.get_nowait()
        except queue.Empty:
            return None

    try:
        raw = inp.readline(MAX_REQUEST)
        if not raw.endswith(b"\n"):
            reject(ERROR)
        request = json.loads(raw)
        translate(request["lang"])
        if request.get("auto") and request["label"] not in discover():
            reject("세션이 닫혔습니다. 다시 선택하세요.")
        threading.Thread(target=listen, daemon=True).start()
        core = Bridge()
        engine = Engine(core, emit, stopped.is_set, answer)
        outcome = engine.run(request["label"], request["text"], request["upload"], request["folder"])
        emit("ok", outcome)
    except Cancelled:
        emit("cancel", tr("전송이 취소되었습니다."))
    except Problem as exc:
        emit("error", str(exc))
    except Exception:
        emit("error", tr(ERROR))


class Transfer:
    def __init__(self, request):
        self.request = request
        self.messages = queue.SimpleQueue()
        self.commands = queue.SimpleQueue()
        self.stopped = threading.Event()
        self.thread = threading.Thread(target=self._run, daemon=True)
        self.thread.start()

    def cancel(self):
        self.stopped.set()

    def answer(self, value):
        self.commands.put(value)

    def _run(self):
        package = str(Path(sys.argv[0]).resolve())
        if package.endswith("__main__.py"):
            package = str(Path(package).parent)
        cmd = [sys.executable, "-I", "-B", package, "--worker"]
        result = ("error", tr(ERROR))
        try:
            with subprocess.Popen(cmd, cwd="/", stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                  stderr=subprocess.DEVNULL, bufsize=0) as child:
                try:
                    result = self._exchange(child)
                finally:
                    child.stdin.close()
                    try:
                        child.wait(timeout=4)
                    except subprocess.TimeoutExpired:
                        child.kill()
                        child.wait()
        except (OSError, ValueError, RuntimeError, subprocess.SubprocessError):
            pass
        if self.stopped.is_set():
            result = ("cancel", tr("전송이 취소되었습니다."))
        self.messages.put(result)

    def _exchange(self, child):
        incoming = queue.SimpleQueue()

        def reader():
            try:
                for raw in child.stdout:
                    if raw.startswith(PREFIX):
                        incoming.put(json.loads(raw[len(PREFIX):]))
            finally:
                incoming.put(None)

        def write(packet):
            raw = memoryview(encode(packet))
            if len(raw) > MAX_REQUEST:
                raise ValueError()
            while raw:
                n = child.stdin.write(raw)
                if not n:
                    raise BrokenPipeError()
                raw = raw[n:]

        threading.Thread(target=reader, daemon=True).start()
        write(self.request)
        last = time.monotonic()
        while not self.stopped.is_set():
            if time.monotonic() - last > 215:
                return "error", tr("연결 시간이 초과되었습니다.")
            try:
                write({"answer": self.commands.get_nowait()})
            except queue.Empty:
                pass
            try:
                response = incoming.get(timeout=0.075)
            except queue.Empty:
                continue
            if response is None:
                return "error", tr(ERROR)
            last = time.monotonic()
            if response[0] in ("ok", "cancel", "error"):
                return response
            self.messages.put(response)
        write({"cancel": True})
        return "cancel", tr("전송이 취소되었습니다.")
