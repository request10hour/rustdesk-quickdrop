"""The same entry point runs from the source directory or a Python zipapp."""
import os
import platform
import sys

from quickdrop import VERSION, Problem


def main():
    if sys.argv[1:] == ["--worker"]:
        # The core owns native threads, so exit after sending the last packet.
        # Do not let interpreter shutdown race a final asynchronous callback.
        from quickdrop.worker import worker
        try:
            worker()
        except Exception:
            os._exit(1)
        os._exit(0)
    if sys.argv[1:] == ["--version"]:
        print("QuickDrop", VERSION)
        return
    if sys.argv[1:] == ["--doctor"]:
        from quickdrop.bridge import Bridge
        print("QuickDrop", VERSION, platform.system(), platform.machine(), flush=True)
        try:
            import tkinter
            print("Tk", tkinter.TkVersion, flush=True)
            core = Bridge()
            print("RustDesk core", core.version, "OK", flush=True)
        except (Problem, ImportError, OSError, AttributeError) as error:
            print(str(error), file=sys.stderr, flush=True)
            os._exit(1)
        os._exit(0)
    if sys.argv[1:]:
        sys.exit("Usage: quickdrop [--version | --doctor]")
    from quickdrop.app import Panel
    Panel().run()

if __name__ == "__main__":
    main()
