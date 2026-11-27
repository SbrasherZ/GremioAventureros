"""Shared turn queue so parallel sessions never use Unity or Blender at the same time.

  python herramientas/cola.py tomar   <unity|blender> <who> [minutes]   waits for the turn (run in background)
  python herramientas/cola.py renovar <unity|blender> <who> [minutes]
  python herramientas/cola.py soltar  <unity|blender> <who>
  python herramientas/cola.py estado
  python herramientas/cola.py prueba                                    self-check

First come, first served. A turn expires after its minutes so a dead session never blocks the rest.
"""
import json
import os
import re
import sys
import tempfile
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent / "Juego" / "Logs" / "cola"
RESOURCES = ("unity", "blender")
# short Unity turns: only apply, compile, test and commit; code is written outside Juego/
DEFAULT_MINUTES = {"unity": 15, "blender": 45}
MAX_MINUTES = {"unity": 20, "blender": 60}
POLL_SECONDS = 15
DEAD_WAITER_SECONDS = 180  # a waiter touches its ticket every poll


def turn_minutes(resource, asked=None):
    return min(DEFAULT_MINUTES[resource] if asked is None else asked, MAX_MINUTES[resource])


def holder(folder):
    try:
        return json.loads((folder / "turno.json").read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return None


def waiting(folder):
    tickets = []
    for ticket in sorted(folder.glob("espera_*")):
        try:
            if time.time() - ticket.stat().st_mtime > DEAD_WAITER_SECONDS:
                ticket.unlink()
            else:
                tickets.append(ticket)
        except OSError:
            pass
    return tickets


def write_turn(path, who, minutes, mode="w"):
    with open(path, mode, encoding="utf-8") as file:
        json.dump({"who": who, "until": time.time() + minutes * 60}, file)


def take(resource, who, minutes, root=ROOT, poll=POLL_SECONDS):
    folder = root / resource
    folder.mkdir(parents=True, exist_ok=True)
    lock = folder / "turno.json"
    # the coordinator goes to the front of the line, for maintenance such as restarting a bloated editor
    ticket = folder / f"espera_{0 if who == 'coordinador' else time.time_ns():020d}_{who}"
    while True:
        current = holder(folder)
        if current and current["who"] == who:
            write_turn(lock, who, minutes)
            ticket.unlink(missing_ok=True)
            return
        ticket.touch()
        queue = waiting(folder)
        if queue and queue[0] == ticket:  # only the first in line may clear or take the turn
            if lock.exists() and (not current or current["until"] < time.time()):
                print(f"expired turn of {current and current['who']} removed", flush=True)
                lock.unlink(missing_ok=True)
            try:
                write_turn(lock, who, minutes, "x")
                ticket.unlink(missing_ok=True)
                return
            except FileExistsError:
                pass
        time.sleep(poll)


def renew(resource, who, minutes, root=ROOT):
    current = holder(root / resource)
    if not current or current["who"] != who:
        return False
    write_turn(root / resource / "turno.json", who, minutes)
    return True


def release(resource, who, root=ROOT):
    current = holder(root / resource)
    if not current or current["who"] != who:
        return False
    (root / resource / "turno.json").unlink(missing_ok=True)
    return True


def status(root=ROOT):
    lines = []
    for resource in RESOURCES:
        current = holder(root / resource)
        text = "libre"
        if current:
            left = (current["until"] - time.time()) / 60
            text = f"{current['who']} ({left:.0f} min)" if left > 0 else f"vencido ({current['who']})"
        queue = [t.name.split("_", 2)[2] for t in waiting(root / resource)] if (root / resource).exists() else []
        lines.append(f"{resource}: {text}; en espera: {', '.join(queue) or 'nadie'}")
    return "\n".join(lines)


def self_check():
    assert turn_minutes("unity") == 15 and turn_minutes("unity", 90) == 20 and turn_minutes("blender", 5) == 5
    with tempfile.TemporaryDirectory() as temp:
        root = Path(temp)
        take("unity", "a", 1, root, 0.01)
        assert holder(root / "unity")["who"] == "a"
        assert not release("unity", "b", root) and not renew("unity", "b", 1, root)
        assert renew("unity", "a", 0, root)
        time.sleep(0.05)
        take("unity", "b", 1, root, 0.01)  # takes over the expired turn
        assert holder(root / "unity")["who"] == "b" and release("unity", "b", root)
        assert holder(root / "unity") is None and not waiting(root / "unity")
    print("ok")


def main(args):
    if args == ["estado"]:
        print(status())
        return 0
    if args == ["prueba"]:
        self_check()
        return 0
    if len(args) not in (3, 4) or args[0] not in ("tomar", "renovar", "soltar") or args[1] not in RESOURCES \
            or not re.fullmatch(r"[\w-]+", args[2]):
        print(__doc__)
        return 2
    action, resource, who = args[:3]
    minutes = turn_minutes(resource, float(args[3]) if len(args) == 4 else None)
    if action == "tomar":
        take(resource, who, minutes)
        print(f"turno de {resource} para {who} ({minutes:.0f} min)")
        return 0
    done = renew(resource, who, minutes) if action == "renovar" else release(resource, who)
    print("hecho" if done else f"{who} no tiene el turno de {resource}")
    return 0 if done else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
