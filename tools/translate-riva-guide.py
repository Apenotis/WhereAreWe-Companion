
"""Translate data exported by AdapterChecks locally with a German->English Argos model."""
import argparse
import json
import re
import shutil
import tempfile
import zipfile
from pathlib import Path

import ctranslate2
import sentencepiece

parser = argparse.ArgumentParser()
parser.add_argument("strings", type=Path)
parser.add_argument("model", type=Path)
parser.add_argument("output", type=Path)
args = parser.parse_args()
source = json.loads(args.strings.read_text(encoding="utf-8-sig"))
if not source or len(source) > 2000 or any(not re.fullmatch(r"[A-F0-9]{64}", k) or not v.strip() for k, v in source.items()):
    raise SystemExit("Invalid walkthrough source")
required = {"model.bin", "config.json", "shared_vocabulary.json", "source_vocabulary.json",
            "target_vocabulary.json", "shared_vocabulary.txt", "source_vocabulary.txt", "target_vocabulary.txt"}
with tempfile.TemporaryDirectory(prefix="riva-translation-") as temp, zipfile.ZipFile(args.model) as package:
    root = Path(temp)
    (root / "model").mkdir()
    for entry in package.infolist():
        parts = entry.filename.split("/")
        if parts[-1] == "sentencepiece.model":
            destination = root / "sentencepiece.model"
        elif len(parts) == 3 and parts[1] == "model" and parts[2] in required:
            destination = root / "model" / parts[2]
        else:
            continue
        if entry.file_size > 600_000_000 or destination.exists():
            raise SystemExit("Unexpected translation package")
        with package.open(entry) as stream, destination.open("wb") as file:
            shutil.copyfileobj(stream, file)
    tokenizer = sentencepiece.SentencePieceProcessor(model_file=str(root / "sentencepiece.model"))
    translator = ctranslate2.Translator(str(root / "model"), device="cpu",
                                        compute_type="int8", intra_threads=4)
    translations = {}
    items = list(source.items())
    for i in range(0, len(items), 48):
        batch = items[i:i+48]
        tokens = [tokenizer.encode(text, out_type=str) for _, text in batch]
        output = translator.translate_batch(tokens, beam_size=2, max_batch_size=2048, batch_type="tokens",
                                             max_input_length=1024, max_decoding_length=1024,
                                             repetition_penalty=1.1)
        for (key, source_text), value in zip(batch, output, strict=True):
            text = tokenizer.decode(value.hypotheses[0]).strip()
            if "Boronsacker" in source_text:
                text = re.sub(r"\b(?:Boron's (?:Acre|Field)|Boron(?:s)?(?:acker|aker)|Boron Field)\b", "Boron's Field", text, flags=re.I)
            if "Abendstern" in source_text:
                text = re.sub(r"\bEvening Star\b", "Even Star", text, flags=re.I)
            if "Windsbraut" in source_text:
                text = re.sub(r"\b(?:Wind(?:'s)? Bride|Wind Bride|Windsbraut)\b", "Wind's Bride", text, flags=re.I)
            if not text:
                raise SystemExit(f"Empty translation at {key}")
            translations[key] = text
        print(f"{len(translations)}/{len(items)}", flush=True)
args.output.parent.mkdir(parents=True, exist_ok=True)
staged = args.output.with_suffix(".tmp")
staged.write_text(json.dumps(translations, ensure_ascii=False), encoding="utf-8")
staged.replace(args.output)

