"""Compact Tk client for Linux and macOS. The native core stays in a worker."""
import base64
import contextlib
import json
import os
import queue
import sys
import tempfile
import threading
import tkinter as tk
import tkinter.font as fonts
from pathlib import Path
from tkinter import filedialog

from . import LANGUAGES, Problem, resource, tr, translate
from .paths import parse, parse_many
from .peers import discover, split_label
from .worker import Transfer

BLUE, DARK, INK, GRAY, FIELD = "#0071ff", "#005bcc", "#1c2735", "#687589", "#f0f2f6"
WHITE, PALE, RED = "#ffffff", "#e8f2ff", "#b93237"


def settings_path():
    if sys.platform == "darwin":
        return Path.home() / "Library/Application Support/QuickDrop/settings.json"
    return Path(os.getenv("XDG_CONFIG_HOME") or Path.home() / ".config") / "quickdrop/settings.json"


def settings():
    try:
        data = json.loads(settings_path().read_text(encoding="utf-8"))
        if isinstance(data, dict):
            return {k: v for k, v in data.items() if k in ("folder", "language") and isinstance(v, str)}
    except (ValueError, OSError):
        pass
    return {}


def write_settings(data):
    path = settings_path()
    path.parent.mkdir(parents=True, mode=0o700, exist_ok=True)
    with tempfile.NamedTemporaryFile("w", dir=path.parent, delete=False, encoding="utf-8") as stream:
        json.dump(data, stream, ensure_ascii=False)
    try:
        os.replace(stream.name, path)
    finally:
        with contextlib.suppress(OSError):
            os.unlink(stream.name)


class Panel:
    WIDTH = 350

    def __init__(self):
        self.root = r = tk.Tk(className="QuickDrop")
        r.withdraw()
        r.title("QuickDrop · RustDesk")
        r.configure(bg=WHITE)
        r.resizable(False, False)
        self.window_system = r.tk.call("tk", "windowingsystem")
        self.mac = self.window_system == "aqua"
        self.prefs = settings()
        self.language = translate(self.prefs.get("language", ""))
        self.download = self.prefs.get("folder", "")
        self.remote = {}
        self.send_on_confirm = False
        self.peers, self.label, self.manual = [], "", False
        self.last_id = ""
        self.busy = self.aux = self.msg = self.tip = self.tip_timer = self.dismiss = None
        self.pin = self.bad = self.scanning = self.closing = self.minimized = False
        self.regions, self.hover, self.drag = [], None, None
        self.found = queue.SimpleQueue()
        self.scale = 1.0 if self.mac else min(2.5, max(1.0, round(r.winfo_fpixels("1i") / 96, 2)))
        self.font = fonts.nametofont("TkDefaultFont").copy()
        self.font.configure(size=-self.u(13))
        self.bold = self.font.copy()
        self.bold.configure(weight="bold")
        self.small = self.font.copy()
        self.small.configure(size=-self.u(12))
        self.board = tk.Canvas(r, width=self.u(self.WIDTH), height=self.u(124), bd=0, bg=WHITE,
                               highlightthickness=0, cursor="fleur")
        self.board.pack()
        self.frame = tk.Frame(self.board, bg=FIELD, bd=0, highlightthickness=0)
        self.field = tk.Text(self.frame, height=1, width=12, wrap="none", bg=FIELD, fg=INK,
                             bd=0, highlightthickness=0, font=self.font, insertbackground=BLUE,
                             selectbackground="#bddafe", selectforeground=INK, undo=True,
                             exportselection=False, cursor="xterm", takefocus=True)
        self.field.pack(fill="both", expand=True)
        self.value = tk.StringVar()
        self.entry = tk.Entry(self.board, textvariable=self.value, bg=FIELD, fg=INK, font=self.font,
                              insertbackground=BLUE, bd=0, highlightthickness=0, cursor="xterm",
                              selectbackground="#bddafe", selectforeground=INK, exportselection=False)
        self.hint = tk.Label(self.frame, bg=FIELD, fg=GRAY, font=self.font, bd=0, padx=0, cursor="xterm")
        self.hint.bind("<Button-1>", lambda _: self.focus(self.field))
        self.logo_image = None
        with contextlib.suppress(OSError, tk.TclError):
            self.logo_image = tk.PhotoImage(data=base64.b64encode(resource("quickdrop.png")))
            r.iconphoto(True, self.logo_image)
        self.field.bind("<<Modified>>", self.edited)
        self.field.bind("<<Paste>>", self.paste)
        self.field.bind("<Control-Return>", lambda _: self.start(False))
        self.field.bind("<Control-a>", self.select_all)
        self.entry.bind("<Return>", lambda _: self.submit())
        r.bind("<Escape>", self.escape)
        r.bind("<Control-o>", lambda _: self.pick_sources(False))
        if self.mac:
            self.field.bind("<Command-Return>", lambda _: self.start(False))
            self.field.bind("<Command-a>", self.select_all)
            r.bind("<Command-o>", lambda _: self.pick_sources(False))
            r.createcommand("tk::mac::Quit", self.close)
        for widget in (self.field, self.hint):
            widget.bind("<Enter>", lambda _: self.tooltip(self.text() or tr("파일·폴더 경로 · 한 줄에 하나씩")))
            widget.bind("<Leave>", lambda _: self.hide_tip())
            widget.bind("<Button-3>", self.source_menu)
            if self.mac:
                widget.bind("<Button-2>", self.source_menu)
        self.board.bind("<Motion>", self.motion)
        self.board.bind("<Leave>", self.leave)
        self.board.bind("<ButtonPress-1>", self.press)
        self.board.bind("<ButtonRelease-1>", self.release)
        self.board.bind("<B1-Motion>", self.move)
        self.board.bind("<Button-3>", self.context)
        if self.mac:
            self.board.bind("<Button-2>", self.context)
            self.board.bind("<Control-Button-1>", self.context)
        r.bind("<Map>", self.restored)
        r.protocol("WM_DELETE_WINDOW", self.close)
        self.draw()
        r.update_idletasks()
        r.geometry("+%d+%d" % (max(0, (r.winfo_screenwidth()-self.u(self.WIDTH))//2),
                                max(0, (r.winfo_screenheight()-self.u(124))//2)))
        if self.window_system != "x11":
            self.decoration()
        r.deiconify()
        if self.window_system == "x11":
            r.update_idletasks()
            self.decoration()
        r.after(90, lambda: self.focus(self.field))
        r.after(120, self.scan)
        r.after(60, self.tick)

    def decoration(self):
        # Give this Tk window a normal taskbar entry on X11, without adding a
        # second title bar. Only change the decoration hint of our own window.
        if self.window_system == "x11":
            try:
                import ctypes as c
                lib = c.CDLL("libX11.so.6")
                lib.XOpenDisplay.argtypes = [c.c_char_p]
                lib.XOpenDisplay.restype = c.c_void_p
                lib.XInternAtom.argtypes = [c.c_void_p, c.c_char_p, c.c_int]
                lib.XInternAtom.restype = c.c_ulong
                lib.XChangeProperty.argtypes = [c.c_void_p, c.c_ulong, c.c_ulong, c.c_ulong,
                                               c.c_int, c.c_int, c.c_void_p, c.c_int]
                ptr = c.POINTER(c.c_ulong)
                lib.XQueryTree.argtypes = [c.c_void_p, c.c_ulong, ptr, ptr, c.POINTER(ptr), c.POINTER(c.c_uint)]
                lib.XFree.argtypes = [c.c_void_p]
                lib.XCloseDisplay.argtypes = [c.c_void_p]
                display = lib.XOpenDisplay(None)
                if display:
                    atom = lib.XInternAtom(display, b"_MOTIF_WM_HINTS", 0)
                    try:
                        screen, wrapper = c.c_ulong(), c.c_ulong()
                        count, children = c.c_uint(), ptr()
                        # Tk draws into a child of the top-level client. wm frame
                        # may instead refer to an outer frame owned by the WM.
                        ok = lib.XQueryTree(display, self.root.winfo_id(), c.byref(screen),
                                            c.byref(wrapper), c.byref(children), c.byref(count))
                        if children:
                            lib.XFree(children)
                        if ok and wrapper.value and wrapper.value != screen.value:
                            hints = (c.c_ulong * 5)(2, 0, 0, 0, 0)
                            lib.XChangeProperty(display, wrapper.value, atom, atom, 32, 0, hints, 5)
                            return
                    finally:
                        lib.XCloseDisplay(display)
            except (OSError, tk.TclError, ValueError, TypeError):
                pass
        self.root.overrideredirect(True)

    def u(self, n):
        return round(n * self.scale)

    def text(self):
        return self.field.get("1.0", "end-1c")

    def focus(self, entry):
        if self.root.overrideredirect():
            self.root.focus_force()
        entry.focus_set()

    def fit(self, text, width, font=None):
        font = font or self.font
        width = self.u(width)
        if font.measure(text) <= width:
            return text
        lo, hi = 0, min(len(text), 200)
        while lo < hi:
            mid = (lo + hi + 1) // 2
            if font.measure(text[:mid] + "…") <= width:
                lo = mid
            else:
                hi = mid-1
        return text[:lo] + "…"

    def box(self, x, y, w, h, fill, radius=7):
        a, b, j, k, d = [self.u(i) for i in (x, y, x+w, y+h, radius)]
        self.board.create_polygon(a+d,b, j-d,b, j,b, j,b+d, j,k-d, j,k, j-d,k,
                                  a+d,k, a,k, a,k-d, a,b+d, a,b, smooth=True,
                                  splinesteps=28, fill=fill, outline="")

    def word(self, x, y, text, color=INK, font=None, anchor="w"):
        self.board.create_text(self.u(x), self.u(y), anchor=anchor, text=text, fill=color, font=font or self.font)

    def line(self, x, y, coords, color, weight=1.65):
        pts = [self.u(v + (x if i % 2 == 0 else y)) for i,v in enumerate(coords)]
        self.board.create_line(*pts, fill=color, width=weight*self.scale, capstyle="round", joinstyle="round")

    def glyph(self, x, y, name, color):
        shapes = {
            "down": [[0,-8,0,3],[-5,-2,0,3,5,-2],[-8,3,-8,7,8,7,8,3]],
            "up": [[0,4,0,-7],[-5,-2,0,-7,5,-2],[-8,3,-8,7,8,7,8,3]],
            "folder": [[-8,6,-8,-6,-2,-6,1,-3,8,-3,8,6,-8,6],[-8,-1,8,-1]],
            "v": [[-4,-2,0,2,4,-2]], "ok": [[-6,0,-2,4,6,-5]],
            "x": [[-4,-4,4,4],[-4,4,4,-4]], "min": [[-5,2,5,2]],
            "pin": [[-3,-6,6,-6,4,-4,4,0,6,3,-3,3,-1,0,-1,-4,-3,-6],[1,3,1,7]],
            "paste": [[-4,-5,-6,-5,-6,7,6,7,6,-5,4,-5],[-3,-7,3,-7,3,-3,-3,-3,-3,-7],[-2,0,2,0],[-2,3,1,3]],
        }
        for part in shapes[name]:
            self.line(x, y, part, color)

    def region(self, key, x, y, width, height, tip, action, fill=WHITE, enabled=True):
        self.regions.append((key, x, y, x+width, y+height, tip, action, enabled))
        if key == self.hover and enabled:
            fill = DARK if fill == BLUE else "#dceaff" if fill == PALE else "#e7ebf1"
        if fill != WHITE:
            self.box(x, y, width, height, fill)

    def draw(self):
        if self.closing:
            return
        c, u = self.board, self.u
        c.delete("all")
        self.regions.clear()
        unlocked = not self.busy
        self.box(10, 8, 23, 23, BLUE)
        self.glyph(21.5, 19.5, "down", WHITE)
        peer = self.label or (tr("세션 선택") if self.peers else tr("기기 ID 입력"))
        self.region("peer", 38, 6, 213, 27, self.label or tr("RustDesk 세션 선택"), self.menu, enabled=unlocked)
        self.word(44, 19, self.fit(peer, 179), INK if self.label else GRAY)
        self.glyph(238, 20, "v", GRAY)
        for key, x, icon, desc, function in (("pin", 257, "pin", "항상 위에", self.toggle_pin),
                                              ("min", 285, "min", "최소화", self.minimize),
                                              ("close", 313, "x", "닫기", self.close)):
            active = key == "pin" and self.pin
            self.region(key, x, 6, 26, 26, tr(desc), function, PALE if active else WHITE)
            self.glyph(x+13, 19, icon, BLUE if active else GRAY)
        count = int(self.field.index("end-1c").split(".")[0])
        lines = min(3, count)
        line_height = max(18, round(self.font.metrics("linespace") / self.scale))
        h = 16 + lines * line_height
        self.box(10, 39, 330, h, FIELD)
        self.frame.place(x=u(19), y=u(47), width=u(247 if count > 1 else 282), height=u(lines*line_height))
        self.field.configure(height=lines)
        if self.text():
            self.hint.place_forget()
        elif self.field["state"] != "disabled":
            self.hint.configure(text=self.fit(tr("파일·폴더 경로 붙여넣기"), 274))
            self.hint.place(x=u(2), y=0, height=u(line_height))
        if count > 1:
            self.word(300, 39+h/2, tr("{0}개", count), DARK, self.small, "e")
        self.region("paste", 307, 42, 29, h-6, tr("클립보드에서 붙여넣기"), self.paste, FIELD, unlocked)
        self.glyph(321, 39+h/2, "paste", DARK if unlocked else GRAY)
        y = 47+h
        if self.aux:
            self.box(10, y, 330, 34, FIELD)
            self.entry.place(x=u(20), y=u(y+5), width=u(248), height=u(24))
            self.region("discard", 271, y+3, 29, 28, tr("취소"), self.dismiss_aux, FIELD)
            self.glyph(286, y+17, "x", GRAY)
            submit_tip = ("보내기" if self.send_on_confirm else "선택") if self.aux == "folder" else "연결"
            self.region("submit", 303, y+3, 33, 28, tr(submit_tip), self.submit, BLUE)
            self.glyph(319, y+17, "ok", WHITE)
            y += 42
        else:
            self.entry.place_forget()
        short = (Path(self.download).name or "/") if self.download else tr("폴더 선택")
        self.region("folder", 10, y, 100, 34, self.download or tr("받을 폴더 선택"), self.choose, FIELD, unlocked)
        self.glyph(27, y+17, "folder", GRAY)
        self.word(42, y+17, self.fit(short, 60, self.small), INK, self.small)
        dest = self.remote.get(self.peer_id(), "")
        send_tip = (dest+"\n" if dest else "") + tr("보내기 · 우클릭으로 원격 폴더 지정")
        for key, x, label, desc, color, fg, glyph, upload in (
            ("send", 117, tr("보내기"), send_tip, PALE, DARK, "up", True),
            ("receive", 232, tr("받기"), tr("원격에서 이 PC로 받기"), BLUE, WHITE, "down", False)):
            self.region(key, x, y, 108, 34, desc, lambda v=upload: self.start(v),
                        color if unlocked else FIELD, unlocked)
            if not unlocked:
                fg = GRAY
            face = self.bold if self.bold.measure(label) <= u(76) else self.small
            icon_x = x + 50 - self.fit_width(face, label)/2
            self.glyph(icon_x-1, y+17, glyph, fg)
            self.word(icon_x+13, y+17, label, fg, face)
        y += 34
        if self.msg or self.busy:
            y += 6
            status = self.msg or tr("준비 중…")
            self.region("status", 10, y, 298 if self.busy else 330, 23, status, None)
            self.word(13, y+12, self.fit(status, 290 if self.busy else 322, self.small),
                      RED if self.bad else DARK, self.small)
            if self.busy:
                self.region("cancel", 313, y, 26, 24, tr("전송 취소"), self.cancel, FIELD)
                self.glyph(326, y+12, "x", RED)
            y += 24
        bottom = u(y+10)
        c.configure(height=bottom)
        c.create_rectangle(0, 0, u(self.WIDTH)-1, bottom-1, outline="#cbd4e0", width=1)

    def fit_width(self, face, text):
        return face.measure(text) / self.scale

    def hit(self, event):
        for region in self.regions:
            _, x, y, right, bottom, _, _, _ = region
            if self.u(x) <= event.x <= self.u(right) and self.u(y) <= event.y <= self.u(bottom):
                return region
        return None

    def leave(self, _=None):
        self.hide_tip()
        self.board.configure(cursor="fleur")
        if self.hover is not None:
            self.hover = None
            self.draw()

    def motion(self, e):
        region = self.hit(e)
        key = region[0] if region else None
        if key == self.hover:
            return
        self.hide_tip()
        self.hover = key
        self.board.configure(cursor=("hand2" if region[7] else "arrow") if region and region[6] else "fleur")
        self.draw()
        if region:
            self.tooltip(region[5])

    def tooltip(self, text):
        self.hide_tip()
        def show():
            self.tip = popup = tk.Toplevel(self.root)
            popup.withdraw()
            popup.overrideredirect(True)
            popup.attributes("-topmost", True)
            tk.Label(popup, text=text, font=self.small, bg=WHITE, fg=INK,
                     highlightthickness=1, highlightbackground="#cdd7e4", wraplength=self.u(510),
                     justify="left", padx=self.u(8), pady=self.u(5)).pack()
            popup.update_idletasks()
            x, y = self.root.winfo_pointerxy()
            x = max(0, min(x+8, popup.winfo_screenwidth()-popup.winfo_reqwidth()-10))
            y = max(0, min(y+17, popup.winfo_screenheight()-popup.winfo_reqheight()-10))
            popup.geometry(f"+{x}+{y}")
            popup.deiconify()
        self.tip_timer = self.root.after(520, show)

    def hide_tip(self):
        if self.tip_timer:
            self.root.after_cancel(self.tip_timer)
            self.tip_timer = None
        if self.tip:
            self.tip.destroy()
            self.tip = None

    def press(self, e):
        self.hide_tip()
        hit = self.hit(e)
        self.pressed = hit[0] if hit else None
        if not hit or not hit[6]:
            self.drag = (e.x_root-self.root.winfo_x(), e.y_root-self.root.winfo_y())

    def release(self, e):
        self.drag = None
        hit = self.hit(e)
        if hit and hit[0] == getattr(self, "pressed", None) and hit[6] and hit[7]:
            hit[6]()

    def move(self, e):
        if self.drag:
            x, y = e.x_root-self.drag[0], e.y_root-self.drag[1]
            self.root.geometry("+%d+%d" % (x, y))

    def context(self, e):
        hit = self.hit(e)
        if not self.busy and hit and hit[0] == "send":
            self.edit_dest()
        return "break"

    def info(self, text="", bad=False, clear=False):
        if self.dismiss:
            self.root.after_cancel(self.dismiss)
            self.dismiss = None
        self.msg, self.bad = text, bad
        self.draw()
        if clear:
            self.dismiss = self.root.after(4500, self.info)

    def toggle_pin(self):
        self.pin = not self.pin
        self.root.attributes("-topmost", self.pin)
        self.draw()

    def minimize(self):
        if self.root.overrideredirect():
            self.minimized = True
            self.root.overrideredirect(False)
        self.root.iconify()

    def restored(self, e):
        if e.widget == self.root and self.minimized and self.root.state() == "normal":
            self.minimized = False
            self.root.overrideredirect(True)

    def store(self):
        try:
            write_settings(self.prefs)
        except OSError:
            self.info(tr("받을 폴더 설정을 저장할 수 없습니다."), True)

    def choose(self):
        self.hide_tip()
        value = filedialog.askdirectory(parent=self.root, title=tr("받을 폴더 선택"),
                                         initialdir=self.download or str(Path.home()), mustexist=True)
        if not value:
            return False
        self.download = self.prefs["folder"] = value
        self.info()
        self.store()
        return True

    def select_all(self, _=None):
        self.field.tag_add("sel", "1.0", "end-1c")
        return "break"

    def edited(self, _=None):
        if self.field.edit_modified():
            self.field.edit_modified(False)
            self.hide_tip()
            if not self.busy and not self.aux:
                self.info()
            else:
                self.draw()

    def fill(self, text):
        if self.busy or not text.strip():
            return
        value = text.strip("\r\n").replace("\r\n", "\n")
        if self.field.tag_ranges("sel") or not self.text().endswith("\n"):
            self.field.delete("1.0", "end")
        self.field.insert("end", value)
        self.field.mark_set("insert", "end-1c")
        self.field.see("insert")
        self.focus(self.field)

    def paste(self, _=None):
        if not self.busy:
            try:
                content = self.root.clipboard_get()
                if not content:
                    self.info(tr("경로를 복사해 주세요."), True)
                else:
                    self.fill(content)
            except tk.TclError:
                self.info(tr("클립보드를 읽지 못했습니다."), True)
        return "break"

    def pick_sources(self, directory):
        if self.busy:
            return
        if directory:
            path = filedialog.askdirectory(parent=self.root, mustexist=True, title=tr("폴더 선택"))
            if path:
                self.fill(path)
        else:
            paths = filedialog.askopenfilenames(parent=self.root, title=tr("파일 선택"))
            if paths:
                self.fill("\n".join(paths))

    def source_menu(self, e):
        if self.busy:
            return "break"
        self.hide_tip()
        menu = tk.Menu(self.root, tearoff=False)
        menu.add_command(label=tr("붙여넣기"), command=self.paste)
        menu.add_command(label=tr("모두 선택"), command=self.select_all)
        menu.add_command(label=tr("복사"), command=lambda: self.field.event_generate("<<Copy>>"),
                         state="normal" if self.field.tag_ranges("sel") else "disabled")
        menu.add_separator()
        menu.add_command(label=tr("파일 선택"), command=lambda: self.pick_sources(False))
        menu.add_command(label=tr("폴더 선택"), command=lambda: self.pick_sources(True))
        self.popup(menu, e.x_root, e.y_root)
        return "break"

    def popup(self, menu, x, y):
        try:
            menu.tk_popup(x, y)
        finally:
            menu.grab_release()
            # On X11 tk_popup returns before the user has made a selection.
            menu.bind("<Unmap>", lambda e: self.root.after_idle(menu.destroy))

    def peer_id(self):
        return split_label(self.label)[0] if self.label else ""

    def select(self, label, manual):
        split_label(label)
        self.label, self.manual = label, manual
        self.last_id = self.peer_id()
        self.end_aux()
        self.info()

    def language_changed(self, code):
        self.language = translate(code)
        self.prefs["language"] = code
        self.end_aux()
        self.info()
        self.store()

    def menu(self):
        self.hide_tip()
        menu = tk.Menu(self.root, tearoff=False)
        for peer in self.peers:
            mark = "✓  " if peer == self.label and not self.manual else "    "
            menu.add_command(label=mark+peer, command=lambda p=peer: self.select(p, False))
        if self.peers:
            menu.add_separator()
        menu.add_command(label=tr("기기 ID 입력"), command=lambda: self.begin_aux("peer", self.peer_id()))
        menu.add_command(label=tr("새로 고침"), command=self.scan)
        if self.label:
            menu.add_command(label=tr("원격 폴더 변경"), command=self.edit_dest)
        langs = tk.Menu(menu, tearoff=False)
        for key, label in [("", tr("자동")), *LANGUAGES.items()]:
            mark = "✓  " if key == self.prefs.get("language", "") else "    "
            langs.add_command(label=mark+label, command=lambda k=key: self.language_changed(k))
        label = tr("언어")
        menu.add_cascade(menu=langs, label=label if label == "Language" else label+" / Language")
        self.popup(menu, self.root.winfo_rootx()+self.u(40), self.root.winfo_rooty()+self.u(31))

    def scan(self):
        if not self.scanning and not self.busy and not self.closing:
            self.scanning = True
            threading.Thread(target=lambda: self.found.put(discover()), daemon=True).start()

    def rescan(self):
        if self.root.focus_displayof():
            self.scan()
        self.root.after(7000, self.rescan)

    def begin_aux(self, kind, previous=""):
        self.aux = kind
        self.value.set(previous)
        self.entry.configure(show="•" if kind in ("password", "2fa") else "")
        key = {"folder": "원격 저장 폴더", "peer": "RustDesk 숫자 ID", "password": "비밀번호", "2fa": "인증 코드"}
        self.info(tr(key[kind]))
        self.entry.selection_range(0, "end")
        self.entry.icursor("end")
        self.root.after_idle(lambda: self.focus(self.entry) if self.aux else None)

    def end_aux(self):
        self.value.set("")
        self.aux = None
        self.send_on_confirm = False
        self.entry.place_forget()
        self.field.focus_set()

    def edit_dest(self, send=False):
        self.send_on_confirm = send
        if self.label:
            self.begin_aux("folder", self.remote.get(self.peer_id(), ""))
        else:
            self.begin_aux("peer")

    def submit(self):
        value, kind = self.value.get(), self.aux
        if not value.strip():
            return "break"
        try:
            if kind == "peer" and not self.busy:
                self.select(split_label(value)[0], True)
            elif kind == "folder" and not self.busy:
                self.remote[self.peer_id()] = str(parse(value, False, directory=True))
                send = self.send_on_confirm
                self.end_aux()
                self.info()
                if send:
                    self.start(True)
            elif kind in ("2fa", "password") and self.busy:
                self.end_aux()
                self.busy.answer(value)
                self.info(tr("세션 연결 중…"))
        except Problem as exc:
            self.info(str(exc), True)
        return "break"

    def dismiss_aux(self):
        if self.busy:
            self.cancel()
        else:
            self.end_aux()
            self.info()

    def escape(self, _=None):
        if self.busy or self.aux:
            self.dismiss_aux()
        elif self.msg:
            self.info()
        else:
            self.field.delete("1.0", "end")
        return "break"

    def start(self, upload):
        if self.busy:
            return "break"
        self.hide_tip()
        if not self.label or self.aux == "peer":
            self.begin_aux("peer", self.value.get())
            return "break"
        try:
            parse_many(self.text(), upload)
            if upload:
                if self.aux == "folder":
                    self.send_on_confirm = True
                    return self.submit()
                folder = self.remote.get(self.peer_id())
                if not folder:
                    self.edit_dest(send=True)
                    return "break"
            else:
                if not self.download or not Path(self.download).is_dir():
                    if not self.choose():
                        return "break"
                folder = self.download
        except Problem as exc:
            self.info(str(exc), True)
            return "break"
        self.end_aux()
        self.field.configure(state="disabled")
        self.busy = Transfer(dict(lang=self.language, label=self.label, auto=not self.manual,
                                  upload=upload, text=self.text(), folder=folder))
        self.info(tr("준비 중…"))
        return "break"

    def cancel(self):
        if self.busy:
            self.busy.cancel()
            self.end_aux()
            self.info(tr("전송 취소")+"…")

    def tick(self):
        if self.closing:
            return
        if self.scanning and not self.found.empty():
            self.peers = self.found.get()
            self.scanning = False
            if not self.busy and not self.manual and not self.aux:
                if self.label not in self.peers:
                    self.label = ""
                if len(self.peers) == 1:
                    peer = self.peers[0]
                    if not self.text().strip() or self.last_id in ("", split_label(peer)[0]):
                        self.label = peer
                        self.last_id = self.peer_id()
                self.draw()
        if self.busy:
            for _ in range(80):
                try:
                    kind, value = self.busy.messages.get_nowait()
                except queue.Empty:
                    break
                if kind in ("ok", "error", "cancel"):
                    self.busy = None
                    self.field.configure(state="normal")
                    self.end_aux()
                    self.info(value, kind == "error", clear=kind != "error")
                    break
                if self.busy.stopped.is_set():
                    continue
                if kind == "auth":
                    if value:
                        self.begin_aux(value)
                    else:
                        self.end_aux()
                        self.draw()
                elif kind == "status":
                    self.info(value)
        self.root.after(60, self.tick)

    def close(self):
        if not self.closing:
            self.closing = True
            self.hide_tip()
            self.value.set("")
            if self.busy:
                self.busy.cancel()
                self.root.withdraw()
                self.busy.thread.join(5)
            self.root.destroy()

    def run(self):
        self.root.after(7000, self.rescan)
        self.root.mainloop()
