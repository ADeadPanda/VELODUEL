#!/usr/bin/env python3
"""
VELODUEL — Lightweight UDP Matchmaker & NAT-Relay Server
Zero external dependencies (Python 3 standard library only).

Usage:
    python matchmaker_server.py [--port 7778]

Players anywhere who enter this server's IP in the game menu and click
"FIGHT RANDOM" are automatically paired into 1v1 rooms and have their
UDP game packets relayed seamlessly without needing port forwarding.
"""

import argparse
import hmac
import json
import os
import random
import signal
import socket
import struct
import sys
import time

MM_QUEUE = 240
MM_MATCHED = 241
MM_LEAVE = 242
MM_RELAY = 243
MM_PEER_LEFT = 244
MM_BAN = 247
MM_UNBAN = 248
MM_BANNED = 249
MM_HOST_LOBBY = 250
MM_HOST_ACK = 251
MM_JOIN_CODE = 252
MM_LOBBY_ERR = 253
MM_LIST_LOBBIES = 254
MM_LOBBY_LIST = 255

NUM_MAPS = 50
CODE_ALPHABET = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ"

# Configured via container/shell environment variables (never hardcode live secrets in public source):
#   VELODUEL_ADMIN_UUIDS  = comma-separated authorized admin HWID UUIDs
#   VELODUEL_ADMIN_SECRET = shared admin ban/unban secret token
ADMIN_UUIDS = {
    u.strip().lower()
    for u in os.environ.get("VELODUEL_ADMIN_UUIDS", "").split(",")
    if u.strip()
}
ADMIN_SECRET = os.environ.get("VELODUEL_ADMIN_SECRET", "").strip()
SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
DEFAULT_BANS_FILE = os.path.join(SCRIPT_DIR, "banned_uuids.json")
BANNED_FILE = DEFAULT_BANS_FILE


def is_authorized_admin(admin_uuid, provided_secret):
    clean = (admin_uuid or "").strip().lower()
    if not clean or clean not in ADMIN_UUIDS:
        return False
    if ADMIN_SECRET:
        return hmac.compare_digest((provided_secret or "").strip(), ADMIN_SECRET)
    return True


def load_bans():
    if os.path.exists(BANNED_FILE):
        try:
            with open(BANNED_FILE, "r", encoding="utf-8") as f:
                data = json.load(f)
                if isinstance(data, dict):
                    return data
        except (OSError, ValueError):
            pass
    return {}


def save_bans(bans):
    try:
        with open(BANNED_FILE, "w", encoding="utf-8") as f:
            json.dump(bans, f, indent=2)
    except OSError:
        pass


def read_short_str(buf, offset):
    if offset >= len(buf):
        return "", offset
    length = buf[offset]
    end = min(len(buf), offset + 1 + length)
    return buf[offset + 1:end].decode("utf-8", errors="ignore"), end


def write_short_str(text):
    raw = (text or "").encode("utf-8")[:127]
    return bytes([len(raw)]) + raw


def gen_room_code(lobbies):
    for _ in range(32):
        code = "".join(random.choice(CODE_ALPHABET) for _ in range(5))
        if code not in lobbies:
            return code
    return "".join(random.choice(CODE_ALPHABET) for _ in range(5))


def resend_room_matched(sock, addr_to_room, rooms, sender):
    rid = addr_to_room.get(sender)
    if rid is None or rid not in rooms:
        return False
    a, b, _, map_id = rooms[rid]
    is_host = 1 if sender == a else 0
    try:
        sock.sendto(struct.pack("<B I B B", MM_MATCHED, rid, is_host, map_id & 0xFF), sender)
    except OSError:
        pass
    return True


def main():
    global BANNED_FILE
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(line_buffering=True)

    parser = argparse.ArgumentParser(description="VELODUEL UDP Matchmaker & NAT-Relay Server")
    parser.add_argument("--host", default="0.0.0.0", help="Bind address (default: 0.0.0.0)")
    parser.add_argument("--port", type=int, default=7778, help="UDP port (default: 7778)")
    parser.add_argument("--bans-file", default=DEFAULT_BANS_FILE, help="Path to banned_uuids.json")
    args = parser.parse_args()
    BANNED_FILE = args.bans_file

    running = True

    def handle_stop(signum, _frame):
        nonlocal running
        print(f"[VELODUEL Server] Received signal {signum}, shutting down...")
        running = False

    signal.signal(signal.SIGINT, handle_stop)
    if hasattr(signal, "SIGTERM"):
        signal.signal(signal.SIGTERM, handle_stop)

    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    try:
        sock.bind((args.host, args.port))
    except OSError as exc:
        if exc.errno == 99 and args.host != "0.0.0.0":
            print(f"[VELODUEL Server] WARNING: Cannot bind --host '{args.host}' ({exc}); falling back to 0.0.0.0:{args.port}")
            args.host = "0.0.0.0"
            sock.bind((args.host, args.port))
        else:
            print(f"[VELODUEL Server] Bind failed on {args.host}:{args.port} -> {exc}")
            raise
    sock.settimeout(0.5)

    secret_status = "ON" if ADMIN_SECRET else "OFF"
    print(f"[VELODUEL Server] Listening on UDP {args.host}:{args.port} (maps={NUM_MAPS}, admins={len(ADMIN_UUIDS)}, secret_auth={secret_status}, bans={BANNED_FILE})")

    waiting = {}      # addr -> (token, last_seen, uuid)
    lobbies = {}      # code -> {host, callsign, uuid, elo, map_id, public, ts}
    addr_to_lobby = {}
    rooms = {}        # room_id -> [addr_a, addr_b, last_active, map_id]
    addr_to_room = {} # addr -> room_id
    addr_to_uuid = {} # addr -> uuid
    banned_uuids = load_bans()
    next_room_id = 1
    last_cleanup = time.time()

    while running:
        now = time.time()

        if now - last_cleanup > 2.0:
            last_cleanup = now
            stale_wait = [a for a, (_, ts, _) in waiting.items() if now - ts > 5.0]
            for a in stale_wait:
                del waiting[a]

            stale_lobbies = [c for c, info in lobbies.items() if now - info["ts"] > 6.0]
            for c in stale_lobbies:
                info = lobbies.pop(c)
                addr_to_lobby.pop(info["host"], None)
                print(f"[Lobby {c}] Expired")

            stale_rooms = [rid for rid, (_, _, ts, _) in rooms.items() if now - ts > 30.0]
            for rid in stale_rooms:
                a, b, _, _ = rooms.pop(rid)
                addr_to_room.pop(a, None)
                addr_to_room.pop(b, None)
                for p in (a, b):
                    try:
                        sock.sendto(bytes([MM_PEER_LEFT]), p)
                    except OSError:
                        pass
                print(f"[Room {rid}] Expired due to inactivity")

        try:
            data, sender = sock.recvfrom(2048)
        except socket.timeout:
            continue
        except OSError as exc:
            print(f"[Matchmaker] Socket error: {exc}")
            continue

        if not data:
            continue

        pkt_type = data[0]

        if pkt_type == MM_QUEUE:
            token = struct.unpack("<I", data[1:5])[0] if len(data) >= 5 else 0
            player_uuid = data[5:41].decode("utf-8", errors="ignore").strip().lower() if len(data) > 5 else ""

            if player_uuid and player_uuid in banned_uuids:
                reason = banned_uuids[player_uuid].get("reason", "BANNED BY ADMIN")
                try:
                    sock.sendto(bytes([MM_BANNED]) + reason.encode("utf-8"), sender)
                except OSError:
                    pass
                continue

            if player_uuid:
                addr_to_uuid[sender] = player_uuid

            if resend_room_matched(sock, addr_to_room, rooms, sender):
                continue

            is_new = sender not in waiting
            waiting[sender] = (token, now, player_uuid)
            if is_new:
                uuid_tag = f" uuid={player_uuid[:8]}" if player_uuid else ""
                print(f"[Queue] {sender}{uuid_tag} joined queue (waiting: {len(waiting)})")

            if len(waiting) >= 2:
                addrs = list(waiting.keys())
                p1, p2 = addrs[0], addrs[1]
                waiting.pop(p1, None)
                waiting.pop(p2, None)

                rid = next_room_id
                next_room_id += 1
                map_id = random.randint(0, NUM_MAPS - 1)
                rooms[rid] = [p1, p2, now, map_id]
                addr_to_room[p1] = rid
                addr_to_room[p2] = rid

                sock.sendto(struct.pack("<B I B B", MM_MATCHED, rid, 1, map_id), p1)
                sock.sendto(struct.pack("<B I B B", MM_MATCHED, rid, 0, map_id), p2)
                print(f"[Room {rid}] Matched {p1} vs {p2} on map {map_id}")

        elif pkt_type == MM_BAN:
            admin_uuid, off = read_short_str(data, 1)
            target_uuid, off = read_short_str(data, off)
            reason, off = read_short_str(data, off)
            secret, _ = read_short_str(data, off)
            admin_clean = admin_uuid.strip().lower()
            target_clean = target_uuid.strip().lower()
            if not is_authorized_admin(admin_clean, secret):
                print(f"[Ban] Rejected unauthorized MM_BAN from {sender} (uuid={admin_clean[:8]})")
                continue
            if not target_clean or target_clean == admin_clean:
                continue

            banned_uuids[target_clean] = {"reason": reason or "CHEATING", "by": admin_clean, "ts": int(now)}
            save_bans(banned_uuids)
            print(f"[Ban] Admin {admin_clean[:8]} banned {target_clean[:8]} ({reason or 'CHEATING'})")

            # Kick banned target from queue or active room immediately
            for addr in [a for a, u in addr_to_uuid.items() if u == target_clean]:
                waiting.pop(addr, None)
                rid = addr_to_room.pop(addr, None)
                if rid and rid in rooms:
                    a, b, _, _ = rooms.pop(rid)
                    peer = b if addr == a else a
                    addr_to_room.pop(peer, None)
                    try:
                        sock.sendto(bytes([MM_PEER_LEFT]), peer)
                    except OSError:
                        pass
                try:
                    sock.sendto(bytes([MM_BANNED]) + (reason or "BANNED BY ADMIN").encode("utf-8"), addr)
                except OSError:
                    pass

        elif pkt_type == MM_UNBAN:
            admin_uuid, off = read_short_str(data, 1)
            target_uuid, off = read_short_str(data, off)
            secret, _ = read_short_str(data, off)
            admin_clean = admin_uuid.strip().lower()
            target_clean = target_uuid.strip().lower()
            if not is_authorized_admin(admin_clean, secret):
                print(f"[Ban] Rejected unauthorized MM_UNBAN from {sender} (uuid={admin_clean[:8]})")
                continue
            if target_clean in banned_uuids:
                del banned_uuids[target_clean]
                save_bans(banned_uuids)
                print(f"[Ban] Admin {admin_clean[:8]} unbanned {target_clean[:8]}")

        elif pkt_type == MM_HOST_LOBBY:
            code, off = read_short_str(data, 1)
            callsign, off = read_short_str(data, off)
            player_uuid, off = read_short_str(data, off)
            elo = struct.unpack("<i", data[off:off + 4])[0] if off + 4 <= len(data) else 1000
            off += 4
            map_id = data[off] if off < len(data) else 0
            off += 1
            is_public = (data[off] != 0) if off < len(data) else True

            clean_uuid = player_uuid.strip().lower()
            if clean_uuid and clean_uuid in banned_uuids:
                reason = banned_uuids[clean_uuid].get("reason", "BANNED BY ADMIN")
                try:
                    sock.sendto(bytes([MM_BANNED]) + reason.encode("utf-8"), sender)
                except OSError:
                    pass
                continue

            if clean_uuid:
                addr_to_uuid[sender] = clean_uuid

            if resend_room_matched(sock, addr_to_room, rooms, sender):
                continue

            code = code.strip().upper()[:6]
            if not code or (code in lobbies and lobbies[code]["host"] != sender):
                code = addr_to_lobby.get(sender) or gen_room_code(lobbies)
            old_code = addr_to_lobby.get(sender)
            if old_code and old_code != code:
                lobbies.pop(old_code, None)

            is_new = code not in lobbies
            lobbies[code] = {
                "host": sender,
                "callsign": (callsign or "PLAYER")[:14],
                "uuid": clean_uuid,
                "elo": elo,
                "map_id": map_id % NUM_MAPS,
                "public": is_public,
                "ts": now,
            }
            addr_to_lobby[sender] = code
            if is_new:
                print(f"[Lobby {code}] Hosted by {callsign} ({sender}) map={map_id} public={is_public}")

            try:
                sock.sendto(bytes([MM_HOST_ACK]) + write_short_str(code), sender)
            except OSError:
                pass

        elif pkt_type == MM_JOIN_CODE:
            code, off = read_short_str(data, 1)
            player_uuid, _ = read_short_str(data, off)
            clean_uuid = player_uuid.strip().lower()

            if clean_uuid and clean_uuid in banned_uuids:
                reason = banned_uuids[clean_uuid].get("reason", "BANNED BY ADMIN")
                try:
                    sock.sendto(bytes([MM_BANNED]) + reason.encode("utf-8"), sender)
                except OSError:
                    pass
                continue

            if clean_uuid:
                addr_to_uuid[sender] = clean_uuid

            if resend_room_matched(sock, addr_to_room, rooms, sender):
                continue

            code = code.strip().upper()
            lobby = lobbies.get(code)
            if lobby is None or lobby["host"] == sender:
                try:
                    sock.sendto(bytes([MM_LOBBY_ERR]) + write_short_str(f"Room '{code}' not found"), sender)
                except OSError:
                    pass
                continue

            host_addr = lobby["host"]
            map_id = lobby["map_id"]
            lobbies.pop(code, None)
            addr_to_lobby.pop(host_addr, None)

            rid = next_room_id
            next_room_id += 1
            rooms[rid] = [host_addr, sender, now, map_id]
            addr_to_room[host_addr] = rid
            addr_to_room[sender] = rid

            sock.sendto(struct.pack("<B I B B", MM_MATCHED, rid, 1, map_id), host_addr)
            sock.sendto(struct.pack("<B I B B", MM_MATCHED, rid, 0, map_id), sender)
            print(f"[Lobby {code}] -> [Room {rid}] Paired {host_addr} vs {sender} on map {map_id}")

        elif pkt_type == MM_LIST_LOBBIES:
            open_list = [(c, info) for c, info in lobbies.items() if info["public"] and (now - info["ts"] <= 6.0)]
            open_list = open_list[:12]
            buf = bytearray([MM_LOBBY_LIST, len(open_list)])
            for c, info in open_list:
                buf.extend(write_short_str(c))
                buf.extend(write_short_str(info["callsign"]))
                buf.extend(struct.pack("<i", info["elo"]))
                buf.append(info["map_id"] & 0xFF)
            try:
                sock.sendto(bytes(buf), sender)
            except OSError:
                pass

        elif pkt_type == MM_LEAVE:
            waiting.pop(sender, None)
            code = addr_to_lobby.pop(sender, None)
            if code:
                lobbies.pop(code, None)
                print(f"[Lobby {code}] Closed by host")
            rid = addr_to_room.pop(sender, None)
            if rid and rid in rooms:
                a, b, _, _ = rooms.pop(rid)
                peer = b if sender == a else a
                addr_to_room.pop(peer, None)
                for _ in range(2):
                    try:
                        sock.sendto(bytes([MM_PEER_LEFT]), peer)
                    except OSError:
                        pass
                print(f"[Room {rid}] Closed ({sender} left)")

        elif pkt_type == MM_RELAY and len(data) > 5:
            rid = struct.unpack("<I", data[1:5])[0]
            room = rooms.get(rid)
            if room is None:
                continue
            a, b, _, _ = room
            if sender != a and sender != b:
                continue
            room[2] = now
            peer = b if sender == a else a
            payload = data[5:]
            try:
                sock.sendto(payload, peer)
            except OSError:
                pass

    sock.close()
    print("[VELODUEL Server] Stopped cleanly.")


if __name__ == "__main__":
    main()
