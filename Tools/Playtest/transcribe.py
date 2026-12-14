"""Transcribe playtest voice notes (note-NNN.wav) to note-NNN.txt, locally with faster-whisper on the CPU.

Runs from a persistent, gitignored venv (create it once, from the project root):

    uv venv --python 3.12 Tools/Playtest/.venv
    uv pip install --python Tools/Playtest/.venv/Scripts/python.exe faster-whisper
    Tools/Playtest/.venv/Scripts/python.exe Tools/Playtest/transcribe.py [session_dir] [--model small] [--force]

Not `uv run --with faster-whisper`: its throwaway environment fails about one run in three on this machine
("os error -2147024786" while uv copies python.exe, likely the antivirus scanning it).

Without session_dir, every folder in PlaytestSessions/ is scanned (a session past midnight spans two dated folders).
Notes that already have a .txt are skipped unless --force; a clip that fails gets no .txt and is retried on the next run.
The language is detected per clip (French and English both work); the transcript is written as spoken.
Used by the perso:playtest-triage command.
"""

import argparse
import sys
import wave
from pathlib import Path

SESSIONS_ROOT = Path("PlaytestSessions")
WHISPER_RATE = 16000


def read_wav(path: Path):
    """The game's PCM16 WAV as float32 mono at 16 kHz (the recorder already writes 16 kHz mono; the resample is a plain
    linear fallback for other files, with no anti-alias filter). Decoded here rather than by faster-whisper, whose PyAV
    decoder breaks whenever a newer av release changes av.open()'s arguments."""
    import numpy as np

    with wave.open(str(path), "rb") as w:
        if w.getsampwidth() != 2:
            raise ValueError(f"{path.name}: expected 16-bit PCM, got {8 * w.getsampwidth()}-bit")
        rate, channels = w.getframerate(), w.getnchannels()
        audio = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float32) / 32768.0
    if channels > 1:
        audio = audio.reshape(-1, channels).mean(axis=1)
    if rate != WHISPER_RATE and len(audio) > 0:
        target = np.arange(0, len(audio), rate / WHISPER_RATE)
        audio = np.interp(target, np.arange(len(audio)), audio).astype(np.float32)
    return audio


def note_number(clip: Path) -> int:
    try:
        return int(clip.stem.split("-", 1)[1])
    except (IndexError, ValueError):
        return sys.maxsize


def pending_clips(session: Path, force: bool) -> list[Path]:
    clips = sorted(session.glob("note-*.wav"), key=note_number)  # numeric: note-1000 after note-999
    return [c for c in clips if force or not c.with_suffix(".txt").exists()]


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("session_dir", nargs="?", type=Path,
                        help="one session folder (default: every folder in PlaytestSessions/ with untranscribed clips)")
    parser.add_argument("--model", default="small", help="Whisper model size (tiny, base, small, medium, large-v3)")
    parser.add_argument("--language", default=None, help="force a language code (default: detect per clip)")
    parser.add_argument("--force", action="store_true", help="re-transcribe notes that already have a .txt")
    args = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")  # transcripts hold accents; the Windows console default is cp1252

    if args.session_dir:
        if not args.session_dir.is_dir():
            sys.exit(f"Not a folder: {args.session_dir}")
        sessions = [args.session_dir]
    else:
        if not SESSIONS_ROOT.is_dir():
            sys.exit(f"No {SESSIONS_ROOT}/ folder here: run from the project root, or pass a session folder.")
        sessions = sorted(p for p in SESSIONS_ROOT.iterdir() if p.is_dir())

    work = [(s, pending_clips(s, args.force)) for s in sessions]
    for session, todo in work:
        print(f"Session {session}: {len(todo)} clip(s) to transcribe")
    if not any(todo for _, todo in work):
        return

    from faster_whisper import WhisperModel  # imported late so --help works without the package

    model = WhisperModel(args.model, device="cpu", compute_type="int8")
    failed = 0
    for _, todo in work:
        for clip in todo:
            # One bad clip must not stop the batch. No .txt is written for it, so a rerun retries it.
            try:
                segments, info = model.transcribe(read_wav(clip), language=args.language, beam_size=5, vad_filter=True)
                text = " ".join(s.text.strip() for s in segments).strip()
            except Exception as e:  # noqa: BLE001 — report and continue
                failed += 1
                print(f"{clip}: FAILED ({type(e).__name__}: {e})")
                continue
            clip.with_suffix(".txt").write_text(text + "\n", encoding="utf-8")
            print(f"{clip.name} [{info.language} {info.language_probability:.2f}, {info.duration:.1f} s]: "
                  f"{text or '(no speech detected)'}")
    if failed:
        sys.exit(f"{failed} clip(s) failed: they have no .txt")


if __name__ == "__main__":
    main()
