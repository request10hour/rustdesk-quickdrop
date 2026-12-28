#!/bin/sh
# Python.org installs the universal framework with its own Tk.
resources="$(cd "$(dirname "$0")/../Resources" && pwd -P)" || exit 1
for py in /Library/Frameworks/Python.framework/Versions/Current/bin/python3 /opt/homebrew/bin/python3 /usr/local/bin/python3; do
    if [ -x "$py" ] && "$py" -I -B -c 'import tkinter, sys; sys.exit(sys.version_info < (3,9) or tkinter.TkVersion < 8.6)' 2>/dev/null; then
        exec "$py" -I -B "$resources/quickdrop.pyz" "$@"
    fi
done
if [ "$#" -eq 0 ]; then
    /usr/bin/osascript -e 'display alert "QuickDrop" message "Install Python 3.9 or later with Tk 8.6 or later from python.org for macOS, then open QuickDrop again."'
fi
echo "QuickDrop requires Python 3.9+ with Tk 8.6+." >&2
exit 1
