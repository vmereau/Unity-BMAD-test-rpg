"""Find the words of a voice recording and when each one is said, locally (spec-voice-clip-tools).

Started by the editor window Tools/Audio/NPC Voices, with the playtest environment (see Tools/Playtest/transcribe.py):

    Tools/Playtest/.venv/Scripts/python.exe Tools/Voices/recognise.py <recording.mp3> <decoded.wav> <words.json>

decoded.wav   written: the recording as 16-bit mono at its own sample rate
words.json    {"sha1", "model", "version", "words": [{"text", "start", "end"}]}: written, or reused when it was made from the same
              recording, so cutting a recording again gives the same clips

Cutting, trimming and levelling are done in C# (Assets/_Game/Editor/Audio/Voices), where they are tested.
"""

import argparse
import hashlib
import json
import wave
from pathlib import Path

WHISPER_RATE = 16000
VERSION = 2  # raise it when the same recording can give other words: saved ones are then made again
FRAME_SECONDS = 0.02
QUIET = 0.0045  # of the peak, as in VoiceCutter.cs
PAUSE_SECONDS = 0.2
WORD_SLACK_SECONDS = 0.15  # how far a word's times can be off
UNHEARD_SECONDS = 0.25  # sound longer than this without words is listened to again


def decode(path: Path, rate: int | None = None):
    """The file as mono float32 samples at the given sample rate (default: its own), and that rate."""
    import av
    import numpy as np

    with av.open(str(path)) as container:
        resampler, parts = None, []
        for frame in container.decode(audio=0):
            if resampler is None:
                rate = rate or frame.sample_rate
                resampler = av.AudioResampler(format="flt", layout="mono", rate=rate)
            parts += [f.to_ndarray().ravel() for f in resampler.resample(frame)]
        if resampler is None:
            raise ValueError(f"{path.name}: no sound in this file")
        parts += [f.to_ndarray().ravel() for f in resampler.resample(None)]
    return np.concatenate(parts).astype(np.float32), rate


def write_wav(path: Path, audio, rate: int) -> None:
    import numpy as np

    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes((np.clip(audio, -1, 1) * 32767).round().astype("<i2").tobytes())


def stretches(flags, shortest: float) -> list[tuple[float, float]]:
    """Start and end (s) of the runs of true frames lasting at least `shortest` seconds."""
    found, start = [], None
    for i, flag in enumerate([*flags, False]):
        if flag and start is None:
            start = i
        elif not flag and start is not None:
            if (i - start) * FRAME_SECONDS >= shortest - 1e-6:
                found.append((start * FRAME_SECONDS, i * FRAME_SECONDS))
            start = None
    return found


def unheard(sound, words: list[dict]) -> list[tuple[float, float]]:
    """Stretches of sound without any word. `sound` = per frame, whether there is any."""
    left = sound.copy()
    for w in words:
        if w["end"] - w["start"] < FRAME_SECONDS:
            continue  # a word squeezed to nothing covers nothing
        left[int(max(0, w["start"] - WORD_SLACK_SECONDS) / FRAME_SECONDS):int((w["end"] + WORD_SLACK_SECONDS) / FRAME_SECONDS) + 1] = False
    return stretches(left, UNHEARD_SECONDS)


def listen_again(audio, words: list[dict], transcribe) -> list[dict]:
    """The model works in windows of 30 s and can skip what falls on their edges: give it each stretch of sound it left
    without words again, on its own, from pause to pause. Kept only when it then hears more of it."""
    import numpy as np

    size = int(FRAME_SECONDS * WHISPER_RATE)
    frames = audio[:len(audio) // size * size].reshape(-1, size)
    sound = np.abs(frames).max(axis=1) > np.abs(audio).max() * QUIET
    total = len(sound) * FRAME_SECONDS
    cuts = [0.0] + [(a + b) / 2 for a, b in stretches(~sound, PAUSE_SECONDS)] + [total]

    parts: list[list[float]] = []
    for a, b in unheard(sound, words):
        # One second of margin, so that the words cut in half beside it are heard again too.
        start, end = max(c for c in cuts if c <= max(0, a - 1)), min(c for c in cuts if c >= min(total, b + 1))
        if parts and start <= parts[-1][1]:
            parts[-1][1] = max(end, parts[-1][1])
        else:
            parts.append([start, end])

    for start, end in parts:
        again = [{"text": w["text"], "start": round(w["start"] + start, 3), "end": round(w["end"] + start, 3)}
                 for w in transcribe(audio[int(start * WHISPER_RATE):int(end * WHISPER_RATE)])]
        others = [w for w in words if not start <= (w["start"] + w["end"]) / 2 < end]
        merged = sorted(others + again, key=lambda w: w["start"])
        before, after = (sum(b - a for a, b in unheard(sound, w)) for w in (words, merged))
        print(f"listened again to {start:.1f}-{end:.1f} s: {before:.1f} s without words, now {after:.1f} s")
        if after < before:
            words = merged
    return words


def recognise(audio, model_name: str) -> list[dict]:
    from faster_whisper import WhisperModel

    model = WhisperModel(model_name, device="cpu", compute_type="int8")

    def transcribe(part) -> list[dict]:
        # No earlier text as context: the lines have nothing to do with each other, and it makes the model repeat itself.
        segments, _ = model.transcribe(part, language="en", beam_size=5, word_timestamps=True,
                                       condition_on_previous_text=False)
        return [{"text": w.word.strip(), "start": round(float(w.start), 3), "end": round(float(w.end), 3)}
                for s in segments for w in s.words]

    return listen_again(audio, transcribe(audio), transcribe)


def is_up_to_date(words_file: Path, sha1: str, model: str) -> bool:
    try:
        saved = json.loads(words_file.read_text(encoding="utf-8"))
        return saved["sha1"] == sha1 and saved["model"] == model and saved["version"] == VERSION
    except (OSError, ValueError, KeyError):
        return False


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("recording", type=Path)
    parser.add_argument("decoded", type=Path)
    parser.add_argument("words", type=Path)
    parser.add_argument("--model", default="small", help="Whisper model size (tiny, base, small, medium, large-v3)")
    args = parser.parse_args()

    audio, rate = decode(args.recording)
    write_wav(args.decoded, audio, rate)

    sha1 = hashlib.sha1(args.recording.read_bytes()).hexdigest()
    if is_up_to_date(args.words, sha1, args.model):
        print(f"{args.words.name} is up to date")
        return
    words = recognise(decode(args.recording, WHISPER_RATE)[0], args.model)
    unfinished = args.words.with_suffix(".tmp")
    unfinished.write_text(json.dumps({"sha1": sha1, "model": args.model, "version": VERSION, "words": words}, indent=1, ensure_ascii=False) + "\n",
                          encoding="utf-8")
    unfinished.replace(args.words)
    print(f"{len(words)} words in {len(audio) / rate:.1f} s")


if __name__ == "__main__":
    main()
