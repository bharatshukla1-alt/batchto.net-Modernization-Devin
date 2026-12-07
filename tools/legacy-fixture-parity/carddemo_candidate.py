#!/usr/bin/env python3
"""Candidate adapter for ts-cobol-carddemo tools/parity/run_candidate.py.

Runs the .NET batch host on a golden fixture and writes outputs in the recorded format.
Fixture inputs are ASCII text (GnuCOBOL estate); the host reads/writes IBM037, so text and
zoned bytes are transcoded at the boundary while COMP-3 bytes pass through unchanged.
Run from the ts-cobol-carddemo root with CANDIDATE="python3 <this file>".
"""
from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, os.getcwd())
from tools.parity.copybook import parse_copybook  # noqa: E402

HOST = Path(os.environ.get("CARDDEMO_HOST_DLL", Path(__file__).resolve().parents[2]
                           / "dotnet/src/CardDemo.Host/bin/Release/net8.0/CardDemo.Host.dll"))
LRECL = {"ACCTDATA": 300, "CARDDATA": 150, "CARDXREF": 50, "CUSTDATA": 500,
         "TCATBALF": 50, "DISCGRP": 50, "TRANCATG": 60, "TRANTYPE": 60}
JOBS = {"read-masters": {"READACCT": "STEP05", "READCARD": "STEP05"},
        "interest": {"INTCALC": "STEP15"}}
HEX = {"AWS.M2.CARDDEMO.ACCTDATA.PSCOMP": ("READACCT-OUT", 107),
       "AWS.M2.CARDDEMO.ACCTDATA.ARRYPS": ("READACCT-ARRAY", 110)}
FIXED = {"AWS.M2.CARDDEMO.ACCTDATA.VSAM.KSDS": 300, "AWS.M2.CARDDEMO.SYSTRAN.G0001V00": 350}


def to_ebcdic(src: Path, dst: Path) -> None:
    lrecl = LRECL[src.name.split(".")[3]]
    with dst.open("wb") as out:
        for line in src.read_text(encoding="latin-1").splitlines():
            out.write(line.ljust(lrecl)[:lrecl].encode("cp037"))


def hex_record(layout: str, rec: bytes) -> str:
    buf = bytearray(rec)
    for f in parse_copybook(layout):
        if f.kind in ("text", "display"):
            buf[f.offset:f.offset + f.length] = rec[f.offset:f.offset + f.length].decode("cp037").encode("latin-1")
    return buf.hex()


def vb_lines(data: bytes) -> list[str]:
    lines, i = [], 0
    while i < len(data):
        n = int.from_bytes(data[i:i + 2], "big")
        lines.append(data[i + 4:i + n].decode("cp037"))
        i += n
    return lines


def main() -> int:
    p = argparse.ArgumentParser()
    for o in ("chain", "case", "input", "out", "clock"):
        p.add_argument(f"--{o}", required=True)
    a = p.parse_args()
    jobs = JOBS[a.chain]
    out = Path(a.out)
    with tempfile.TemporaryDirectory() as tmp:
        data, run = Path(tmp, "data"), Path(tmp, "run")
        data.mkdir()
        for f in Path(a.input).glob("*.txt"):
            to_ebcdic(f, data / f.stem)
        res = subprocess.run(["dotnet", str(HOST), "run", *jobs, "--data", str(data), "--out", str(run),
                              "--parm", "2022071800", "--clock", a.clock], capture_output=True, text=True)
        if not run.exists():
            sys.stderr.write(res.stdout + res.stderr)
            return 1
        (out / "datasets").mkdir(parents=True, exist_ok=True)
        (out / "sysout").mkdir(parents=True, exist_ok=True)
        for dsn, (layout, lrecl) in HEX.items():
            if (run / dsn).exists():
                raw = (run / dsn).read_bytes()
                recs = [raw[i:i + lrecl] for i in range(0, len(raw), lrecl)]
                (out / "datasets" / f"{dsn}.txt").write_text("".join(hex_record(layout, r) + "\n" for r in recs))
        vb = run / "AWS.M2.CARDDEMO.ACCTDATA.VBPS"
        if vb.exists():
            (out / "datasets" / "AWS.M2.CARDDEMO.ACCTDATA.VBPS.txt").write_text(
                "".join(l + "\n" for l in vb_lines(vb.read_bytes())), encoding="latin-1")
        for dsn, lrecl in FIXED.items():
            if (run / dsn).exists() and a.chain == "interest":
                raw = (run / dsn).read_bytes()
                (out / "datasets" / f"{dsn}.txt").write_text(
                    "".join(raw[i:i + lrecl].decode("cp037") + "\n" for i in range(0, len(raw), lrecl)), encoding="latin-1")
        rc = {}
        ledger = [json.loads(l) for l in (run / "MMP_RUN_LEDGER.jsonl").read_text().splitlines() if l.strip()]
        for job, step in jobs.items():
            sysout = run / f"{job}.SYSOUT.txt"
            if sysout.exists():
                (out / "sysout" / f"{job}.{step}.txt").write_text(sysout.read_text())
            codes = [e.get("ReturnCode", e.get("returnCode", e.get("Rc", 0))) for e in ledger
                     if str(e.get("Workload", "")).upper() == job and e.get("ReturnCode", -1) >= 0]
            code = int(codes[-1]) if codes else res.returncode
            rc[job] = {"maxrc": code, "steps": {step: code}}
        (out / "rc.json").write_text(json.dumps(rc, indent=1))
    return 0


if __name__ == "__main__":
    sys.exit(main())
