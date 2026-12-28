"""QuickDrop • a small independent file client for RustDesk."""
import locale
import os
import pkgutil
from pathlib import Path

VERSION = "2.1.0"
LANGUAGES = {"ko": "한국어", "en": "English", "ja": "日本語", "zh-CN": "简体中文",
             "zh-TW": "繁體中文", "es": "Español", "fr": "Français", "de": "Deutsch",
             "pt-BR": "Português (Brasil)"}


class Problem(Exception):
    """An expected error, ready to display to the user."""


class Cancelled(Exception):
    pass


def resource(name):
    try:
        return pkgutil.get_data(__name__, name)
    except OSError:
        root = Path(__file__).resolve().parents[2]
        path = root / ("docs/img/icon-256.png" if name == "quickdrop.png" else name)
        return path.read_bytes()


def detect(value):
    name = (value or "").replace("_", "-").lower().split(".")[0]
    lang = name.split("-")[0]
    if lang == "zh":
        return "zh-TW" if any(x in name for x in ("-tw", "-hk", "-mo", "hant")) else "zh-CN"
    if lang == "pt":
        return "pt-BR"
    return lang if lang in LANGUAGES else "en"


def system_language():
    for key in ("LANGUAGE", "LC_ALL", "LC_MESSAGES", "LANG"):
        if os.getenv(key):
            return detect(os.environ[key].split(":")[0])
    return detect(locale.getlocale()[0])


def translate(language=""):
    global _words
    lang = language if language in LANGUAGES else system_language()
    rows = resource("strings.tsv").decode("utf-8-sig").splitlines()
    column = rows[0].split("\t").index(lang)
    _words = {fields[0]: fields[column] for fields in (row.split("\t") for row in rows[1:] if row)}
    return lang


def tr(key, *args):
    return _words[key].format(*args)


def reject(key, *args):
    raise Problem(tr(key, *args))


translate()
