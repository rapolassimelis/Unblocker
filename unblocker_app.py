import tkinter as tk
import subprocess
import tempfile
import os
import sys

# ── embedded bat content ──────────────────────────────────────────────────────
BAT_CONTENT = r"""@echo off
net session >nul 2>&1
if %errorLevel% neq 0 (
    powershell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)
sc config WpcMonSvc start= disabled
net stop WpcMonSvc
taskkill /f /im WpcMon.exe
exit
"""

# ── skull made of dots (25 wide × 17 tall) ───────────────────────────────────
SKULL = [
    "  . . . . . . . . . . . . .  ",
    " .                         . ",
    ".   . .           . .       .",
    ".  . . .         . . .      .",
    ".   . .           . .       .",
    ".                           .",
    ".     . . . . . . . . .     .",
    ".   .                   .   .",
    ".  .                     .  .",
    ".   .                   .   .",
    ".     . . . . . . . . .     .",
    ".                           .",
    " .   . . .       . . .     . ",
    "  .   . .         . .     .  ",
    "   . . . . . . . . . . . .   ",
    "    .                   .    ",
    "     . . . . . . . . . .     ",
]

BG       = "#0a1a0a"   # very dark green
FG_DOT   = "#00ff41"   # matrix green
BTN_BG   = "#003300"
BTN_FG   = "#00ff41"
BTN_ACT  = "#005500"


def run_bat():
    """Write bat to a temp file and launch it elevated via PowerShell."""
    fd, path = tempfile.mkstemp(suffix=".bat")
    try:
        with os.fdopen(fd, "w") as f:
            f.write(BAT_CONTENT)
        # RunAs triggers UAC; wait=False so the GUI stays responsive
        subprocess.Popen(
            ["powershell", "-WindowStyle", "Hidden",
             "-Command", f"Start-Process '{path}' -Verb RunAs -Wait"],
            creationflags=subprocess.CREATE_NO_WINDOW
        )
    except Exception as e:
        tk.messagebox.showerror("Error", str(e))


def build_ui():
    root = tk.Tk()
    root.title("Unblocker")
    root.configure(bg=BG)
    root.resizable(False, False)

    # ── skull canvas ─────────────────────────────────────────────────────────
    cell = 14          # px per dot cell
    cols = len(SKULL[0])
    rows = len(SKULL)
    cw   = cols * cell
    ch   = rows * cell

    canvas = tk.Canvas(root, width=cw, height=ch, bg=BG,
                       highlightthickness=0)
    canvas.pack(padx=20, pady=(24, 8))

    for r, line in enumerate(SKULL):
        for c, ch_ in enumerate(line):
            if ch_ == ".":
                x = c * cell + cell // 2
                y = r * cell + cell // 2
                r2 = cell // 2 - 2
                canvas.create_oval(x - r2, y - r2, x + r2, y + r2,
                                   fill=FG_DOT, outline="")

    # ── label ─────────────────────────────────────────────────────────────────
    tk.Label(root, text="U N B L O C K E R", bg=BG, fg=FG_DOT,
             font=("Courier", 13, "bold")).pack(pady=(0, 12))

    # ── switch button ─────────────────────────────────────────────────────────
    btn = tk.Button(
        root, text="Switch",
        bg=BTN_BG, fg=BTN_FG,
        activebackground=BTN_ACT, activeforeground=BTN_FG,
        font=("Courier", 16, "bold"),
        relief="flat", bd=0,
        padx=40, pady=14,
        cursor="hand2",
        command=run_bat
    )
    btn.pack(pady=(0, 28))

    # subtle hover effect
    btn.bind("<Enter>", lambda e: btn.config(bg=BTN_ACT))
    btn.bind("<Leave>", lambda e: btn.config(bg=BTN_BG))

    # centre window on screen
    root.update_idletasks()
    w = root.winfo_width()
    h = root.winfo_height()
    x = (root.winfo_screenwidth()  - w) // 2
    y = (root.winfo_screenheight() - h) // 2
    root.geometry(f"+{x}+{y}")

    root.mainloop()


if __name__ == "__main__":
    build_ui()
