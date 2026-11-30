#!/usr/bin/env python3
"""Pose Trace report: per NPC of a harness run, its reactions, its POSE JUMP lines and the largest change from one
frame to the next of every traced value (Height, Injured, IK hand weights; head, hands and hips in the NPC's own space).

    tools/pose-report.py artifacts/harness/<run>/<scenario>/Player.log [--json out.json]

Reads the lines the mod writes with Pose Trace on (src/ThroatBalls/PoseTracer.cs). Height and Injured count only between
two frames in which he stands (Ragdoll.SetState writes the height itself), the body parts only while he reacts and
stands, as the mod's own jump check does (Logic/PoseTrace.cs).
"""
import json
import math
import re
import sys
from collections import OrderedDict

PREFIX = "[ThroatBalls] "
POSE = re.compile(r"POSE \| (?P<npc>.+?) \| (?P<phase>[^|]+?) \| t (?P<t>[-\d.]+) \| h (?P<h>[-\d.]+) \| inj (?P<inj>[-\d.]+)"
                  r" \| wl (?P<wl>[-\d.]+) \| wr (?P<wr>[-\d.]+) \| (?P<state>standing|ragdoll)"
                  r" \| head (?P<head>\S+) \| lh (?P<lh>\S+) \| rh (?P<rh>\S+) \| hips (?P<hips>\S+)")
JUMP = re.compile(r"POSE JUMP \| (?P<npc>.+?) \| (?P<phase>[^|]+?) \| (?P<what>.+)$")
EVENT = re.compile(r"REACTION \| (?P<npc>.+?) \| (?P<what>.+?)(?: \||$)")
HANDS = re.compile(r"HANDS \| (?P<npc>.+?) \| (?P<what>.+)$")

VALUES = ("h", "inj", "wl", "wr")
BONES = ("head", "lh", "rh", "hips")
NAMES = {"h": "height", "inj": "injured", "wl": "left hand weight", "wr": "right hand weight",
         "head": "head (m)", "lh": "left hand (m)", "rh": "right hand (m)", "hips": "hips (m)"}
REACTING = ("Throat", "Groin", "Down")


def vec(text):
    return tuple(float(x) for x in text.split(","))


def read(path):
    npcs = OrderedDict()

    def npc(name):
        return npcs.setdefault(name, {"events": [], "hands": [], "jumps": [], "frames": []})

    with open(path, encoding="utf-8", errors="replace") as log:
        for raw in log:
            at = raw.find(PREFIX)
            if at < 0:
                continue
            line = raw[at + len(PREFIX):].rstrip()
            m = POSE.match(line)
            if m:
                frame = {k: float(m[k]) for k in ("t",) + VALUES}
                frame.update({k: vec(m[k]) for k in BONES})
                frame["phase"] = m["phase"]
                frame["standing"] = m["state"] == "standing"
                npc(m["npc"])["frames"].append(frame)
                continue
            m = JUMP.match(line)
            if m:
                npc(m["npc"])["jumps"].append(m["phase"] + ": " + m["what"])
                continue
            m = EVENT.match(line)
            if m and (" start" in m["what"] or " end (" in m["what"] or "longer" in m["what"] or "down (ragdoll)" in m["what"]
                      or "set by something else" in m["what"] or "stopped" in m["what"]):
                npc(m["npc"])["events"].append(m["what"])
                continue
            m = HANDS.match(line)
            if m:
                npc(m["npc"])["hands"].append(m["what"])
    return npcs


def steps(frames):
    """Largest change from one frame to the next of each value, with the phase where it happened."""
    best = {k: (0.0, "") for k in VALUES + BONES}
    for a, b in zip(frames, frames[1:]):
        if b["t"] <= a["t"] or b["t"] - a["t"] > 0.25:
            continue  # not consecutive frames (a new trace after a pause)
        standing = a["standing"] and b["standing"]
        for k in VALUES:
            if k in ("h", "inj") and not standing:
                continue
            d = abs(b[k] - a[k])
            if d > best[k][0]:
                best[k] = (d, b["phase"])
        if standing and a["phase"] in REACTING:
            for k in BONES:
                d = math.dist(a[k], b[k])
                if d > best[k][0]:
                    best[k] = (d, b["phase"])
    return best


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    npcs = read(argv[1])
    report = []
    for name, data in npcs.items():
        if not data["frames"] and not data["jumps"]:
            continue
        frames = data["frames"]
        best = steps(frames)
        fps = (len(frames) - 1) / (frames[-1]["t"] - frames[0]["t"]) if len(frames) > 1 and frames[-1]["t"] > frames[0]["t"] else 0.0
        report.append({
            "npc": name,
            "events": data["events"],
            "hands": data["hands"],
            "jumps": data["jumps"],
            "frames": len(frames),
            "fps": round(fps, 1),
            "max_step": {NAMES[k]: {"step": round(v[0], 4), "phase": v[1]} for k, v in best.items()},
        })
    for entry in report:
        print("## " + entry["npc"] + f"  ({entry['frames']} frames, {entry['fps']} fps)")
        print("   reactions: " + " / ".join(entry["events"]))
        print(f"   POSE JUMP lines: {len(entry['jumps'])}")
        for jump in entry["jumps"][:12]:
            print("     - " + jump)
        if len(entry["jumps"]) > 12:
            print(f"     ... {len(entry['jumps']) - 12} more")
        print("   largest step per frame: " + ", ".join(
            f"{k} {v['step']:.3f}" + (f" ({v['phase']})" if v["phase"] else "") for k, v in entry["max_step"].items()))
    if "--json" in argv:
        with open(argv[argv.index("--json") + 1], "w", encoding="utf-8") as out:
            json.dump(report, out, indent=1)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
