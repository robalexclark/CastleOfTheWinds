"""Check captured fresh and imported Episode Two routes through HTTP."""
import gzip
import base64
import hashlib
import json
import os
from pathlib import Path
import urllib.error
import urllib.request

BASE = os.environ.get("CASTLE_HTTP_BASE", "http://127.0.0.1:5080")


def json_request(path, body=None, expected=200):
    data = None if body is None else json.dumps(body).encode()
    headers = {} if data is None else {"Content-Type": "application/json"}
    request = urllib.request.Request(BASE + path, data=data, headers=headers)
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, payload = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, payload = error.code, error.read()
    assert expected is None or status == expected, (path, status, payload)
    return json.loads(payload) if payload else None


def binary_json_request(path, body, expected=200):
    request = urllib.request.Request(BASE + path, data=body,
                                     headers={"Content-Type": "application/octet-stream"})
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, payload = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, payload = error.code, error.read()
    assert status == expected, (path, status, payload)
    return json.loads(payload) if payload else None


def download_save(game_id):
    with urllib.request.urlopen(BASE + f"/api/2/games/{game_id}/save", timeout=30) as response:
        assert response.status == 200
        assert response.headers.get_filename() == "castle2.sav"
        return response.read()


def walk(game_id, actions):
    state = None
    messages = []
    for action in actions:
        result = json_request(f"/api/2/games/{game_id}/move", {"action": action})
        assert result["moved"], (action, result)
        state = result["state"]
        if result["message"]:
            messages.append(result["message"])
    return state, messages


def enter_level_two(game_id):
    state, _ = walk(game_id, [1] * 7 + [8, 7, 7] + [8] * 5 + [1] * 9)
    assert (state["level"], state["x"], state["y"]) == (0, 20, 1)
    state = json_request(f"/api/2/games/{game_id}/move", {"action": 1})["state"]
    assert (state["level"], state["x"], state["y"]) == (1, 51, 39)
    state, _ = walk(game_id, [8] * 15 + [7] + [8] * 23)
    assert (state["level"], state["x"], state["y"]) == (1, 12, 1)
    state = json_request(f"/api/2/games/{game_id}/move", {"action": 1})["state"]
    assert (state["level"], state["x"], state["y"]) == (2, 12, 24)
    return state


for page in ("/episode-two.html", "/episode-two.js"):
    with urllib.request.urlopen(BASE + page, timeout=30) as response:
        assert response.status == 200 and response.read()

created = json_request("/api/2/games", {"attributes": [40, 40, 40, 40]})
game_id = created["id"]
state = created["state"]
assert state["level"] == 0 and (state["x"], state["y"]) == (28, 23)
fresh_save = download_save(game_id)
restored = binary_json_request("/api/2/games/load", fresh_save)
for snapshot in (restored["state"], state):
    for item in snapshot["equipment"]:
        item["handle"] = bool(item["handle"])
assert restored["state"] == state
game_id = restored["id"]

scene = json_request(f"/api/2/games/{game_id}/scene")
assert (scene["scene"]["width"], scene["scene"]["height"]) == (48, 48)
assert scene["operations"] and scene["assets"]
for asset in scene["assets"]:
    with urllib.request.urlopen(f'{BASE}/api/2/resource/{asset["resourceIndex"]}', timeout=30) as response:
        assert response.status == 200 and response.read()

moved = json_request(f"/api/2/games/{game_id}/move", {"action": 8})
first = moved["state"]["story"]
assert first and first["hasNext"] and first["text"]
second_state = json_request(f"/api/2/games/{game_id}/story/advance", {})
second = second_state["story"]
assert second and not second["hasNext"] and second["text"] != first["text"]
closed_state = json_request(f"/api/2/games/{game_id}/story/advance", {})
assert closed_state["story"] is None
assert json_request(f"/api/2/games/{game_id}")["state"] == closed_state

route_game = json_request("/api/2/games", {"attributes": [45, 45, 45, 45]})
route_id = route_game["id"]
state = enter_level_two(route_id)
state, _ = walk(route_id, [1] * 9 + [7] * 7 + [3] * 13 + [7] * 6 + [1] * 10)
assert (state["level"], state["x"], state["y"]) == (2, 12, 5)
scene = json_request(f"/api/2/games/{route_id}/scene")
assert (scene["scene"]["width"], scene["scene"]["height"]) == (25, 25)
before_wall = json_request(f"/api/2/games/{route_id}")["state"]
blocked = json_request(f"/api/2/games/{route_id}/move", {"action": 1})
assert not blocked["moved"] and blocked["state"] == before_wall

fight_game = json_request("/api/2/games", {"attributes": [45, 45, 45, 45]})
fight_id = fight_game["id"]
enter_level_two(fight_id)
state, messages = walk(fight_id, [1] * 9 + [3] * 11 + [1] * 6 + [7] * 4 + [5] * 3 + [3] * 3 + [1] * 3)
actual = (state["level"], state["x"], state["y"], state["health"])
assert actual == (2, 22, 9, 5), (actual, messages)
assert "The Carrion Creeper attacks you 6 times and hits you 5 times!" in messages

north_game = json_request("/api/2/games", {"attributes": [45, 45, 45, 45]})
north_id = north_game["id"]
enter_level_two(north_id)
state, _ = walk(north_id, [1] * 9 + [3] * 11 + [1] * 6 + [7] * 4 + [5] * 3 + [3] * 3 + [1] * 3)
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 22, 9, 5)
state, _ = walk(north_id, [7] * 3 + [5] * 3 + [3] * 4)
assert (state["x"], state["y"]) == (23, 12)
assert not json_request(f"/api/2/games/{north_id}/move", {"action": 3})["moved"]
state, _ = walk(north_id, [5] * 3)
assert (state["x"], state["y"]) == (23, 15)
assert not json_request(f"/api/2/games/{north_id}/move", {"action": 5})["moved"]
state, west_messages = walk(north_id, [7] * 20)
assert (state["x"], state["y"], state["clock"], state["health"]) == (3, 15, 0xdad, 6)
assert west_messages == []
state, north_messages = walk(north_id, [1, 3, 4])
assert (state["level"], state["x"], state["y"], state["clock"], state["health"]) == (2, 5, 15, 0xdf8, 6)
assert north_messages == []
north_scene = json_request(f"/api/2/games/{north_id}/scene")
assert (north_scene["scene"]["width"], north_scene["scene"]["height"]) == (25, 25)
state, creeper_messages = walk(north_id, [3] * 4)
assert (state["level"], state["x"], state["y"], state["clock"], state["health"], state["deathReason"]) == (
    2, 9, 15, 0xe5c, -1, "Killed by a Carrion Creeper")
assert creeper_messages == ["The Carrion Creeper attacks you 6 times and hits you 5 times!"]
before_creeper_death_move = json_request(f"/api/2/games/{north_id}")["state"]
dead_creeper_move = json_request(f"/api/2/games/{north_id}/move", {"action": 7}, expected=409)
assert dead_creeper_move["message"] == "A dead Episode Two character cannot move."
assert json_request(f"/api/2/games/{north_id}")["state"] == before_creeper_death_move

before_north_wall = json_request(f"/api/2/games/{fight_id}")["state"]
north_wall = json_request(f"/api/2/games/{fight_id}/move", {"action": 1})
assert not north_wall["moved"] and north_wall["message"] is None and north_wall["state"] == before_north_wall
state, west_messages = walk(fight_id, [7])
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 21, 9, 5)
assert west_messages == []
state, followup_messages = walk(fight_id, [7, 7, 5, 5, 5, 3, 3, 3])
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 22, 12, 5)
assert followup_messages == []
state, edge_messages = walk(fight_id, [3])
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 23, 12, 5)
assert edge_messages == []
before_east_wall = json_request(f"/api/2/games/{fight_id}")["state"]
east_wall = json_request(f"/api/2/games/{fight_id}/move", {"action": 3})
assert not east_wall["moved"] and east_wall["message"] is None and east_wall["state"] == before_east_wall
state = east_wall["state"]
state, south_exit_messages = walk(fight_id, [5, 5, 5])
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 23, 15, 5)
assert south_exit_messages == []
before_south_wall = json_request(f"/api/2/games/{fight_id}")["state"]
south_wall = json_request(f"/api/2/games/{fight_id}/move", {"action": 5})
assert not south_wall["moved"] and south_wall["message"] is None and south_wall["state"] == before_south_wall
state = south_wall["state"]
state, west_hallway_messages = walk(fight_id, [7] * 20)
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 3, 15, 6)
assert west_hallway_messages == []
scene = json_request(f"/api/2/games/{fight_id}/scene")
assert (scene["scene"]["width"], scene["scene"]["height"]) == (25, 25)
# The captured final frame draws awakened species19 at (2,14) with icon 318.
assert any(draw["kind"] == 2 and draw["resourceId"] == 318 for draw in scene["operations"])
state, west_messages = walk(fight_id, [7])
assert (state["level"], state["x"], state["y"], state["health"], state["clock"]) == (2, 2, 15, 6, 0xdc6)
assert west_messages == []
bump = json_request(f"/api/2/games/{fight_id}/move", {"action": 1})
state = bump["state"]
assert not bump["moved"] and bump["message"] == "You hit the Huge Ogre!\nThe Huge Ogre hits you!"
assert (state["level"], state["x"], state["y"], state["health"], state["clock"], state["deathReason"]) == (
    2, 2, 15, 0, 0xdf8, "Killed by a Huge Ogre")
assert json_request(f"/api/2/games/{fight_id}")["state"] == state
death_scene = json_request(f"/api/2/games/{fight_id}/scene")
assert (death_scene["scene"]["width"], death_scene["scene"]["height"]) == (25, 25)
refused = json_request(f"/api/2/games/{fight_id}/move", {"action": 7}, expected=409)
assert refused["message"] == "A dead Episode Two character cannot move."
assert json_request(f"/api/2/games/{fight_id}")["state"] == state

project = Path(__file__).resolve().parents[1]
evidence = project / "evidence/ghidra"
with gzip.open(evidence / "episode-2-part-one-native-page15-import-oracle.json.gz", "rt") as source:
    imported_fixture = json.load(source)
winner_save = (evidence / "application-save-page15-winner-episode-1.bin").read_bytes()
assert hashlib.sha256(winner_save).hexdigest() == imported_fixture["nativePage15InputSha256"]
nonwinner_save = (evidence / "application-save-stream-episode-1.bin").read_bytes()
rejected = binary_json_request("/api/2/games/import", nonwinner_save, expected=409)
assert rejected["message"] == "Only winning characters from game one can be brought forward."

imported = binary_json_request("/api/2/games/import", winner_save)
import_id, state = imported["id"], imported["state"]
assert (state["level"], state["x"], state["y"], state["story"]["page"]) == (0, 28, 23, 1)
state = json_request(f"/api/2/games/{import_id}/story/advance", {})
assert state["story"] is None
native_save = (evidence / "episode-2-application-save-page15.bin").read_bytes()
managed_save = download_save(import_id)
comparable_save = bytearray(native_save)
assert comparable_save[1855:1861] == bytes(6)
comparable_save[188:190] = bytes(2)
comparable_save[1431:1687] = bytes(256)
comparable_save[1861:2053] = bytes(192)
extension = int.from_bytes(native_save[12:14], "little") + 56
comparable_save[extension:extension+8] = b"C2R1" + bytes.fromhex(imported_fixture["dataHex"])[0x4fca:0x4fce]
assert managed_save == comparable_save
state = json_request(f"/api/2/games/{import_id}/move", {"action": 1})["state"]
assert (state["level"], state["x"], state["y"]) == (0, 28, 22)
moved_save = download_save(import_id)
moved_reloaded = binary_json_request("/api/2/games/load", moved_save)
reloaded_state = moved_reloaded["state"]
assert reloaded_state["level"] == 0 and (reloaded_state["x"], reloaded_state["y"]) == (28, 22)
assert (reloaded_state["health"], reloaded_state["maximumHealth"], reloaded_state["mana"],
        reloaded_state["maximumMana"], reloaded_state["clock"], reloaded_state["attributes"]) == (
        state["health"], state["maximumHealth"], state["mana"], state["maximumMana"], state["clock"], state["attributes"])

assert download_save(moved_reloaded["id"]) == moved_save
resumed = json_request(f"/api/2/games/{moved_reloaded['id']}/move", {"action": 1})["state"]
assert (resumed["x"], resumed["y"]) == (28, 21)

mode_one = imported_fixture["mode1Connector"]
for action in mode_one["approachActions"]:
    moved = json_request(f"/api/2/games/{import_id}/move", {"action": action})
    assert moved["moved"]
state = json_request(f"/api/2/games/{import_id}/move", {"action": 1})["state"]
assert (state["level"], state["x"], state["y"]) == (1, 51, 39)

mode_one_level_two = imported_fixture["mode1LevelTwoConnector"]
for action in mode_one_level_two["routeActions"]:
    moved = json_request(f"/api/2/games/{import_id}/move", {"action": action})
    assert moved["moved"]
state = json_request(f"/api/2/games/{import_id}/move", {"action": 1})["state"]
assert (state["level"], state["x"], state["y"]) == (2, 12, 24)

for route_name in ("movementAfterEntry", "encounterAfterCorridor"):
    route = mode_one_level_two[route_name]
    for expected in route["steps"]:
        moved = json_request(f"/api/2/games/{import_id}/move", {"action": expected["action"]})
        expected_moved = expected.get("playerMoved", expected["nativeReturn"] == 1)
        assert moved["moved"] == expected_moved, (route_name, expected["action"], moved)
        state = moved["state"]
        focus = bytes.fromhex(expected["state"]["focusAndHistory"])
        health = int.from_bytes(bytes.fromhex(expected["calendarEffects"]["healthAndMana"])[:2], "little", signed=True)
        native_clock = int.from_bytes(bytes.fromhex(expected["state"]["clock"]), "little")
        assert (state["x"], state["y"], state["health"], state["clock"]) == (
            focus[1], focus[0], health, native_clock), (route_name, expected["action"], state)
final_step = mode_one_level_two["encounterAfterCorridor"]["steps"][-1]
focus = bytes.fromhex(final_step["state"]["focusAndHistory"])
native_death = bytes.fromhex(final_step["state"]["deathReason"]).split(b"\0", 1)[0].decode("latin1")
actual = (state["level"], state["x"], state["y"], state["health"], state["clock"], state["deathReason"])
assert actual == (2, focus[1], focus[0], -1,
                  int.from_bytes(bytes.fromhex(final_step["state"]["clock"]), "little"), native_death), actual
assert native_death == "Killed by a Carrion Creeper"
scene = json_request(f"/api/2/games/{import_id}/scene", expected=409)
assert scene["message"] == (
    "Episode Two level-two scene rendering is recovered only for captured corridor, hallway, east-room-to-west-hallway, "
    "north-and-east west-room, and lethal Huge Ogre route states.")
dead = json_request(f"/api/2/games/{import_id}/move", {"action": 7}, expected=409)
assert dead["message"] == "A dead Episode Two character cannot move."
assert json_request(f"/api/2/games/{import_id}")["state"] == state

native_c2_save = (evidence / "episode-2-application-save-page15.bin").read_bytes()
native_c2 = binary_json_request("/api/2/games/load", native_c2_save)
c2_id, state = native_c2["id"], native_c2["state"]
assert (state["level"], state["x"], state["y"], state["story"]) == (0, 20, 0, None)
c2_oracle = json.loads((evidence / "episode-2-application-save-page15-oracle.json").read_text())["coldLoad"]
assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == c2_oracle["map"]["afterSha256"]
assert len(state["objects"]) == 66
for actual, expected in zip(state["objects"], c2_oracle["loadedObjects"]):
    assert actual["index"] == expected["index"]
    assert base64.b64decode(actual["state"]) == bytes.fromhex(expected["record"])
scene = json_request(f"/api/2/games/{c2_id}/scene")
assert (scene["scene"]["width"], scene["scene"]["height"], len(scene["operations"])) == (48, 48, 1341)
with gzip.open(evidence / "episode-2-application-save-movement-oracle.json.gz", "rt") as source:
    cold_movement = json.load(source)["coldStart"]
floor_session = binary_json_request("/api/2/games/load", native_c2_save)
for expected in cold_movement["southFloorPath"]["steps"]:
    moved = json_request(f"/api/2/games/{floor_session['id']}/move", {"action": expected["action"]})
    assert moved["moved"] == bool(expected["nativeReturn"])
    state = moved["state"]
    focus = bytes.fromhex(expected["state"]["focusAndHistory"])
    assert (state["level"], state["y"], state["x"]) == (0, focus[0], focus[1])
    assert state["clock"] == int.from_bytes(bytes.fromhex(expected["state"]["clock"]), "little")
    assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == expected["mapSha256"]
refused = json_request(f"/api/2/games/{floor_session['id']}/move", {"action": 4}, expected=409)
assert refused["message"] == "Cold-start Episode Two supports only captured floor and level-one stair routes."
assert json_request(f"/api/2/games/{floor_session['id']}")["state"] == state
cold_connector = json_request(f"/api/2/games/{c2_id}/move", {"action": 1})
assert cold_connector["moved"] and cold_connector["state"]["level"] == 1
state = cold_connector["state"]
assert (state["x"], state["y"]) == (51, 39)
assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == cold_movement["mapSha256"]
expected_objects = cold_movement["allocations"][-2:]
assert len(state["objects"]) == 2
for actual, expected in zip(state["objects"], expected_objects):
    assert bytes.fromhex(expected["record"]) == base64.b64decode(actual["state"])

# Follow the captured south step back onto the same cold-start stair.
c2_walked = binary_json_request("/api/2/games/load", native_c2_save)
c2_walked_id = c2_walked["id"]
walked_native = cold_movement["walkedConnector"]
walked_step = json_request(f"/api/2/games/{c2_walked_id}/move", {"action": walked_native["step"]["action"]})
assert walked_step["moved"]
state = walked_step["state"]
focus = bytes.fromhex(walked_native["step"]["state"]["focusAndHistory"])
assert (state["level"], state["y"], state["x"]) == (0, focus[0], focus[1])
assert state["clock"] == int.from_bytes(bytes.fromhex(walked_native["step"]["state"]["clock"]), "little")
assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == walked_native["step"]["mapSha256"]
walked_entry = json_request(f"/api/2/games/{c2_walked_id}/move", {"action": walked_native["transition"]["action"]})
assert walked_entry["moved"]
state = walked_entry["state"]
focus = bytes.fromhex(walked_native["transition"]["state"]["focusAndHistory"])
assert (state["level"], state["y"], state["x"]) == (1, focus[0], focus[1])
assert state["clock"] == int.from_bytes(bytes.fromhex(walked_native["transition"]["state"]["clock"]), "little")
assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == walked_native["transition"]["mapSha256"]
assert len(state["objects"]) == len(walked_native["transition"]["allocations"][-2:])
for actual, expected in zip(state["objects"], walked_native["transition"]["allocations"][-2:]):
    assert bytes.fromhex(expected["record"]) == base64.b64decode(actual["state"])

for expected in cold_movement["startActionProbes"]:
    probe_session = binary_json_request("/api/2/games/load", native_c2_save)
    moved = json_request(f"/api/2/games/{probe_session['id']}/move", {"action": expected["action"]})
    assert moved["moved"] == bool(expected["nativeReturn"]), moved
    state = moved["state"]
    focus = bytes.fromhex(expected["state"]["focusAndHistory"])
    assert (state["level"], state["y"], state["x"]) == (0, focus[0], focus[1])
    assert state["clock"] == int.from_bytes(bytes.fromhex(expected["state"]["clock"]), "little")
    assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == expected["mapSha256"]

for route in cold_movement["alternateConnectorRoutes"]:
    route_session = binary_json_request("/api/2/games/load", native_c2_save)
    route_id = route_session["id"]
    first_action = route["firstAction"]
    first_probe = next(probe for probe in cold_movement["startActionProbes"] if probe["action"] == first_action)
    first = json_request(f"/api/2/games/{route_id}/move", {"action": first_action})
    assert first["moved"]
    state = first["state"]
    focus = bytes.fromhex(first_probe["state"]["focusAndHistory"])
    assert (state["level"], state["y"], state["x"]) == (0, focus[0], focus[1])
    assert state["clock"] == int.from_bytes(bytes.fromhex(first_probe["state"]["clock"]), "little")
    assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == first_probe["mapSha256"]
    expected = route["transition"]
    entry = json_request(f"/api/2/games/{route_id}/move", {"action": expected["action"]})
    assert entry["moved"]
    state = entry["state"]
    focus = bytes.fromhex(expected["state"]["focusAndHistory"])
    assert (state["level"], state["y"], state["x"]) == (1, focus[0], focus[1])
    assert state["clock"] == int.from_bytes(bytes.fromhex(expected["state"]["clock"]), "little")
    assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == expected["mapSha256"]
    expected_objects = expected["allocations"][-2:]
    assert len(state["objects"]) == len(expected_objects)
    for actual, expected_object in zip(state["objects"], expected_objects):
        assert bytes.fromhex(expected_object["record"]) == base64.b64decode(actual["state"])

for expected in cold_movement["levelOneSteps"]:
    moved = json_request(f"/api/2/games/{c2_id}/move", {"action": expected["action"]})
    assert moved["moved"] == bool(expected["nativeReturn"]), moved
    state = moved["state"]
    focus = bytes.fromhex(expected["state"]["focusAndHistory"])
    assert (state["level"], state["y"], state["x"]) == (1, focus[0], focus[1])
    assert state["clock"] == int.from_bytes(bytes.fromhex(expected["state"]["clock"]), "little")
    assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == expected["mapSha256"]
east_probe = next(probe for probe in cold_movement["wallProbes"] if probe["action"] == 3)
east_step = json_request(f"/api/2/games/{c2_id}/move", {"action": 3})
assert east_step["moved"] == bool(east_probe["nativeReturn"])
state = east_step["state"]
focus = bytes.fromhex(east_probe["state"]["focusAndHistory"])
assert (state["level"], state["y"], state["x"]) == (1, focus[0], focus[1])
assert state["clock"] == int.from_bytes(bytes.fromhex(east_probe["state"]["clock"]), "little")
assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == east_probe["mapSha256"]
assert json_request(f"/api/2/games/{c2_id}")["state"] == state

# Replay the independent captured route from the native cold start through level two.
c2_approach = binary_json_request("/api/2/games/load", native_c2_save)
c2_approach_id = c2_approach["id"]
assert json_request(f"/api/2/games/{c2_approach_id}/move", {"action": 1})["state"]["level"] == 1
for expected in cold_movement["levelTwoApproach"]:
    moved = json_request(f"/api/2/games/{c2_approach_id}/move", {"action": expected["action"]})
    assert moved["moved"] == bool(expected["nativeReturn"]), moved
    state = moved["state"]
    focus = bytes.fromhex(expected["state"]["focusAndHistory"])
    assert (state["level"], state["y"], state["x"]) == (1, focus[0], focus[1])
    assert state["clock"] == int.from_bytes(bytes.fromhex(expected["state"]["clock"]), "little")
    assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == expected["mapSha256"]
native_level_two = cold_movement["levelTwoConnector"]
level_two_entry = json_request(f"/api/2/games/{c2_approach_id}/move",
                               {"action": cold_movement["levelTwoConnectorAction"]})
state = level_two_entry["state"]
assert level_two_entry["moved"] and state["level"] == 2 and (state["x"], state["y"]) == (12, 24)
assert hashlib.sha256(base64.b64decode(state["map"])).hexdigest() == native_level_two["mapSha256"]
native_dimensions = bytes.fromhex(native_level_two["levelDimensions"])
assert (state["height"], state["width"]) == tuple(int.from_bytes(native_dimensions[offset:offset + 2], "little")
                                                     for offset in (0, 2))
native_handle_table = bytes.fromhex(native_level_two["state"]["objectHandles"])
native_records = {item["handle"]: bytes.fromhex(item["record"]) for item in native_level_two["allocations"]}
for obj in state["objects"]:
    index = obj["index"]
    handle = int.from_bytes(native_handle_table[index * 2:index * 2 + 2], "little")
    assert handle in native_records and base64.b64decode(obj["state"]) == native_records[handle], index

# Reach generated level three through the live shade story and its recorded stair.
with gzip.open(evidence / "episode-2-level-two-story-event-oracle.json.gz", "rt") as source:
    shade_route = json.load(source)
approach_message = None
for action in shade_route["routeActions"]:
    moved = json_request(f"/api/2/games/{c2_approach_id}/move", {"action": action})
    assert moved["moved"], moved
    state = moved["state"]
    if action == 7 and (state["x"], state["y"]) == (10, 5):
        approach_message = moved["message"]
assert approach_message and (state["level"], state["x"], state["y"]) == (2, 4, 5)
story = json_request(f"/api/2/games/{c2_approach_id}/move", {"action": 7})
assert story["moved"] and story["state"]["story"] and (story["state"]["story"]["page"], story["state"]["story"]["hasNext"]) == (3, False)
state = json_request(f"/api/2/games/{c2_approach_id}/story/advance", {})
assert state["story"] is None
for action in shade_route["descent"]["routeActions"]:
    moved = json_request(f"/api/2/games/{c2_approach_id}/move", {"action": action})
    assert moved["moved"], moved
    state = moved["state"]
assert (state["level"], state["x"], state["y"]) == (2, 9, 14)
descent = json_request(f"/api/2/games/{c2_approach_id}/move", {"action": shade_route["descent"]["action"]}, expected=None)
assert "state" in descent and descent["moved"] and \
       (descent["state"]["level"], descent["state"]["width"], descent["state"]["height"]) == (3, 48, 48), descent
level_three_entry = descent["state"]
level_three_save = download_save(c2_approach_id)
level_three_reload = binary_json_request("/api/2/games/load", level_three_save)
resaved = binary_json_request("/api/2/games/load", download_save(level_three_reload["id"]))
assert resaved["state"] == level_three_reload["state"]

def check_reloaded_floor(expected, actual):
    # The loader reallocates object handles. Compare the rendered objects instead.
    assert expected | {"objects": None} == actual | {"objects": None}
    assert [o["index"] for o in expected["objects"]] == [o["index"] for o in actual["objects"]]
    assert json_request(f"/api/2/games/{c2_approach_id}/scene")["operations"] == json_request(f"/api/2/games/{level_three_reload['id']}/scene")["operations"]

check_reloaded_floor(level_three_entry, level_three_reload["state"])
# A fixed development clock must generate the same floor in a second session.
try:
    with urllib.request.urlopen(BASE + "/__dev/step-config", timeout=10) as response:
        fixed_clock = json.load(response)["fixedClock"]
except urllib.error.HTTPError as error:
    assert error.code == 404
    fixed_clock = False
if fixed_clock:
    repeat_id = binary_json_request("/api/2/games/load", native_c2_save)["id"]
    walk(repeat_id, [1] + [turn["action"] for turn in cold_movement["levelTwoApproach"]] +
         [cold_movement["levelTwoConnectorAction"]] + shade_route["routeActions"] + [7])
    json_request(f"/api/2/games/{repeat_id}/story/advance", {})
    walk(repeat_id, shade_route["descent"]["routeActions"])
    repeat = json_request(f"/api/2/games/{repeat_id}/move", {"action": shade_route["descent"]["action"]})
    assert repeat["state"] == level_three_entry, "Fixed-clock Episode II floor changed across sessions"

floor_move = None
floor_move_action = None
for action in range(1, 9):
    before_candidate = json_request(f"/api/2/games/{c2_approach_id}")["state"]
    candidate = json_request(f"/api/2/games/{c2_approach_id}/move", {"action": action}, expected=None)
    if "state" not in candidate:
        assert candidate.get("message"), candidate
        assert json_request(f"/api/2/games/{c2_approach_id}")["state"] == before_candidate
        continue
    if candidate["moved"]:
        floor_move = candidate
        floor_move_action = action
        break
    assert candidate["state"] == before_candidate
assert floor_move is not None and floor_move["message"] is None
resumed_move = json_request(f"/api/2/games/{level_three_reload['id']}/move", {"action": floor_move_action})
check_reloaded_floor(floor_move["state"], resumed_move["state"])
state = floor_move["state"]
assert state["level"] == 3 and (state["x"], state["y"]) != (level_three_entry["x"], level_three_entry["y"])
assert state["clock"] > level_three_entry["clock"] and len(base64.b64decode(state["map"])) == 0x3000

unsupported_c2 = binary_json_request("/api/2/games/load", nonwinner_save, expected=400)
assert unsupported_c2["message"] == "Unrecognized Episode Two version-one variant-one application save."

print(f"PASS Episode Two HTTP: fresh mode0 route, native page15 import, mode1 connectors, 46 corridor steps and 59-action route match the captured Creeper death; cold C2 load matches every first action, 15 south-floor steps and blocked step16, all three stair approaches and level-two approach/story route; action10 enters level3 and public action{floor_move_action} advances within that generated floor; the C2 zero-window save stream and moved cold reload match native; unsupported save states and malformed saves refuse.")
