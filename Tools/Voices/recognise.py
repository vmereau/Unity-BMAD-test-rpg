"""Find the words of a voice recording and when each one is said, locally (spec-voice-clip-tools).

Started by the editor window Tools/Audio/NPC Voices, with the playtest environment (see Tools/Playtest/transcribe.py):

    Tools/Playtest/.venv/Scripts/python.exe Tools/Voices/recognise.py <recording.mp3> <decoded.wav> <words.json>

decoded.wav   written: the recording as 16-bit mono at its own sample rate
words.json    {"sha1", "model", "words": [{"text", "start", "end"}]}: written, or reused when it was made from the same
              recording, so cutting a recording again gives the same clips

Cutting, trimming and levelling are done in C# (Assets/_Game/Editor/Audio/Voices), where they are tested.
"""

import argparse
import hashlib
import json
import wave
from pathlib import Path

WHISPER_RATE = 16000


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


def recognise(audio, model_name: str) -> list[dict]:
    from faster_whisper import WhisperModel

    model = WhisperModel(model_name, device="cpu", compute_type="int8")
    # No earlier text as context: the lines have nothing to do with each other, and it makes the model repeat itself.
    segments, _ = model.transcribe(audio, language="en", beam_size=5, word_timestamps=True,
                                   condition_on_previous_text=False)
    return [{"text": w.word.strip(), "start": round(float(w.start), 3), "end": round(float(w.end), 3)}
            for s in segments for w in s.words]


def is_up_to_date(words_file: Path, sha1: str, model: str) -> bool:
    try:
        saved = json.loads(words_file.read_text(encoding="utf-8"))
        return saved["sha1"] == sha1 and saved["model"] == model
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
    unfinished.write_text(json.dumps({"sha1": sha1, "model": args.model, "words": words}, indent=1, ensure_ascii=False) + "\n",
                          encoding="utf-8")
    unfinished.replace(args.words)
    print(f"{len(words)} words in {len(audio) / rate:.1f} s")


if __name__ == "__main__":
    main()
